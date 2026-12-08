using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.ViewModels;

/// <summary>탭 우클릭 이름 바꾸기(01 F-51)와 탭을 새 창으로 옮기기(01 F-52), 02 §17.35.</summary>
public sealed class MainViewModelTabWindowTests
{
    private const string Docs = @"C:\Docs";
    private const string Guide = @"C:\Docs\guide.md";
    private const string Readme = @"C:\Docs\readme.md";
    private const string Renamed = @"C:\Docs\안내.md";

    private static readonly PixelPoint DropPoint = new(640, 120);

    private readonly FakeFolderTreeService _treeService = new();
    private readonly FakeTextFileCodec _codec = new();
    private readonly FakeViewerHost _viewer = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeShellLauncher _shell = new();
    private readonly FakeAppLogger _logger = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));
    private readonly FakeFileOperations _files;

    public MainViewModelTabWindowTests()
    {
        _files = new FakeFileOperations(_treeService, _codec);
        _treeService.Drives.Add(new TreeEntry(@"C:\", "로컬 디스크 (C:)", TreeNodeKind.LocalDrive));
        _treeService.AddFolder(@"C:\", "Docs");
        _files.AddFile(Guide, "# 안내");
        _files.AddFile(Readme, "# 읽어 보기");
    }

    [Fact]
    public async Task RenameTab_PromptsWithCurrentNameAndBaseNameSelected()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");

        // Act — 취소한다
        await RunAsync(main, main.RenameTabCommand, main.Tabs.ActiveTab!);

        // Assert
        var request = Assert.Single(_dialogs.PromptRequests);
        Assert.Equal(UiText.RenameTitle, request.Title);
        Assert.Equal("guide.md", request.InitialText);
        Assert.Equal("guide".Length, request.SelectionLength);
        Assert.Equal(UiText.FileNameExists, request.ValidateOnConfirm("readme"));
        Assert.Empty(_files.Renamed);
    }

    [Fact]
    public async Task RenameTab_ActiveTab_RenamesFileAndKeepsTab()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var tab = main.Tabs.ActiveTab!;
        _dialogs.PromptResult = "안내";

        // Act
        await RunAsync(main, main.RenameTabCommand, tab);

        // Assert
        Assert.Equal([(Guide, Renamed)], _files.Renamed);
        Assert.Same(tab, Assert.Single(main.Tabs.Tabs));
        Assert.Equal(Renamed, tab.FilePath);
        Assert.Equal(Renamed, main.Document.FilePath);
        Assert.Contains(docs.Children, child => child.FullPath == Renamed);
        Assert.DoesNotContain(docs.Children, child => child.FullPath == Guide);
        Assert.Equal(Renamed, main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.DocumentRenamedFormat, "안내.md"), main.StatusMessage);
    }

    [Fact]
    public async Task RenameTab_BackgroundTab_KeepsActiveDocumentAndTreeSelection()
    {
        // Arrange — 고른 것(readme)은 같은 폴더라 다시 읽으면 선택이 폴더로 옮겨 간다. 그대로 되돌려야 한다
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        await OpenPinnedAsync(main, docs, "readme.md");
        _dialogs.PromptResult = "안내";

        // Act
        await RunAsync(main, main.RenameTabCommand, guideTab);

        // Assert
        Assert.Equal(Renamed, guideTab.FilePath);
        Assert.False(guideTab.IsActive);
        Assert.Equal(Readme, main.Document.FilePath);
        Assert.Equal(Readme, main.Tree.SelectedNode!.FullPath);
    }

    [Fact]
    public async Task RenameTab_SubfolderSelected_KeepsFolderSelection()
    {
        // Arrange — 같은 폴더를 다시 읽으면 그 안의 하위 폴더 선택도 사라진다. 고르고 있던 폴더를 다시 고른다(리뷰 2026-12-08)
        _treeService.AddFolder(Docs, "Sub");
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        Child(docs, "Sub").IsSelected = true;
        await main.PendingWork;
        _dialogs.PromptResult = "안내";

        // Act
        await RunAsync(main, main.RenameTabCommand, main.Tabs.ActiveTab!);

        // Assert
        Assert.Equal(@"C:\Docs\Sub", main.Tree.SelectedNode!.FullPath);
        Assert.Equal(Renamed, main.Tabs.ActiveTab!.FilePath);
    }

    [Fact]
    public async Task RenameTab_SelectionInOtherFolder_LeavesTreeAlone()
    {
        // Arrange — 다른 폴더의 선택은 다시 읽어도 그대로다. 트리를 바꾼 파일 쪽으로 끌고 가지 않는다
        _treeService.AddFolder(@"C:\", "Other");
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        await main.Tree.RevealAsync(@"C:\Other", CancellationToken.None);
        _dialogs.PromptResult = "안내";

        // Act
        await RunAsync(main, main.RenameTabCommand, guideTab);

        // Assert
        Assert.Equal(@"C:\Other", main.Tree.SelectedNode!.FullPath);
        Assert.Equal(Renamed, guideTab.FilePath);
    }

    [Fact]
    public async Task RenameTab_UnsavedChanges_AsksToSaveFirstWithoutPrompting()
    {
        // Arrange
        var (main, _) = await CreateMainEditingGuideAsync();

        // Act
        await RunAsync(main, main.RenameTabCommand, main.Tabs.ActiveTab!);

        // Assert
        Assert.Equal((UiText.RenameTitle, UiText.RenameUnsavedMessage), Assert.Single(_dialogs.Infos));
        Assert.Empty(_dialogs.PromptRequests);
        Assert.Empty(_files.Renamed);
    }

    [Fact]
    public async Task RenameTab_PreviewTab_StaysPreview()
    {
        // Arrange — 트리에서 고른 파일은 미리보기 탭으로 열린다
        var (main, docs) = await CreateMainAtDocsAsync();
        Child(docs, "guide.md").IsSelected = true;
        await main.PendingWork;
        var tab = main.Tabs.ActiveTab!;
        Assert.True(tab.IsPreview);
        _dialogs.PromptResult = "안내";

        // Act
        await RunAsync(main, main.RenameTabCommand, tab);

        // Assert
        Assert.Equal(Renamed, tab.FilePath);
        Assert.True(tab.IsPreview);
    }

    [Fact]
    public async Task MoveTabToNewWindow_LaunchesWindowAndClosesTab()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        await OpenPinnedAsync(main, docs, "readme.md");
        var readmeTab = main.Tabs.ActiveTab!;

        // Act
        main.MoveTabToNewWindow(readmeTab, DropPoint);
        await main.PendingWork;

        // Assert — 옮기기다: 새 창이 뜨고 이 창에서는 닫힌다. 남은 탭이 활성이 된다
        Assert.Equal([(Readme, DropPoint)], _shell.NewWindows);
        Assert.Equal(Guide, Assert.Single(main.Tabs.Tabs).FilePath);
        Assert.Equal(Guide, main.Document.FilePath);
    }

    [Fact]
    public async Task MoveTabToNewWindow_LastTab_LeavesEmptyWindow()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");

        // Act
        main.MoveTabToNewWindow(main.Tabs.ActiveTab!, DropPoint);
        await main.PendingWork;

        // Assert
        Assert.Single(_shell.NewWindows);
        Assert.Empty(main.Tabs.Tabs);
        Assert.Null(main.Document.FilePath);
    }

    [Fact]
    public async Task MoveTabToNewWindow_UnsavedChanges_RefusesAndKeepsTab()
    {
        // Arrange — 편집 내용과 실행 취소 기록은 창 사이로 넘기지 못한다
        var (main, _) = await CreateMainEditingGuideAsync();
        var tab = main.Tabs.ActiveTab!;

        // Act
        main.MoveTabToNewWindow(tab, DropPoint);
        await main.PendingWork;

        // Assert
        Assert.Equal((UiText.NewWindowTitle, UiText.NewWindowUnsavedMessage), Assert.Single(_dialogs.Infos));
        Assert.Empty(_shell.NewWindows);
        Assert.Same(tab, Assert.Single(main.Tabs.Tabs));
        Assert.True(tab.IsDirty);
    }

    [Fact]
    public async Task MoveTabToNewWindow_LaunchFails_KeepsTabAndShowsStatus()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var tab = main.Tabs.ActiveTab!;
        _shell.NewWindowFailure = new InvalidOperationException("실행하지 못함");

        // Act
        main.MoveTabToNewWindow(tab, DropPoint);
        await main.PendingWork;

        // Assert
        Assert.Same(tab, Assert.Single(main.Tabs.Tabs));
        Assert.Equal(UiText.NewWindowFailed, main.StatusMessage);
        var entry = Assert.Single(_logger.Entries, entry => entry.Level == "WARN");
        Assert.DoesNotContain("guide", entry.Message, StringComparison.OrdinalIgnoreCase);
    }

    private MainViewModel CreateMain() => NoSyncContext.Create(() =>
    {
        var tree = new FolderTreeViewModel(_treeService, _logger, new FavoritesList([]), NullFolderWatcher.Instance, _time);
        var document = new DocumentViewModel(
            _codec, _viewer, _dialogs, _logger, _time, _ => new FileMetadata(1, _time.GetUtcNow()), new FakeTextBufferFactory());
        var services = new MainServices(_dialogs, _shell, _logger, _time)
        {
            FileExists = _codec.Exists,
            DirectoryExists = _treeService.FolderExists,
            Files = _files,
        };
        return new MainViewModel(tree, document, _viewer, services);
    });

    private async Task<(MainViewModel main, TreeNodeViewModel docs)> CreateMainAtDocsAsync()
    {
        var main = CreateMain();
        await main.InitializeAsync(new StartupRequest.OpenFolder(Docs), CancellationToken.None);
        return (main, main.Tree.SelectedNode!);
    }

    private async Task<(MainViewModel main, TreeNodeViewModel docs)> CreateMainEditingGuideAsync()
    {
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        await main.ToggleEditCommand.ExecuteAsync();
        ((FakeTextBuffer)main.Tabs.ActiveTab!.Buffer!).Type("# 안내 고침");
        return (main, docs);
    }

    private static async Task RunAsync(MainViewModel main, Core.Mvvm.RelayCommand<DocumentTabViewModel> command, DocumentTabViewModel tab)
    {
        command.Execute(tab);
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
