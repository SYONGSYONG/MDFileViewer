using MDFileViewer.Core.Models;
using MDFileViewer.Core.Mvvm;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// 트리에서 하는 폴더 관리 — 새 폴더, 폴더 이름 바꾸기·삭제 (01 F-43, 02 §17.33). 폴더 안의 문서 탭과 즐겨찾기가 바뀐 경로를 따라가게 한다.
/// md 파일 쪽(F-27)은 MainViewModel.Files.cs, 옮기기·복사(F-44)는 MainViewModel.Transfer.cs에 있다.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>폴더 "새 폴더…" — 그 폴더 아래에 빈 폴더를 만들어 고른다.</summary>
    public RelayCommand<TreeNodeViewModel> NewFolderCommand { get; private set; } = null!;

    /// <summary>보통 폴더 "이름 바꾸기…" (`F2`).</summary>
    public RelayCommand<TreeNodeViewModel> RenameFolderCommand { get; private set; } = null!;

    /// <summary>보통 폴더 "삭제" (`Delete`) — 확인을 받은 뒤 안의 것까지 휴지통으로 보낸다.</summary>
    public RelayCommand<TreeNodeViewModel> DeleteFolderCommand { get; private set; } = null!;

    private void InitializeFolderCommands()
    {
        NewFolderCommand = new RelayCommand<TreeNodeViewModel>(node => Track(NewFolderAsync(node)), node => node.IsFolderLike);
        RenameFolderCommand = new RelayCommand<TreeNodeViewModel>(node => Track(RenameFolderAsync(node)), node => node.IsPlainFolder);
        DeleteFolderCommand = new RelayCommand<TreeNodeViewModel>(node => Track(DeleteFolderAsync(node)), node => node.IsPlainFolder);
    }

    private async Task NewFolderAsync(TreeNodeViewModel parent)
    {
        if (IsRefusedWhileFileWork())
        {
            return;
        }

        var parentPath = parent.FullPath;
        var suggested = SuggestName(parentPath, UiText.NewFolderDefaultName, string.Empty);
        var request = new TextPromptRequest(
            UiText.NewFolderTitle,
            UiText.FolderNameLabel,
            suggested,
            suggested.Length,
            UiText.CreateButton,
            DescribeFolderNameProblem,
            input => DescribeFolderTargetProblem(parentPath, input, currentPath: null));
        if (_dialogs.PromptText(request) is not { } answer)
        {
            return;
        }

        // 대화상자가 검사했지만 그것만 믿지 않는다 — 여기가 폴더를 만드는 경계다
        if (ResolveFolderPath(parentPath, answer, currentPath: null, out var problem) is not { } path)
        {
            _dialogs.ShowError(UiText.FileOperationFailedTitle, problem ?? UiText.CreateFolderFailedMessage);
            return;
        }

        if (!TryFileOperation(() => _files.CreateFolder(path), "새 폴더를 만들지 못했습니다.", UiText.CreateFolderFailedMessage))
        {
            return;
        }

        await ReloadFolderAsync(parentPath);
        await Tree.RevealAsync(path, CancellationToken.None);
        ShowStatus(string.Format(UiText.FolderCreatedFormat, Path.GetFileName(path)));
    }

    private async Task RenameFolderAsync(TreeNodeViewModel node)
    {
        if (IsRefusedWhileFileWork())
        {
            return;
        }

        var oldPath = node.FullPath;
        if (HasUnsavedTabUnder(oldPath))
        {
            // 편집 중인 내용이 어느 파일의 것인지 흐려지지 않게, 저장한 뒤에 바꾸게 한다
            _dialogs.ShowInfo(UiText.RenameTitle, UiText.FolderUnsavedMessage);
            return;
        }

        if (Path.GetDirectoryName(oldPath) is not { } parentPath)
        {
            return;
        }

        var oldName = Path.GetFileName(oldPath);
        var request = new TextPromptRequest(
            UiText.RenameTitle,
            UiText.FolderNameLabel,
            oldName,
            oldName.Length,
            UiText.RenameButton,
            DescribeFolderNameProblem,
            input => DescribeFolderTargetProblem(parentPath, input, oldPath));
        if (_dialogs.PromptText(request) is not { } answer)
        {
            return;
        }

        if (ResolveFolderPath(parentPath, answer, oldPath, out var problem) is not { } newPath)
        {
            _dialogs.ShowError(UiText.FileOperationFailedTitle, problem ?? UiText.RenameFailedMessage);
            return;
        }

        // 글자 하나 다르지 않으면 할 일이 없다(대소문자만 바꾼 것은 바꾼다)
        var expanded = Tree.ExpandedFoldersInside(oldPath);
        var scope = SearchScopeFolder;
        if (string.Equals(newPath, oldPath, StringComparison.Ordinal)
            || !await RunUnwatchedAsync(oldPath, () => Task.FromResult(
                TryFileOperation(() => _files.Rename(oldPath, newPath), "폴더 이름을 바꾸지 못했습니다.", UiText.RenameFailedMessage))))
        {
            return;
        }

        await FollowMovedPathAsync(oldPath, newPath);
        await ReloadFolderAsync(parentPath);
        await RestoreExpandedAsync(expanded, oldPath, newPath);
        await SelectMovedFolderAsync(newPath);
        await OfferLinkFixesAsync(scope, oldPath, newPath, string.Format(UiText.DocumentRenamedFormat, Path.GetFileName(newPath)));
    }

    private async Task DeleteFolderAsync(TreeNodeViewModel node)
    {
        if (IsRefusedWhileFileWork())
        {
            return;
        }

        var path = node.FullPath;
        var name = Path.GetFileName(path);
        var toRecycleBin = _files.UsesRecycleBin(path);
        var message = string.Format(toRecycleBin ? UiText.RecycleFolderConfirmFormat : UiText.DeleteFolderPermanentlyConfirmFormat, name);
        if (HasUnsavedTabUnder(path))
        {
            message += Environment.NewLine + UiText.DeleteUnsavedWarning;
        }

        if (!_dialogs.Confirm(UiText.DeleteFolderTitle, message, toRecycleBin ? UiText.RecycleButton : UiText.DeleteButton))
        {
            return;
        }

        var parentPath = Path.GetDirectoryName(path);
        if (!await RunUnwatchedAsync(path, () => TryFileOperationAsync(() => DeleteUnlessGone(path, toRecycleBin), "폴더를 지우지 못했습니다.", UiText.DeleteFailedMessage)))
        {
            // 안의 것을 지우다 실패하면 일부만 지워진 채 남는다 — 탭은 두고(F-17: 사라진 파일의 탭은 남긴다) 트리만 지금 모습으로 맞춘다
            await ReloadFolderAsync(parentPath);
            await ReloadFolderAsync(path);
            return;
        }

        var wasSelectionInside = Tree.SelectedNode is { IsPlaceholder: false, FullPath.Length: > 0 } selected
            && PathScope.IsInside(selected.FullPath, path);
        await RemoveTabsUnderAsync(path);
        Tree.FavoriteFolders.RemoveUnder(path);
        if (_transferPath is { } held && PathScope.IsInside(held, path))
        {
            ForgetTransfer();
        }

        await ReloadFolderAsync(parentPath);
        if (wasSelectionInside && node.Parent is { } parent)
        {
            await SelectAfterRemovalAsync(parent);
        }

        ShowStatus(string.Format(toRecycleBin ? UiText.DocumentRecycledFormat : UiText.DocumentDeletedFormat, name));
    }

    // 고른 것이 사라졌다 — 보이는 문서가 있으면 그 문서를, 없으면 부모 폴더를 고른다
    private async Task SelectAfterRemovalAsync(TreeNodeViewModel parent)
    {
        if (Tabs.ActiveTab is { } active)
        {
            await SelectFileInTreeAsync(active.FilePath);
        }
        else
        {
            SelectWithoutOpening(parent);
        }
    }

    // 지운 뒤에 탭을 닫는다(F-27과 같다). 보이는 탭은 마지막에 닫는다 — 먼저 닫으면 곧 닫을 옆 탭을 읽게 된다
    private async Task RemoveTabsUnderAsync(string folderPath)
    {
        var inside = Tabs.Tabs.Where(tab => PathScope.IsInside(tab.FilePath, folderPath)).ToList();
        foreach (var tab in inside.OrderBy(tab => ReferenceEquals(tab, Tabs.ActiveTab)))
        {
            await RemoveTabAsync(tab);
        }
    }

    /// <summary>
    /// 파일이나 폴더가 <paramref name="oldPath"/>에서 <paramref name="newPath"/>로 바뀌었다(이름 바꾸기·옮기기) — 그 문서(폴더면 그 안의 문서)의
    /// 탭과 즐겨찾기가 새 경로를 따라가게 한다. 탭은 닫지 않고, 읽을 때 안 것(인코딩, 바깥 변경 확인의 기준)도 둔다 — 같은 파일이다(F-27).
    /// </summary>
    private async Task FollowMovedPathAsync(string oldPath, string newPath)
    {
        var active = Tabs.ActiveTab;
        var isActiveMoved = false;
        foreach (var tab in Tabs.Tabs.Where(tab => PathScope.IsInside(tab.FilePath, oldPath)).ToList())
        {
            tab.Rename(PathScope.Rebase(tab.FilePath, oldPath, newPath));
            isActiveMoved |= ReferenceEquals(tab, active);
        }

        // 보이는 문서였으면 트리보다 먼저 새 경로로 다시 보여 준다 — 바깥 변경 감시가 옛 경로를 보고 있는 시간을 줄인다
        if (isActiveMoved && active is not null)
        {
            await Document.ShowTabAsync(active, anchorId: null);
        }

        Tree.FavoriteFolders.Rebase(oldPath, newPath);
        FollowHeldTransfer(oldPath, newPath);
        FollowPathInLists(oldPath, newPath);
    }

    // 옮기기 전에 펼쳐 둔 폴더들을 새 자리에서 다시 펼친다(01 F-43 보완, 2026-12-14 — 전에는 접힌 채로 다시 나타났다)
    private async Task RestoreExpandedAsync(IReadOnlyList<string> expanded, string oldPath, string newPath)
    {
        if (expanded.Count > 0)
        {
            await Tree.ExpandFoldersAsync(expanded.Select(path => PathScope.Rebase(path, oldPath, newPath)), CancellationToken.None);
        }
    }

    // 바뀐 폴더 안에 보이는 문서가 있으면 그 문서를, 없으면 그 폴더를 고른다
    private async Task SelectMovedFolderAsync(string folderPath)
    {
        if (Tabs.ActiveTab is { } active && PathScope.IsInside(active.FilePath, folderPath))
        {
            await SelectFileInTreeAsync(active.FilePath);
        }
        else
        {
            await Tree.RevealAsync(folderPath, CancellationToken.None);
        }
    }

    /// <summary>
    /// 그 경로 안의 감시(펼친 폴더, 보이는 문서의 폴더)를 멈춘 채 파일 작업을 한다. Windows는 하위 폴더에 감시 핸들이 열려 있으면
    /// 위 폴더의 이름 바꾸기·옮기기를 "접근 거부"로 막는다(2026-12-05 실제 디스크에서 재현). 지우기는 막히지 않았지만, 다 지울 때까지
    /// 옛 폴더의 감시가 알림을 내지 않게 함께 멈춘다. 실패하면 감시를 되살린다 — 성공하면 다시 읽은 트리와 새 경로로 보여 준 문서가 감시를 새로 건다.
    /// </summary>
    /// <param name="operation">작업을 하고 성공했는지 돌려준다(실패는 스스로 알린다).</param>
    private async Task<bool> RunUnwatchedAsync(string path, Func<Task<bool>> operation)
    {
        var suspended = Tree.SuspendWatchingInside(path);
        var isActiveFileInside = Document.FilePath is { } open && PathScope.IsInside(open, path);
        if (isActiveFileInside)
        {
            _activeFileWatch?.Dispose();
            _activeFileWatch = null;
        }

        if (await operation())
        {
            return true;
        }

        Tree.ResumeWatching(suspended);
        if (isActiveFileInside)
        {
            WatchActiveFile();
        }

        return false;
    }

    private bool HasUnsavedTabUnder(string path) => Tabs.Tabs.Any(tab => tab.IsDirty && PathScope.IsInside(tab.FilePath, path));

    private static string? DescribeFolderNameProblem(string input)
    {
        FileNameRules.TryNormalizeFolder(input, out var error);
        return error;
    }

    private string? DescribeFolderTargetProblem(string parentPath, string input, string? currentPath) =>
        ResolveFolderPath(parentPath, input, currentPath, out var error) is null ? error : null;

    private string? ResolveFolderPath(string parentPath, string input, string? currentPath, out string? error) =>
        FileNameRules.TryNormalizeFolder(input, out error) is { } name
            ? UnlessTaken(Path.Combine(parentPath, name), currentPath, out error)
            : null;
}
