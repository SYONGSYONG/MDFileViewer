using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.ViewModels;

/// <summary>
/// 트리에서 하는 폴더 관리, 잘라내기·복사·붙여넣기, 탭 옮기기 명령 (01 F-43·F-44·F-45, 02 §17.33).
/// </summary>
public sealed class MainViewModelFoldersTests
{
    private const string Docs = @"C:\Docs";
    private const string Sub = @"C:\Docs\Sub";
    private const string Other = @"C:\Docs\Other";
    private const string Guide = @"C:\Docs\guide.md";
    private const string Readme = @"C:\Docs\readme.md";
    private const string Note = @"C:\Docs\Sub\note.md";
    private const string Deep = @"C:\Docs\Sub\Deep";
    private const string DeepNote = @"C:\Docs\Sub\Deep\deep.md";

    private readonly FakeFolderTreeService _treeService = new();
    private readonly FakeTextFileCodec _codec = new();
    private readonly FakeViewerHost _viewer = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeAppLogger _logger = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 26, 0, 0, 0, TimeSpan.Zero));
    private readonly FavoritesList _favorites = new([]);
    private readonly FakeFolderWatcher _watcher = new();

    // 기본은 그 자리에서 바로 한다. 테스트가 바꿔 기다리게 하거나 취소를 흉내 낸다
    private Func<Action, Task>? _fileWork;
    private readonly FakeFileOperations _files;

    public MainViewModelFoldersTests()
    {
        _files = new FakeFileOperations(_treeService, _codec);
        _treeService.Drives.Add(new TreeEntry(@"C:\", "로컬 디스크 (C:)", TreeNodeKind.LocalDrive));
        _treeService.AddFolder(@"C:\", "Docs");
        _treeService.AddFolder(Docs, "Other", "Sub");
        _treeService.AddFolder(Sub);
        _treeService.AddFolder(Other);
        _files.AddFile(Guide, "# 안내");
        _files.AddFile(Readme, "# 읽어 보기");
        _files.AddFile(Note, "# 메모");
    }

    [Fact]
    public async Task FolderCommands_OnlyApplyToPlainFolders()
    {
        // Arrange
        _favorites.Add(Sub);
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = Child(docs, "Sub");
        var guide = Child(docs, "guide.md");
        var drive = docs.Parent!;
        var favoriteEntry = main.Tree.Roots.Single(root => root.Kind == TreeNodeKind.Favorites).Children.Single();

        // Act & Assert — 새 폴더는 폴더·드라이브·즐겨찾기 항목에, 이름 바꾸기·삭제는 보통 폴더에만
        Assert.True(main.NewFolderCommand.CanExecute(docs));
        Assert.True(main.NewFolderCommand.CanExecute(drive));
        Assert.True(main.NewFolderCommand.CanExecute(favoriteEntry));
        Assert.False(main.NewFolderCommand.CanExecute(guide));
        Assert.True(main.RenameFolderCommand.CanExecute(sub));
        Assert.True(main.DeleteFolderCommand.CanExecute(sub));
        Assert.False(main.RenameFolderCommand.CanExecute(guide));
        Assert.False(main.RenameFolderCommand.CanExecute(drive));
        Assert.False(main.DeleteFolderCommand.CanExecute(drive));
        Assert.False(main.RenameFolderCommand.CanExecute(favoriteEntry));
        Assert.False(main.DeleteFolderCommand.CanExecute(favoriteEntry));
    }

    [Fact]
    public async Task NewFolder_SuggestsDefaultNameAndExplainsBadNames()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();

        // Act — 취소한다
        await RunAsync(main, main.NewFolderCommand, docs);

        // Assert
        var request = Assert.Single(_dialogs.PromptRequests);
        Assert.Equal(UiText.NewFolderTitle, request.Title);
        Assert.Equal("새 폴더", request.InitialText);
        Assert.Equal("새 폴더".Length, request.SelectionLength);
        Assert.Null(request.Validate("자료"));
        Assert.Equal(UiText.FileNameInvalidCharacters, request.Validate("a/b"));
        Assert.Equal(UiText.FolderNameEndsWithDot, request.Validate("끝."));
        Assert.Null(request.ValidateOnConfirm("자료"));
        Assert.Equal(UiText.FileNameExists, request.ValidateOnConfirm("sub"));
        Assert.Equal(UiText.FileNameExists, request.ValidateOnConfirm("guide.md"));
        Assert.Empty(_files.CreatedFolders);
    }

    [Fact]
    public async Task NewFolder_DefaultNameTaken_SuggestsNextNumber()
    {
        // Arrange
        _treeService.AddFolder(Docs, "Other", "Sub", "새 폴더");
        _treeService.AddFolder(@"C:\Docs\새 폴더");
        var (main, docs) = await CreateMainAtDocsAsync();

        // Act
        await RunAsync(main, main.NewFolderCommand, docs);

        // Assert
        Assert.Equal("새 폴더 2", Assert.Single(_dialogs.PromptRequests).InitialText);
    }

    [Fact]
    public async Task NewFolder_CreatesShowsAndSelectsIt()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = " 자료 ";

        // Act
        await RunAsync(main, main.NewFolderCommand, docs);

        // Assert
        const string created = @"C:\Docs\자료";
        Assert.Equal([created], _files.CreatedFolders);
        Assert.Contains(docs.Children, child => child.FullPath == created);
        Assert.Equal(created, main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.FolderCreatedFormat, "자료"), main.StatusMessage);
        Assert.Empty(_dialogs.Errors);
    }

    [Fact]
    public async Task NewFolder_Fails_ShowsErrorWithoutPathInLog()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "자료";
        _files.NextFailure = new UnauthorizedAccessException("쓸 수 없는 폴더");

        // Act
        await RunAsync(main, main.NewFolderCommand, docs);

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.CreateFolderFailedMessage), Assert.Single(_dialogs.Errors));
        var entry = Assert.Single(_logger.Entries, entry => entry.Level == "WARN");
        Assert.DoesNotContain("Docs", entry.Message);
    }

    [Fact]
    public async Task RenameFolder_OpenDocumentsInside_KeepTabsAndFollow()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await OpenPinnedAsync(main, sub, "note.md");
        var noteTab = main.Tabs.ActiveTab!;
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        const string renamed = @"C:\Docs\Notes";
        var request = Assert.Single(_dialogs.PromptRequests);
        Assert.Equal("Sub", request.InitialText);
        Assert.Equal("Sub".Length, request.SelectionLength);
        Assert.Equal([(Sub, renamed)], _files.Renamed);
        Assert.Equal([guideTab, noteTab], main.Tabs.Tabs);
        Assert.Equal(Guide, guideTab.FilePath);
        Assert.Equal(@"C:\Docs\Notes\note.md", noteTab.FilePath);
        Assert.Equal(@"C:\Docs\Notes\note.md", main.Document.FilePath);
        Assert.Contains(docs.Children, child => child.FullPath == renamed);
        Assert.DoesNotContain(docs.Children, child => child.FullPath == Sub);
        Assert.Equal(@"C:\Docs\Notes\note.md", main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.DocumentRenamedFormat, "Notes"), main.StatusMessage);
    }

    [Fact]
    public async Task RenameFolder_KeepsFoldersExpandedAndRecentDocumentsFollow()
    {
        // Arrange — 01 F-43 보완(2026-12-14): 펼쳐 둔 폴더가 접힌 채로 나타나지 않고, 최근 문서의 옛 경로가 남지 않는다
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await ExpandAsync(main, Child(sub, "Deep"));
        await OpenPinnedAsync(main, sub, "note.md");
        await OpenPinnedAsync(main, docs, "guide.md");
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        var notes = Child(docs, "Notes");
        Assert.True(notes.IsExpanded);
        Assert.True(Child(notes, "Deep").IsExpanded);
        Assert.Contains(@"C:\Docs\Notes\note.md", main.RecentDocuments.Paths);
        Assert.DoesNotContain(Note, main.RecentDocuments.Paths);
    }

    [Fact]
    public async Task CutPaste_Folder_KeepsItsFoldersExpanded()
    {
        // Arrange
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await ExpandAsync(main, Child(sub, "Deep"));

        // Act
        main.CutCommand.Execute(sub);
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        var moved = Child(Child(docs, "Other"), "Sub");
        Assert.True(moved.IsExpanded);
        Assert.True(Child(moved, "Deep").IsExpanded);
    }

    [Fact]
    public async Task RenameFolder_NoOpenDocumentInside_SelectsTheRenamedFolder()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Equal(@"C:\Docs\Notes", main.Tree.SelectedNode!.FullPath);
    }

    [Fact]
    public async Task RenameFolder_UnsavedDocumentInside_AsksToSaveFirst()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await EditAsync(main, sub, "note.md");

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        Assert.Equal((UiText.RenameTitle, UiText.FolderUnsavedMessage), Assert.Single(_dialogs.Infos));
        Assert.Empty(_dialogs.PromptRequests);
        Assert.Empty(_files.Renamed);
    }

    [Fact]
    public async Task RenameFolder_FavoritesFollow()
    {
        // Arrange
        _favorites.Add(@"C:\Elsewhere");
        _favorites.Add(Sub);
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Equal([@"C:\Elsewhere", @"C:\Docs\Notes"], _favorites.Paths);
    }

    [Fact]
    public async Task RenameFolder_SameNameOrTakenName_DoesNothing()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = Child(docs, "Sub");

        // Act — 같은 이름, 그다음 이미 있는 이름
        _dialogs.PromptResult = "Sub";
        await RunAsync(main, main.RenameFolderCommand, sub);
        _dialogs.PromptResult = "Other";
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        Assert.Empty(_files.Renamed);
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.FileNameExists), Assert.Single(_dialogs.Errors));
    }

    [Fact]
    public async Task RenameFolder_Fails_KeepsTabsAndFavorites()
    {
        // Arrange
        _favorites.Add(Sub);
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await OpenPinnedAsync(main, sub, "note.md");
        _dialogs.PromptResult = "Notes";
        _files.NextFailure = new IOException("다른 프로그램이 쓰는 중");

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.RenameFailedMessage), Assert.Single(_dialogs.Errors));
        Assert.Equal(Note, main.Tabs.ActiveTab!.FilePath);
        Assert.Equal([Sub], _favorites.Paths);
    }

    [Fact]
    public async Task DeleteFolder_AsksThenRecyclesAndClosesTabsInside()
    {
        // Arrange
        _favorites.Add(Sub);
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await OpenPinnedAsync(main, sub, "note.md");

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.Equal(
            (UiText.DeleteFolderTitle, string.Format(UiText.RecycleFolderConfirmFormat, "Sub"), UiText.RecycleButton),
            Assert.Single(_dialogs.Confirms));
        Assert.Equal([(Sub, true)], _files.Deleted);
        Assert.Equal(Guide, Assert.Single(main.Tabs.Tabs).FilePath);
        Assert.Equal(Guide, main.Document.FilePath);
        Assert.Empty(_favorites.Paths);
        Assert.DoesNotContain(docs.Children, child => child.FullPath == Sub);
        Assert.Equal(Guide, main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.DocumentRecycledFormat, "Sub"), main.StatusMessage);
        Assert.Empty(_dialogs.SaveQuestions);
    }

    [Fact]
    public async Task DeleteFolder_SelectedWithNoTabsLeft_SelectsTheParent()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = Child(docs, "Sub");
        sub.IsSelected = true;
        await main.PendingWork;

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.Equal(Docs, main.Tree.SelectedNode!.FullPath);
    }

    [Fact]
    public async Task DeleteFolder_Cancelled_KeepsEverything()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        _dialogs.ConfirmResult = false;

        // Act
        await RunAsync(main, main.DeleteFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Empty(_files.Deleted);
        Assert.Contains(docs.Children, child => child.FullPath == Sub);
    }

    [Fact]
    public async Task DeleteFolder_NoRecycleBin_WarnsItIsPermanent()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        _files.HasRecycleBin = false;

        // Act
        await RunAsync(main, main.DeleteFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Equal(
            (UiText.DeleteFolderTitle, string.Format(UiText.DeleteFolderPermanentlyConfirmFormat, "Sub"), UiText.DeleteButton),
            Assert.Single(_dialogs.Confirms));
        Assert.Equal([(Sub, false)], _files.Deleted);
        Assert.Equal(string.Format(UiText.DocumentDeletedFormat, "Sub"), main.StatusMessage);
    }

    [Fact]
    public async Task DeleteFolder_UnsavedDocumentInside_WarnsAndClosesWithoutAsking()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await EditAsync(main, sub, "note.md");

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.Contains(UiText.DeleteUnsavedWarning, Assert.Single(_dialogs.Confirms).Message);
        Assert.Empty(_dialogs.SaveQuestions);
        Assert.Empty(main.Tabs.Tabs);
        Assert.Empty(_codec.Writes);
    }

    [Fact]
    public async Task DeleteFolder_Fails_KeepsTabs()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await EditAsync(main, sub, "note.md");
        _files.NextFailure = new IOException("다른 프로그램이 쓰는 중");

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.DeleteFailedMessage), Assert.Single(_dialogs.Errors));
        Assert.True(Assert.Single(main.Tabs.Tabs).IsDirty);
    }

    [Fact]
    public async Task TransferCommands_ApplyToFilesAndPlainFolders_PasteNeedsSomethingCopied()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var guide = Child(docs, "guide.md");
        var sub = Child(docs, "Sub");
        var drive = docs.Parent!;

        // Act & Assert
        Assert.True(main.CutCommand.CanExecute(guide));
        Assert.True(main.CopyCommand.CanExecute(sub));
        Assert.False(main.CutCommand.CanExecute(drive));
        Assert.False(main.CopyCommand.CanExecute(drive));
        Assert.False(main.PasteCommand.CanExecute(docs));

        main.CopyCommand.Execute(guide);

        Assert.True(main.PasteCommand.CanExecute(docs));
        Assert.True(main.PasteCommand.CanExecute(drive));
        Assert.True(main.PasteCommand.CanExecute(guide));
        Assert.Equal(string.Format(UiText.ClipboardCopiedFormat, "guide.md"), main.StatusMessage);
    }

    [Fact]
    public async Task Cut_MarksTheNode_UntilSomethingElseIsTaken()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var guide = Child(docs, "guide.md");
        var readme = Child(docs, "readme.md");

        // Act & Assert
        main.CutCommand.Execute(guide);
        Assert.True(guide.IsCut);
        Assert.Equal(string.Format(UiText.ClipboardCutFormat, "guide.md"), main.StatusMessage);

        main.CopyCommand.Execute(readme);
        Assert.False(guide.IsCut);
        Assert.False(readme.IsCut);
    }

    [Fact]
    public async Task CutPaste_FileIntoAnotherFolder_MovesItAndTheTabFollows()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var tab = main.Tabs.ActiveTab!;
        var guide = Child(docs, "guide.md");

        // Act
        main.CutCommand.Execute(guide);
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        const string moved = @"C:\Docs\Other\guide.md";
        Assert.Equal([(Guide, moved)], _files.Renamed);
        Assert.Same(tab, Assert.Single(main.Tabs.Tabs));
        Assert.Equal(moved, tab.FilePath);
        Assert.Equal(moved, main.Document.FilePath);
        Assert.DoesNotContain(docs.Children, child => child.FullPath == Guide);
        Assert.Equal(moved, main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.MovedFormat, "guide.md"), main.StatusMessage);
        Assert.False(main.PasteCommand.CanExecute(docs));
    }

    [Fact]
    public async Task CutPaste_IntoTheSameFolder_DoesNothing()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CutCommand.Execute(Child(docs, "guide.md"));

        // Act — 폴더에 붙여도, 그 폴더의 다른 파일에 붙여도 같은 폴더다
        await RunAsync(main, main.PasteCommand, docs);
        await RunAsync(main, main.PasteCommand, Child(docs, "readme.md"));

        // Assert
        Assert.Empty(_files.Renamed);
        Assert.Empty(_dialogs.Errors);
        Assert.Equal(UiText.PasteSameFolder, main.StatusMessage);
    }

    [Fact]
    public async Task CutPaste_TargetHasTheSameName_DoesNotOverwrite()
    {
        // Arrange
        _files.AddFile(@"C:\Docs\Other\guide.md", "# 다른 안내");
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CutCommand.Execute(Child(docs, "guide.md"));

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal((UiText.PasteTitle, UiText.FileNameExists), Assert.Single(_dialogs.Infos));
        Assert.Empty(_files.Renamed);
        Assert.True(main.PasteCommand.CanExecute(docs));
    }

    [Fact]
    public async Task CutPaste_UnsavedDocument_AsksToSaveFirst()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await EditAsync(main, docs, "guide.md");
        main.CutCommand.Execute(Child(docs, "guide.md"));

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal((UiText.PasteTitle, UiText.MoveUnsavedMessage), Assert.Single(_dialogs.Infos));
        Assert.Empty(_files.Renamed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Paste_FolderIntoItself_IsRefused(bool isCut)
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        (isCut ? main.CutCommand : main.CopyCommand).Execute(sub);

        // Act — 폴더 자신에, 그리고 그 안의 파일(= 그 폴더)에
        await RunAsync(main, main.PasteCommand, sub);
        await RunAsync(main, main.PasteCommand, Child(sub, "note.md"));

        // Assert
        Assert.Equal(2, _dialogs.Infos.Count);
        Assert.All(_dialogs.Infos, info => Assert.Equal((UiText.PasteTitle, UiText.PasteIntoItself), info));
        Assert.Empty(_files.Renamed);
        Assert.Empty(_files.CopiedFolders);
    }

    [Fact]
    public async Task CutPaste_Folder_MovesTabsAndFavoritesWithIt()
    {
        // Arrange
        _favorites.Add(Sub);
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await OpenPinnedAsync(main, sub, "note.md");
        var tab = main.Tabs.ActiveTab!;

        // Act
        main.CutCommand.Execute(sub);
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal([(Sub, @"C:\Docs\Other\Sub")], _files.Renamed);
        Assert.Equal(@"C:\Docs\Other\Sub\note.md", tab.FilePath);
        Assert.Equal(@"C:\Docs\Other\Sub\note.md", main.Document.FilePath);
        Assert.Equal([@"C:\Docs\Other\Sub"], _favorites.Paths);
        Assert.DoesNotContain(docs.Children, child => child.FullPath == Sub);
        Assert.Equal(string.Format(UiText.MovedFormat, "Sub"), main.StatusMessage);
    }

    [Fact]
    public async Task CopyPaste_IntoTheSameFolder_NamesTheCopies()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "guide.md"));

        // Act — 복사해 둔 것은 여러 번 붙일 수 있다
        await RunAsync(main, main.PasteCommand, docs);
        await RunAsync(main, main.PasteCommand, docs);

        // Assert
        Assert.Equal(
            [(Guide, @"C:\Docs\guide - 복사본.md"), (Guide, @"C:\Docs\guide - 복사본 2.md")],
            _files.Copied);
        Assert.Contains(docs.Children, child => child.FullPath == @"C:\Docs\guide - 복사본.md");
        Assert.Equal(@"C:\Docs\guide - 복사본 2.md", main.Tree.SelectedNode!.FullPath);
        Assert.Equal(string.Format(UiText.CopiedFormat, "guide - 복사본 2.md"), main.StatusMessage);
        Assert.Empty(main.Tabs.Tabs);
    }

    [Fact]
    public async Task CopyPaste_OnAFileNode_PastesIntoThatFilesFolder()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        main.CopyCommand.Execute(Child(sub, "note.md"));

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "guide.md"));

        // Assert
        Assert.Equal([(Note, @"C:\Docs\note.md")], _files.Copied);
    }

    [Fact]
    public async Task CopyPaste_Folder_CopiesTheWholeFolder()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "Sub"));

        // Act — 다른 폴더에, 그리고 같은 폴더에
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));
        await RunAsync(main, main.PasteCommand, docs);

        // Assert
        Assert.Equal([(Sub, @"C:\Docs\Other\Sub"), (Sub, @"C:\Docs\Sub - 복사본")], _files.CopiedFolders);
        Assert.Contains(docs.Children, child => child.FullPath == @"C:\Docs\Sub - 복사본");
        Assert.Equal(@"C:\Docs\Sub - 복사본", main.Tree.SelectedNode!.FullPath);
    }

    [Fact]
    public async Task Paste_SourceNoLongerExists_TellsAndForgetsIt()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "guide.md"));
        _files.Delete(Guide, toRecycleBin: false);

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.PasteSourceGone), Assert.Single(_dialogs.Errors));
        Assert.Empty(_files.Copied);
        Assert.False(main.PasteCommand.CanExecute(docs));
    }

    [Fact]
    public async Task CopyPaste_Fails_ShowsError()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "guide.md"));
        _files.NextFailure = new UnauthorizedAccessException("쓸 수 없는 폴더");

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.CopyFailedMessage), Assert.Single(_dialogs.Errors));
    }

    [Fact]
    public async Task CutPaste_Fails_ShowsErrorKeepsTheTabAndRereadsBothFolders()
    {
        // Arrange — 다른 드라이브로 폴더를 옮기다 실패하면 일부만 옮겨진 채일 수 있다(리뷰 2026-11-26)
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        main.CutCommand.Execute(Child(docs, "guide.md"));
        _files.NextFailure = new IOException("다른 프로그램이 쓰는 중");
        _treeService.ChildRequests.Clear();

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Equal((UiText.FileOperationFailedTitle, UiText.MoveFailedMessage), Assert.Single(_dialogs.Errors));
        Assert.Equal(Guide, main.Tabs.ActiveTab!.FilePath);
        Assert.Contains(Docs, _treeService.ChildRequests);
        Assert.Contains(Other, _treeService.ChildRequests);
        Assert.True(main.PasteCommand.CanExecute(docs));
    }

    [Fact]
    public async Task CopyPaste_FolderFails_RereadsTheTargetFolder()
    {
        // Arrange — 일부만 든 복사본이 남았을 수 있다
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "Sub"));
        _files.NextFailure = new IOException("디스크가 가득 참");
        _treeService.ChildRequests.Clear();

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Single(_dialogs.Errors);
        Assert.Contains(Other, _treeService.ChildRequests);
    }

    [Fact]
    public async Task DeleteFolder_Fails_RereadsTheTree()
    {
        // Arrange — 안의 것을 지우다 실패하면 일부만 지워진 채 남는다
        var (main, docs) = await CreateMainAtDocsAsync();
        _files.NextFailure = new IOException("다른 프로그램이 쓰는 중");
        _treeService.ChildRequests.Clear();

        // Act
        await RunAsync(main, main.DeleteFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Contains(Docs, _treeService.ChildRequests);
    }

    [Fact]
    public async Task DeleteFolder_HoldingSomethingInside_ForgetsIt()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        main.CopyCommand.Execute(Child(sub, "note.md"));

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.False(main.PasteCommand.CanExecute(docs));
    }

    [Fact]
    public async Task Cut_StaysMarkedOnANodeRecreatedForTheSamePath()
    {
        // Arrange — 트리를 다시 읽으면 같은 경로의 노드가 새 인스턴스가 될 수 있다(리뷰 2026-11-26)
        _favorites.Add(Docs);
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CutCommand.Execute(Child(docs, "guide.md"));
        var favoriteDocs = await ExpandAsync(main, main.Tree.Roots.Single(root => root.Kind == TreeNodeKind.Favorites).Children.Single());

        // Act & Assert — 즐겨찾기 아래에 나중에 만들어진 같은 경로의 노드도 흐리다
        Assert.True(Child(favoriteDocs, "guide.md").IsCut);
        Assert.False(Child(favoriteDocs, "readme.md").IsCut);

        main.CopyCommand.Execute(Child(docs, "readme.md"));

        Assert.False(Child(favoriteDocs, "guide.md").IsCut);
    }

    [Fact]
    public async Task Paste_IntoAFavoriteEntry_AlsoRefreshesTheSameFolderUnderThisPc()
    {
        // Arrange — 같은 폴더가 즐겨찾기 아래와 내 PC 아래에 함께 보인다
        _favorites.Add(Docs);
        var (main, docs) = await CreateMainAtDocsAsync();
        var favoriteDocs = await ExpandAsync(main, main.Tree.Roots.Single(root => root.Kind == TreeNodeKind.Favorites).Children.Single());
        main.CopyCommand.Execute(Child(docs, "guide.md"));

        // Act
        await RunAsync(main, main.PasteCommand, favoriteDocs);

        // Assert
        const string copy = @"C:\Docs\guide - 복사본.md";
        Assert.Contains(favoriteDocs.Children, child => child.FullPath == copy);
        Assert.Contains(docs.Children, child => child.FullPath == copy);
    }

    [Fact]
    public async Task CopyPaste_IntoADriveRoot_Works()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        main.CopyCommand.Execute(Child(docs, "guide.md"));

        // Act
        await RunAsync(main, main.PasteCommand, docs.Parent!);

        // Assert
        Assert.Equal([(Guide, @"C:\guide.md")], _files.Copied);
        Assert.Contains(docs.Parent!.Children, child => child.FullPath == @"C:\guide.md");
    }

    [Fact]
    public async Task MoveTabCommands_ReorderAndStopAtTheEnds()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        await OpenPinnedAsync(main, docs, "guide.md");
        var guideTab = main.Tabs.ActiveTab!;
        await OpenPinnedAsync(main, docs, "readme.md");
        var readmeTab = main.Tabs.ActiveTab!;

        // Act & Assert
        Assert.False(main.MoveTabLeftCommand.CanExecute(guideTab));
        Assert.True(main.MoveTabRightCommand.CanExecute(guideTab));
        Assert.False(main.MoveTabRightCommand.CanExecute(readmeTab));

        main.MoveTabRightCommand.Execute(guideTab);

        Assert.Equal([readmeTab, guideTab], main.Tabs.Tabs);
        Assert.Same(readmeTab, main.Tabs.ActiveTab);
    }

    // Windows는 하위 폴더에 감시 핸들이 열려 있으면 위 폴더의 이름 바꾸기·옮기기를 "접근 거부"(IOException)로 막는다(2026-12-05 실제 디스크에서 재현, `FileOperationsTests`).
    // 그 폴더 자신을 감시하는 것은 막지 않는다
    private void RefuseChangeWhileWatchedBelow() =>
        _files.BeforeChange = target =>
        {
            if (_watcher.Active.Any(watch => !string.Equals(watch.Folder, target, StringComparison.OrdinalIgnoreCase)
                && PathScope.IsInside(watch.Folder, target)))
            {
                throw new IOException("Access to the path is denied (하위 폴더를 감시 중)");
            }
        };

    private void AddDeepFolderUnderSub()
    {
        _treeService.AddFolder(Sub, "Deep");
        _treeService.AddFolder(Deep);
        _files.AddFile(DeepNote, "# 깊은 메모");
    }

    [Fact]
    public async Task RenameFolder_WithWatchedSubfolderAndOpenDocumentBelow_StopsThoseWatchesFirst()
    {
        // Arrange — 하위 폴더를 펼치고 그 안의 문서를 연 채 위 폴더의 이름을 바꾸는 흔한 경우
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        var deep = await ExpandAsync(main, Child(sub, "Deep"));
        await OpenPinnedAsync(main, deep, "deep.md");
        Assert.Contains(_watcher.Active, watch => watch.Folder == Deep);
        RefuseChangeWhileWatchedBelow();
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal([(Sub, @"C:\Docs\Notes")], _files.Renamed);
        Assert.Equal(@"C:\Docs\Notes\Deep\deep.md", main.Document.FilePath);
        Assert.DoesNotContain(_watcher.Active, watch => PathScope.IsInside(watch.Folder, Sub));
        Assert.Contains((@"C:\Docs\Notes\Deep", "deep.md"), _watcher.Active);
    }

    [Fact]
    public async Task RenameFolder_Fails_WatchesInsideResume()
    {
        // Arrange
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        var deep = await ExpandAsync(main, Child(sub, "Deep"));
        await OpenPinnedAsync(main, deep, "deep.md");
        var before = _watcher.Active.Where(watch => PathScope.IsInside(watch.Folder, Sub)).Order().ToList();
        _dialogs.PromptResult = "Notes";
        _files.NextFailure = new IOException("다른 프로그램이 쓰는 중");

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert — 펼친 Sub·Deep과 보이는 문서의 감시가 다시 걸려 있다
        Assert.Single(_dialogs.Errors);
        Assert.Contains((Sub, (string?)null), before);
        Assert.Contains((Deep, (string?)null), before);
        Assert.Contains((Deep, "deep.md"), before);
        Assert.Equal(before, _watcher.Active.Where(watch => PathScope.IsInside(watch.Folder, Sub)).Order().ToList());
    }

    [Fact]
    public async Task CutPaste_FolderWithWatchedSubfolder_StopsThoseWatchesFirst()
    {
        // Arrange
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await ExpandAsync(main, Child(sub, "Deep"));
        RefuseChangeWhileWatchedBelow();
        main.CutCommand.Execute(sub);

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal([(Sub, @"C:\Docs\Other\Sub")], _files.Renamed);
    }

    [Fact]
    public async Task DeleteFolder_WithWatchedSubfolder_StopsThoseWatchesFirst()
    {
        // Arrange — 지우기는 실제 디스크에서 막히지 않았지만, 다 지울 때까지 옛 폴더의 감시가 알림을 내지 않게 먼저 멈춘다(리뷰 2026-12-05)
        AddDeepFolderUnderSub();
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        await ExpandAsync(main, Child(sub, "Deep"));
        RefuseChangeWhileWatchedBelow();

        // Act
        await RunAsync(main, main.DeleteFolderCommand, sub);

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal((Sub, true), _files.Deleted[0]);
        Assert.DoesNotContain(_watcher.Active, watch => PathScope.IsInside(watch.Folder, Sub));
    }

    [Fact]
    public async Task Copy_ThenRenameItsFolder_PasteCopiesFromTheNewPath()
    {
        // Arrange — 잡아 둔 경로가 옛 경로로 남으면 "없음"이 나오거나, 같은 이름으로 새로 생긴 다른 것을 복사한다(리뷰 2026-12-05)
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        main.CopyCommand.Execute(Child(sub, "note.md"));
        _dialogs.PromptResult = "Notes";
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal([(@"C:\Docs\Notes\note.md", @"C:\Docs\Other\note.md")], _files.Copied);
    }

    [Fact]
    public async Task Cut_ThenRenameItsFolder_StaysMarkedAtTheNewPath()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var sub = await ExpandAsync(main, Child(docs, "Sub"));
        main.CutCommand.Execute(Child(sub, "note.md"));
        _dialogs.PromptResult = "Notes";

        // Act
        await RunAsync(main, main.RenameFolderCommand, sub);

        // Assert
        Assert.Equal(@"C:\Docs\Notes\note.md", main.Tree.CutPath);
    }

    [Fact]
    public async Task Cut_ThenRenameTheFileItself_PasteMovesTheRenamedFile()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var guide = Child(docs, "guide.md");
        main.CutCommand.Execute(guide);
        _dialogs.PromptResult = "intro";
        await RunAsync(main, main.RenameFileCommand, guide);

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal([(Guide, @"C:\Docs\intro.md"), (@"C:\Docs\intro.md", @"C:\Docs\Other\intro.md")], _files.Renamed);
        Assert.Null(main.Tree.CutPath);
    }

    [Fact]
    public async Task WhileAFileOperationRuns_OtherFileWorkAndClosingWait()
    {
        // Arrange — 큰 폴더의 복사·옮기기·삭제는 화면 스레드 밖에서 돈다(리뷰 2026-12-05). 그동안 다른 파일 작업과 창 닫기를 받지 않는다
        var (main, docs) = await CreateMainAtDocsAsync();
        var release = new TaskCompletionSource();
        _fileWork = async work =>
        {
            await release.Task;
            work();
        };
        main.CopyCommand.Execute(Child(docs, "Sub"));
        main.PasteCommand.Execute(Child(docs, "Other"));
        Assert.True(main.IsFileOperationRunning);

        // Act
        main.DeleteFolderCommand.Execute(Child(docs, "Other"));
        main.NewFolderCommand.Execute(docs);
        var canClose = await main.ConfirmCloseAllAsync();

        // Assert
        Assert.Empty(_files.Deleted);
        Assert.Empty(_files.CreatedFolders);
        Assert.Empty(_dialogs.PromptRequests);
        Assert.False(canClose);
        Assert.Equal((UiText.FileOperationRunningTitle, UiText.CloseWhileFileOperationMessage), Assert.Single(_dialogs.Infos));
        release.SetResult();
        await main.PendingWork;
        Assert.False(main.IsFileOperationRunning);
        Assert.Equal([(Sub, @"C:\Docs\Other\Sub")], _files.CopiedFolders);
        Assert.True(await main.ConfirmCloseAllAsync());
    }

    [Fact]
    public async Task CopyPaste_CancelledInTheProgressWindow_SaysCancelledWithoutAnError()
    {
        // Arrange — 진행 창의 취소는 실패가 아니다
        var (main, docs) = await CreateMainAtDocsAsync();
        _fileWork = _ => Task.FromException(new OperationCanceledException());
        main.CopyCommand.Execute(Child(docs, "Sub"));

        // Act
        await RunAsync(main, main.PasteCommand, Child(docs, "Other"));

        // Assert
        Assert.Empty(_dialogs.Errors);
        Assert.Equal(UiText.FileOperationCancelled, main.StatusMessage);
        Assert.False(main.IsFileOperationRunning);
    }

    [Fact]
    public async Task DeleteFolder_RunsAsFileWork()
    {
        // Arrange
        var (main, docs) = await CreateMainAtDocsAsync();
        var ran = 0;
        _fileWork = work =>
        {
            ran++;
            work();
            return Task.CompletedTask;
        };

        // Act
        await RunAsync(main, main.DeleteFolderCommand, Child(docs, "Sub"));

        // Assert
        Assert.Equal(1, ran);
        Assert.Equal([(Sub, true)], _files.Deleted);
    }

    private MainViewModel CreateMain() => NoSyncContext.Create(() =>
    {
        var tree = new FolderTreeViewModel(_treeService, _logger, _favorites, _watcher, _time);
        var document = new DocumentViewModel(
            _codec, _viewer, _dialogs, _logger, _time, _ => new FileMetadata(1, _time.GetUtcNow()), new FakeTextBufferFactory());
        var services = new MainServices(_dialogs, new FakeShellLauncher(), _logger, _time) { FileExists = _codec.Exists, DirectoryExists = _treeService.FolderExists, Files = _files,
            Codec = _codec, FileFinder = new FakeMarkdownFileFinder(), Watcher = _watcher,
            RunFileWork = work => _fileWork?.Invoke(work) ?? MainServices.RunInline(work) };
        return new MainViewModel(tree, document, _viewer, services);
    });

    private async Task<(MainViewModel main, TreeNodeViewModel docs)> CreateMainAtDocsAsync()
    {
        var main = CreateMain();
        await main.InitializeAsync(new StartupRequest.OpenFolder(Docs), CancellationToken.None);
        return (main, main.Tree.SelectedNode!);
    }

    private static async Task<TreeNodeViewModel> ExpandAsync(MainViewModel main, TreeNodeViewModel folder)
    {
        folder.IsExpanded = true;
        await folder.ChildrenLoaded;
        await main.PendingWork;
        return folder;
    }

    private static async Task EditAsync(MainViewModel main, TreeNodeViewModel folder, string name)
    {
        await OpenPinnedAsync(main, folder, name);
        await main.ToggleEditCommand.ExecuteAsync();
        ((FakeTextBuffer)main.Tabs.ActiveTab!.Buffer!).Type("# 고침");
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
