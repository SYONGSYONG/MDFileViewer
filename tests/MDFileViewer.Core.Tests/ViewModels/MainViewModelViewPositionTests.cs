using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.ViewModels;

/// <summary>탭을 오갈 때 보던 곳 유지 — 보기 모드 (01 F-54, 02 §17.36). 편집기 위치는 창(WPF)이 맡는다.</summary>
public sealed class MainViewModelViewPositionTests
{
    private const string Docs = @"C:\Docs";
    private const string Guide = @"C:\Docs\guide.md";
    private const string Readme = @"C:\Docs\readme.md";

    private static readonly ViewerScrollPosition GuidePosition = new(40, 12, 0.6);
    private static readonly ViewerScrollPosition ReadmePosition = new(7, 3, 0.2);

    private readonly FakeFolderTreeService _treeService = new();
    private readonly FakeTextFileCodec _codec = new();
    private readonly FakeViewerHost _viewer = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeAppLogger _logger = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));

    public MainViewModelViewPositionTests()
    {
        _treeService.Drives.Add(new TreeEntry(@"C:\", "로컬 디스크 (C:)", TreeNodeKind.LocalDrive));
        _treeService.AddFolder(@"C:\", "Docs");
        _treeService.SetFiles(Docs, "guide.md", "readme.md");
        _codec.SetFile(Guide, "# 안내");
        _codec.SetFile(Readme, "# 읽어 보기");
    }

    [Fact]
    public async Task LeavingTab_RemembersWhereItWasRead()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        _viewer.ScrollPosition = GuidePosition;

        // Act
        await OpenPinnedAsync(main, docs, "readme.md");

        // Assert
        Assert.Equal(GuidePosition, guideTab.ViewPosition);
        Assert.Equal(Readme, main.Document.FilePath);
    }

    [Fact]
    public async Task ComingBack_RestoresExactRememberedPosition()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        _viewer.ScrollPosition = GuidePosition;
        await OpenPinnedAsync(main, docs, "readme.md");
        _viewer.RestoredPositions.Clear();

        // Act
        _viewer.ScrollPosition = ReadmePosition;
        await ActivateAsync(main, guideTab);

        // Assert — 한 번 되돌리면 잊는다(다음에 떠날 때 새로 기억한다)
        Assert.Equal([GuidePosition], _viewer.RestoredPositions);
        Assert.Null(guideTab.ViewPosition);
    }

    [Fact]
    public async Task RenamingAfterRestore_DoesNotJumpBackToOldPosition()
    {
        // Arrange — 되돌린 뒤 사용자가 다른 곳으로 내렸다. 이름을 바꾸면 문서를 다시 그리는데, 옛 자리로 튀면 안 된다(리뷰 2026-12-08)
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        _viewer.ScrollPosition = GuidePosition;
        await OpenPinnedAsync(main, docs, "readme.md");
        await ActivateAsync(main, guideTab);
        _viewer.RestoredPositions.Clear();

        // Act — 같은 탭을 다시 그린다(이름 바꾸기·옮기기가 하는 것과 같다)
        await main.Document.ShowTabAsync(guideTab, anchorId: null);

        // Assert
        Assert.Empty(_viewer.RestoredPositions);
    }

    [Fact]
    public async Task SlowViewer_DoesNotHoldTabSwitch()
    {
        // Arrange — 뷰어가 답하지 않는다(긴 그림 그리기 등). 한도가 지나면 기억하지 않고 탭을 옮긴다
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        await OpenPinnedAsync(main, docs, "readme.md");
        var held = _viewer.HoldScrollPosition();

        // Act
        main.ActivateTabCommand.Execute(guideTab);
        await held.WaitUntilStartedAsync();
        _time.Advance(DocumentViewModel.ViewPositionTimeout);
        await main.PendingWork;

        // Assert
        Assert.Equal(Guide, main.Document.FilePath);
        Assert.Same(guideTab, main.Tabs.ActiveTab);
    }

    [Fact]
    public async Task ClickingAnotherTabWhileRemembering_LastClickWins()
    {
        // Arrange — 안내(A)가 보이는 중 읽어 보기(B)를 누르고, 기억하는 사이 다시 안내를 누른다(리뷰 2026-12-08)
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "readme.md");
        var readmeTab = main.Tabs.ActiveTab!;
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        var held = _viewer.HoldScrollPosition();

        // Act
        main.ActivateTabCommand.Execute(readmeTab);
        await held.WaitUntilStartedAsync();
        main.ActivateTabCommand.Execute(guideTab);
        held.Complete(true);
        await main.PendingWork;

        // Assert
        Assert.Same(guideTab, main.Tabs.ActiveTab);
        Assert.Equal(Guide, main.Document.FilePath);
    }

    [Fact]
    public async Task FirstOpen_DoesNotRestore()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();

        // Act
        await OpenPinnedAsync(main, docs, "guide.md");

        // Assert — 처음 여는 문서는 맨 위부터
        Assert.Empty(_viewer.RestoredPositions);
    }

    [Fact]
    public async Task PreviewTabShowingOtherFile_ForgetsPosition()
    {
        // Arrange — 미리보기 탭은 다른 파일로 바뀌면 그 파일의 처음부터 보인다
        var (main, docs) = await CreateMainAtDocsAsync();
        await ClickAsync(main, docs, "guide.md");
        var preview = main.Tabs.ActiveTab!;
        _viewer.ScrollPosition = GuidePosition;

        // Act
        await ClickAsync(main, docs, "readme.md");

        // Assert
        Assert.Same(preview, main.Tabs.ActiveTab);
        Assert.Equal(Readme, preview.FilePath);
        Assert.Null(preview.ViewPosition);
        Assert.Empty(_viewer.RestoredPositions);
    }

    [Fact]
    public async Task OpeningWithAnchor_GoesToAnchorInsteadOfRestoring()
    {
        // Arrange — 링크의 앵커로 간 곳이 기억한 자리보다 먼저다
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        _viewer.ScrollPosition = GuidePosition;
        await OpenPinnedAsync(main, docs, "readme.md");
        _viewer.RestoredPositions.Clear();

        // Act
        await main.OpenInTabAsync(Guide, "intro", isPreview: false, syncTree: false);

        // Assert
        Assert.Equal("intro", _viewer.Anchors[^1]);
        Assert.Empty(_viewer.RestoredPositions);
    }

    [Fact]
    public async Task ViewerWithoutAnswer_DoesNotJumpToStalePosition()
    {
        // Arrange — 한 번 되돌린 뒤 다시 떠날 때 뷰어가 답하지 못했다(스크립트를 읽지 못함). 옛 자리로 튀지 않고 처음부터 보여 준다(리뷰 2026-12-08)
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        _viewer.ScrollPosition = GuidePosition;
        await OpenPinnedAsync(main, docs, "readme.md");
        await ActivateAsync(main, guideTab);
        _viewer.ScrollPosition = null;
        await OpenPinnedAsync(main, docs, "readme.md");
        _viewer.RestoredPositions.Clear();

        // Act
        await ActivateAsync(main, guideTab);

        // Assert
        Assert.Null(guideTab.ViewPosition);
        Assert.Empty(_viewer.RestoredPositions);
    }

    [Fact]
    public async Task EditingTab_DoesNotRememberOrRestoreViewerPosition()
    {
        // Arrange — 편집 중인 탭의 미리보기는 편집기 스크롤을 따라간다(F-36). 편집기 위치는 창이 기억한다
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        await main.ToggleEditCommand.ExecuteAsync();
        _viewer.ScrollPosition = GuidePosition;
        var asked = _viewer.ScrollPositionCount;

        // Act
        await OpenPinnedAsync(main, docs, "readme.md");
        await ActivateAsync(main, guideTab);

        // Assert
        Assert.Equal(asked, _viewer.ScrollPositionCount - 1); // 읽어 보기를 떠날 때 한 번만 물었다
        Assert.Null(guideTab.ViewPosition);
        Assert.Empty(_viewer.RestoredPositions);
    }

    private MainViewModel CreateMain() => NoSyncContext.Create(() =>
    {
        var tree = new FolderTreeViewModel(_treeService, _logger, new FavoritesList([]), NullFolderWatcher.Instance, _time);
        var document = new DocumentViewModel(
            _codec, _viewer, _dialogs, _logger, _time, _ => new FileMetadata(1, _time.GetUtcNow()), new FakeTextBufferFactory());
        var services = new MainServices(_dialogs, new FakeShellLauncher(), _logger, _time)
        {
            FileExists = _codec.Exists,
            DirectoryExists = _treeService.FolderExists,
        };
        return new MainViewModel(tree, document, _viewer, services);
    });

    private async Task<(MainViewModel main, TreeNodeViewModel docs)> CreateMainAtDocsAsync()
    {
        var main = CreateMain();
        await main.InitializeAsync(new StartupRequest.OpenFolder(Docs), CancellationToken.None);
        return (main, main.Tree.SelectedNode!);
    }

    private static async Task ActivateAsync(MainViewModel main, DocumentTabViewModel tab)
    {
        main.ActivateTabCommand.Execute(tab);
        await main.PendingWork;
    }

    private static async Task ClickAsync(MainViewModel main, TreeNodeViewModel folder, string name)
    {
        Child(folder, name).IsSelected = true;
        await main.PendingWork;
    }

    private static async Task OpenPinnedAsync(MainViewModel main, TreeNodeViewModel folder, string name)
    {
        main.OpenInNewTabCommand.Execute(Child(folder, name));
        await main.PendingWork;
    }

    private static TreeNodeViewModel Child(TreeNodeViewModel parent, string name) =>
        parent.Children.Single(child => child.DisplayName == name);
}
