using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.ViewModels;

/// <summary>편집 내용 자동 백업과 되살리기 (01 F-50, 02 §17.34).</summary>
public sealed class MainViewModelRecoveryTests
{
    private const string Docs = @"C:\Docs";
    private const string Guide = @"C:\Docs\guide.md";
    private const string Readme = @"C:\Docs\readme.md";
    private const string Gone = @"C:\Docs\gone.md";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    private readonly FakeFolderTreeService _treeService = new();
    private readonly FakeTextFileCodec _codec = new();
    private readonly FakeViewerHost _viewer = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly FakeShellLauncher _shell = new();
    private readonly FakeAppLogger _logger = new();
    private readonly FakeTextBufferFactory _buffers = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly FakeRecoveryStore _recovery = new();

    public MainViewModelRecoveryTests()
    {
        _treeService.Drives.Add(new TreeEntry(@"C:\", "로컬 디스크 (C:)", TreeNodeKind.LocalDrive));
        _treeService.AddFolder(@"C:\", "Docs");
        _treeService.SetFiles(Docs, "guide.md", "readme.md");
        _codec.SetFile(Guide, "# 안내");
        _codec.SetFile(Readme, "# 읽어 보기");
    }

    [Fact]
    public async Task Typing_BacksUpAfterDelay()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();

        // Act — 대기 시간 전에는 쓰지 않는다
        Type(main, "# 안내 고침");
        _time.Advance(AppConstants.RecoveryBackupDelay - TimeSpan.FromMilliseconds(1));
        await main.PendingRecovery;
        Assert.Empty(_recovery.Saved);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        await main.PendingRecovery;

        // Assert
        var (path, text, known) = Assert.Single(_recovery.Saved.Values);
        Assert.Equal(Guide, path);
        Assert.Equal("# 안내 고침", text);
        Assert.NotNull(known);
    }

    [Fact]
    public async Task Typing_KeepsWaitingWhileInputContinues()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();

        // Act
        Type(main, "# 안내 1");
        _time.Advance(TimeSpan.FromSeconds(1));
        Type(main, "# 안내 12");
        _time.Advance(AppConstants.RecoveryBackupDelay);
        await main.PendingRecovery;

        // Assert — 한 번만, 마지막 글로
        Assert.Equal(1, _recovery.SaveCalls);
        Assert.Equal("# 안내 12", Assert.Single(_recovery.Saved.Values).Text);
    }

    [Fact]
    public async Task Save_DeletesBackup()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();
        await TypeAndBackUpAsync(main, "# 안내 고침");

        // Act
        await main.SaveCommand.ExecuteAsync();
        await main.PendingRecovery;

        // Assert
        Assert.Empty(_recovery.Saved);
    }

    [Fact]
    public async Task UndoToOriginal_DeletesBackup()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();
        await TypeAndBackUpAsync(main, "# 안내 고침");

        // Act — 원래 글로 돌아가면 변경 없음이다
        Type(main, "# 안내");
        await main.PendingRecovery;

