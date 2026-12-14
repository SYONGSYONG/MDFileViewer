using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.ViewModels;

/// <summary>이름을 바꾸거나 옮긴 뒤 링크 고치기 (01 F-55, 02 §17.37).</summary>
public sealed class MainViewModelLinkFixTests
{
    private const string Docs = @"C:\Docs";
    private const string Guide = @"C:\Docs\guide.md";
    private const string Readme = @"C:\Docs\readme.md";
    private const string Note = @"C:\Docs\Sub\note.md";

    private readonly FakeFolderTreeService _treeService = new();
    private readonly FakeTextFileCodec _codec = new();
    private readonly FakeViewerHost _viewer = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeAppLogger _logger = new();
    private readonly FakeMarkdownFileFinder _finder = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero));
    private readonly FakeFileOperations _files;

    public MainViewModelLinkFixTests()
    {
        _files = new FakeFileOperations(_treeService, _codec);
        _treeService.Drives.Add(new TreeEntry(@"C:\", "로컬 디스크 (C:)", TreeNodeKind.LocalDrive));
        _treeService.AddFolder(@"C:\", "Docs");
        _treeService.AddFolder(Docs, "Other", "Sub");
        _treeService.AddFolder(@"C:\Docs\Sub");
        _treeService.AddFolder(@"C:\Docs\Other");
        _files.AddFile(Guide, "[메모](Sub/note.md)");
        _files.AddFile(Readme, "[안내](guide.md#시작)");
        _files.AddFile(Note, "[안내](../guide.md)");
    }

    [Fact]
    public async Task RenameFile_AsksThenFixesLinksToIt()
    {
        // Arrange
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "manual";

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert — 이름을 바꾼 문서를 가리키던 두 문서를 고친다. 고친 문서의 이름을 보여 주고 묻는다
        var confirm = Assert.Single(_dialogs.Confirms);
        Assert.Equal((UiText.LinkFixTitle, UiText.LinkFixButton), (confirm.Title, confirm.ConfirmButtonText));
        Assert.Contains("readme.md", confirm.Message, StringComparison.Ordinal);
        Assert.Contains("note.md", confirm.Message, StringComparison.Ordinal);
        Assert.Equal(
            [(Note, "[안내](../manual.md)"), (Readme, "[안내](manual.md#시작)")],
            _codec.Writes.Select(write => (write.Path, write.Text)).OrderBy(write => write.Path, StringComparer.Ordinal));
        Assert.Equal(string.Format(UiText.LinkFixDoneFormat, 2, 2), main.StatusMessage);
    }

    [Fact]
    public async Task CutPasteFile_FixesItsOwnLinksAndLinksToIt()
    {
        // Arrange
        _finder.SetFiles(Docs, "readme.md", @"Other\guide.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();

        // Act
        main.CutCommand.Execute(Child(docs, "guide.md"));
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert — 옮긴 문서가 밖을 가리키던 링크도 새 자리에서 맞게 적는다
        Assert.Contains((@"C:\Docs\Other\guide.md", "[메모](../Sub/note.md)"), _codec.Writes.Select(write => (write.Path, write.Text)));
        Assert.Contains((Readme, "[안내](Other/guide.md#시작)"), _codec.Writes.Select(write => (write.Path, write.Text)));
        Assert.Contains((Note, "[안내](../Other/guide.md)"), _codec.Writes.Select(write => (write.Path, write.Text)));
    }

    [Fact]
    public async Task RenameFolder_FixesLinksIntoIt()
    {
        // Arrange — 이름을 바꾼 폴더 안의 문서가 밖을 가리키는 링크는 깊이가 같아 그대로 맞다
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Notes\note.md");
        _finder.SetFiles(@"C:\Docs\Notes", "note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, Child(docs, "Sub"));

        // Assert
        var write = Assert.Single(_codec.Writes);
        Assert.Equal((Guide, "[메모](Notes/note.md)"), (write.Path, write.Text));
    }

    [Fact]
    public async Task Declined_WritesNothingAndShowsTheRename()
    {
        // Arrange
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "manual";
        _dialogs.ConfirmResult = false;

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert
        Assert.Single(_dialogs.Confirms);
        Assert.Empty(_codec.Writes);
        Assert.Equal(string.Format(UiText.DocumentRenamedFormat, "manual.md"), main.StatusMessage);
        Assert.False(main.IsFileOperationRunning);
    }

    [Fact]
    public async Task NoLinksToFix_DoesNotAsk()
    {
        // Arrange
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "manual";

        // Act — readme를 고치면 아무것도 그것을 가리키지 않는다
        await RunAsync(main, main.RenameFileCommand, Child(docs, "readme.md"));

        // Assert
        Assert.Empty(_dialogs.Confirms);
        Assert.Empty(_codec.Writes);
        Assert.Equal(string.Format(UiText.DocumentRenamedFormat, "manual.md"), main.StatusMessage);
    }

    [Fact]
    public async Task UnsavedTab_IsSkippedAndTold()
    {
        // Arrange — readme를 편집하다 저장하지 않았다
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "readme.md");
        await main.ToggleEditCommand.ExecuteAsync();
        ((FakeTextBuffer)main.Tabs.ActiveTab!.Buffer!).Type("[안내](guide.md) 고침");
        _dialogs.PromptResult = "manual";

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert — 편집 중인 내용을 덮지 않는다
        Assert.Contains(string.Format(UiText.LinkFixSkippedUnsavedFormat, 1), Assert.Single(_dialogs.Confirms).Message, StringComparison.Ordinal);
        Assert.Equal(Note, Assert.Single(_codec.Writes).Path);
        Assert.Equal("[안내](guide.md) 고침", main.Tabs.ActiveTab.Buffer!.GetText());
    }

    [Fact]
    public async Task VisibleTab_ShowsTheFixedText()
    {
        // Arrange
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "readme.md");
        _dialogs.PromptResult = "manual";

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert
        Assert.Equal(Readme, main.Document.FilePath);
        Assert.Equal("[안내](manual.md#시작)", main.Document.Content!.Text);
    }

    [Fact]
    public async Task EditingTabWithoutChanges_TakesTheFixedText()
    {
        // Arrange — readme를 편집 모드로 열어 두고 바꾸지 않았다. 보이는 탭은 guide다
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "readme.md");
        await main.ToggleEditCommand.ExecuteAsync();
        var readme = main.Tabs.ActiveTab!;
        var sub = Child(docs, "Sub");
        sub.IsExpanded = true;
        await sub.ChildrenLoaded;
        await OpenPinnedAsync(main, sub, "note.md");
        _dialogs.PromptResult = "manual";

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert
        Assert.Equal("[안내](manual.md#시작)", readme.Buffer!.GetText());
        Assert.False(readme.IsDirty);
    }

    [Fact]
    public async Task WriteFailure_FixesTheRestAndTellsHowMany()
    {
        // Arrange
        _finder.SetFiles(Docs, "guide.md", "readme.md", @"Sub\note.md");
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "manual";
        _codec.WriteFailures.Enqueue(new UnauthorizedAccessException());

        // Act
        await RunAsync(main, main.RenameFileCommand, Child(docs, "guide.md"));

        // Assert
        Assert.Single(_codec.Writes);
        Assert.Equal(string.Format(UiText.LinkFixPartFailedFormat, 1, 1, 1), main.StatusMessage);
    }

    private MainViewModel CreateMain() => NoSyncContext.Create(() =>
    {
        var tree = new FolderTreeViewModel(_treeService, _logger, new FavoritesList([]), NullFolderWatcher.Instance, _time);
        var document = new DocumentViewModel(
            _codec, _viewer, _dialogs, _logger, _time, _ => new FileMetadata(1, _time.GetUtcNow()), new FakeTextBufferFactory());
        var services = new MainServices(_dialogs, new FakeShellLauncher(), _logger, _time)
        {
            FileExists = _codec.Exists, DirectoryExists = _treeService.FolderExists, Files = _files, Codec = _codec, FileFinder = _finder,
        };
        return new MainViewModel(tree, document, _viewer, services);
    });

    private async Task<(MainViewModel main, TreeNodeViewModel docs)> CreateMainAtDocsAsync()
    {
        var main = CreateMain();
        await main.InitializeAsync(new StartupRequest.OpenFolder(Docs), CancellationToken.None);
        return (main, main.Tree.SelectedNode!);
    }

    private static async Task RunAsync(MainViewModel main, Core.Mvvm.RelayCommand<TreeNodeViewModel> command, TreeNodeViewModel node)
    {
        command.Execute(node);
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