        // Assert
        Assert.Empty(_recovery.Saved);
    }

    [Fact]
    public async Task CloseTabWithoutSaving_DeletesBackup()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();
        await TypeAndBackUpAsync(main, "# 안내 고침");
        _dialogs.SaveChoice = UnsavedChangesChoice.Discard;

        // Act
        await main.CloseActiveTabCommand.ExecuteAsync();
        await main.PendingRecovery;

        // Assert
        Assert.Empty(main.Tabs.Tabs);
        Assert.Empty(_recovery.Saved);
    }

    [Fact]
    public async Task CloseTab_BeforeDelay_NeverBacksUp()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();
        Type(main, "# 안내 고침");
        _dialogs.SaveChoice = UnsavedChangesChoice.Discard;

        // Act
        await main.CloseActiveTabCommand.ExecuteAsync();
        _time.Advance(AppConstants.RecoveryBackupDelay);
        await main.PendingRecovery;

        // Assert
        Assert.Equal(0, _recovery.SaveCalls);
    }

    [Fact]
    public async Task EndRecoverySession_DeletesSessionAndStopsBackups()
    {
        // Arrange
        var main = await CreateMainEditingGuideAsync();
        Type(main, "# 안내 고침");

        // Act
        main.EndRecoverySession();
        _time.Advance(AppConstants.RecoveryBackupDelay);
        await main.PendingRecovery;

        // Assert
        Assert.True(_recovery.IsSessionDeleted);
        Assert.Equal(0, _recovery.SaveCalls);
    }

    [Fact]
    public async Task OfferRecovery_NoLeftovers_DoesNotAsk()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Empty(_dialogs.RecoveryQuestions);
    }

    [Fact]
    public async Task OfferRecovery_SameAsFile_DiscardsWithoutAsking()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var entry = FakeRecoveryStore.Entry(Guide, "# 안내");
        _recovery.Leftovers.Add(entry);

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Empty(_dialogs.RecoveryQuestions);
        Assert.Equal([entry], _recovery.Discarded);
    }

    [Fact]
    public async Task OfferRecovery_Restore_OpensEditingTabWithBackupText()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var known = new FileMetadata(3, Now.AddDays(-1));
        var entry = FakeRecoveryStore.Entry(Guide, "# 안내 되살림", known);
        _recovery.Leftovers.Add(entry);
        _dialogs.RecoveryChoice = RecoveryChoice.Restore;

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Equal(["guide.md"], Assert.Single(_dialogs.RecoveryQuestions));
        var tab = Assert.Single(main.Tabs.Tabs);
        Assert.Equal(Guide, tab.FilePath);
        Assert.False(tab.IsPreview);
        Assert.True(tab.IsEditing);
        Assert.True(tab.IsDirty);
        Assert.Equal("# 안내 되살림", tab.Buffer!.GetText());
        Assert.Equal(known, tab.KnownMetadata);
        Assert.Equal([entry], _recovery.Discarded);
        Assert.Equal("편집 내용 1개를 되살렸습니다 — 확인한 뒤 저장하세요", main.StatusMessage);
    }

    [Fact]
    public async Task OfferRecovery_RestoredTab_IsBackedUpAgainInThisSession()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        _recovery.Leftovers.Add(FakeRecoveryStore.Entry(Guide, "# 안내 되살림"));
        _dialogs.RecoveryChoice = RecoveryChoice.Restore;

        // Act
        await main.OfferRecoveryAsync();
        _time.Advance(AppConstants.RecoveryBackupDelay);
        await main.PendingRecovery;

        // Assert — 되살린 직후 다시 끝나도 잃지 않는다
        Assert.Equal("# 안내 되살림", Assert.Single(_recovery.Saved.Values).Text);
    }

    [Fact]
    public async Task OfferRecovery_Discard_RemovesLeftoversAndOpensNothing()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var entry = FakeRecoveryStore.Entry(Guide, "# 안내 되살림");
        _recovery.Leftovers.Add(entry);
        _dialogs.RecoveryChoice = RecoveryChoice.Discard;

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Empty(main.Tabs.Tabs);
        Assert.Equal([entry], _recovery.Discarded);
    }

    [Fact]
    public async Task OfferRecovery_Later_KeepsChangedLeftovers()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var changed = FakeRecoveryStore.Entry(Guide, "# 안내 되살림");
        var same = FakeRecoveryStore.Entry(Readme, "# 읽어 보기");
        _recovery.Leftovers.AddRange([changed, same]);
        _dialogs.RecoveryChoice = RecoveryChoice.Later;

        // Act
        await main.OfferRecoveryAsync();

        // Assert — 같은 내용만 지우고 나머지는 다음 실행 때 다시 묻는다
        Assert.Equal(["guide.md"], Assert.Single(_dialogs.RecoveryQuestions));
        Assert.Empty(main.Tabs.Tabs);
        Assert.Equal([same], _recovery.Discarded);
        Assert.Equal([changed], _recovery.Leftovers);
    }

    [Fact]
    public async Task OfferRecovery_FileGone_KeepsTextAndTellsWhere()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var gone = FakeRecoveryStore.Entry(Gone, "# 사라진 문서의 편집");
        _recovery.Leftovers.Add(gone);
        _dialogs.RecoveryChoice = RecoveryChoice.Restore;

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Equal(["gone.md"], Assert.Single(_dialogs.RecoveryQuestions));
        Assert.Empty(main.Tabs.Tabs);
        Assert.Equal([gone], _recovery.Kept);
        Assert.Equal([gone], _recovery.Discarded);
        var (title, message) = Assert.Single(_dialogs.Infos);
        Assert.Equal(UiText.RecoveryTitle, title);
        Assert.Contains(_recovery.KeptFolder, message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OfferRecovery_Restore_BacksUpRestoredTextBeforeDiscardingOld()
    {
        // Arrange — 되살린 직후(대기 시간 전) 또 끝나도 잃지 않아야 한다
        var main = await CreateMainAtDocsAsync();
        _recovery.Leftovers.Add(FakeRecoveryStore.Entry(Guide, "# 안내 되살림"));
        _dialogs.RecoveryChoice = RecoveryChoice.Restore;

        // Act
        await main.OfferRecoveryAsync();

        // Assert — 시간을 흘려보내지 않아도 이 실행의 백업에 이미 있다
        Assert.Equal("# 안내 되살림", Assert.Single(_recovery.Saved.Values).Text);
        Assert.Single(_recovery.Discarded);
    }

    [Fact]
    public async Task OfferRecovery_KeepFails_LeavesThatEntryForNextTime()
    {
        // Arrange
        var main = await CreateMainAtDocsAsync();
        var gone = FakeRecoveryStore.Entry(Gone, "# 사라진 문서의 편집");
        var guide = FakeRecoveryStore.Entry(Guide, "# 안내 되살림");
        _recovery.Leftovers.AddRange([gone, guide]);
        _recovery.FailKeep = true;
        _dialogs.RecoveryChoice = RecoveryChoice.Restore;

        // Act
        await main.OfferRecoveryAsync();

        // Assert — 되살린 것은 지우고, 옮겨 두지 못한 것은 남긴다
        Assert.Equal([guide], _recovery.Discarded);
        Assert.Equal([gone], _recovery.Leftovers);
        Assert.Empty(_dialogs.Infos);
        Assert.Single(main.Tabs.Tabs);
    }

    [Fact]
    public async Task OfferRecovery_FileUnreadable_StillAsksAboutOthers()
    {
        // Arrange — 읽기 실패가 어떤 예외든 나머지 항목을 막지 않는다
        var main = await CreateMainAtDocsAsync();
        _codec.SetFailure(Readme, new InvalidDataException("깨진 파일"));
        _recovery.Leftovers.AddRange([FakeRecoveryStore.Entry(Readme, "# 읽어 보기 고침"), FakeRecoveryStore.Entry(Guide, "# 안내 되살림")]);

        // Act
        await main.OfferRecoveryAsync();

        // Assert
        Assert.Equal(["readme.md", "guide.md"], Assert.Single(_dialogs.RecoveryQuestions));
    }

    private static void Type(MainViewModel main, string text) => ((FakeTextBuffer)main.Tabs.ActiveTab!.Buffer!).Type(text);

    private async Task TypeAndBackUpAsync(MainViewModel main, string text)
    {
        Type(main, text);
        _time.Advance(AppConstants.RecoveryBackupDelay);
        await main.PendingRecovery;
        Assert.Single(_recovery.Saved);
    }

    private MainViewModel CreateMain() => NoSyncContext.Create(() =>
    {
        var tree = new FolderTreeViewModel(_treeService, _logger, new FavoritesList([]), NullFolderWatcher.Instance, _time);
        var document = new DocumentViewModel(_codec, _viewer, _dialogs, _logger, _time, _ => new FileMetadata(1, Now), _buffers);
        var services = new MainServices(_dialogs, _shell, _logger, _time)
        {
            FileExists = _codec.Exists,
            DirectoryExists = _treeService.FolderExists,
            Recovery = _recovery,
            Codec = _codec,
        };
        return new MainViewModel(tree, document, _viewer, services);
    });

    private async Task<MainViewModel> CreateMainAtDocsAsync()
    {
        var main = CreateMain();
        await main.InitializeAsync(new StartupRequest.OpenFolder(Docs), CancellationToken.None);
        return main;
    }

    private async Task<MainViewModel> CreateMainEditingGuideAsync()
    {
        var main = await CreateMainAtDocsAsync();
        var docs = main.Tree.SelectedNode!;
        main.OpenInNewTabCommand.Execute(docs.Children.Single(child => child.DisplayName == "guide.md"));
        await main.PendingWork;
        await main.ToggleEditCommand.ExecuteAsync();
        return main;
    }
}
