using MDFileViewer.Core.Mvvm;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// 트리에서 하는 옮기기·복사 — 잘라내기·복사·붙여넣기 (01 F-44, 02 §17.33). 잘라내거나 복사해 둔 것은 앱 안에만 기억한다(Windows 클립보드를 쓰지 않는다).
/// 덮어쓰지 않는다 — 옮길 자리에 같은 이름이 있으면 그만두고, 복사는 "- 복사본" 이름을 붙인다.
/// </summary>
public sealed partial class MainViewModel
{
    // "이름 - 복사본", "이름 - 복사본 2"… 이만큼 찾아도 빈 이름이 없으면 그만둔다
    private const int MaxCopyNameNumber = 99;

    // 노드가 아니라 경로를 기억한다 — 트리를 다시 읽으면 같은 경로의 노드가 새 인스턴스로 바뀔 수 있다(리뷰 2026-11-26)
    private string? _transferPath;
    private bool _isTransferCut;

    /// <summary>md 파일·보통 폴더 "잘라내기" (`Ctrl+X`).</summary>
    public RelayCommand<TreeNodeViewModel> CutCommand { get; private set; } = null!;

    /// <summary>md 파일·보통 폴더 "복사" (`Ctrl+C`).</summary>
    public RelayCommand<TreeNodeViewModel> CopyCommand { get; private set; } = null!;

    /// <summary>폴더(그 안으로)·md 파일(그 파일이 있는 폴더로) "붙여넣기" (`Ctrl+V`). 잘라내거나 복사해 둔 것이 있어야 한다.</summary>
    public RelayCommand<TreeNodeViewModel> PasteCommand { get; private set; } = null!;

    private void InitializeTransferCommands()
    {
        CutCommand = new RelayCommand<TreeNodeViewModel>(node => HoldForTransfer(node, isCut: true), CanTransfer);
        CopyCommand = new RelayCommand<TreeNodeViewModel>(node => HoldForTransfer(node, isCut: false), CanTransfer);
        PasteCommand = new RelayCommand<TreeNodeViewModel>(
            node => Track(PasteAsync(node)),
            node => _transferPath is not null && (node.IsFolderLike || node.IsMarkdownFile));
    }

    private static bool CanTransfer(TreeNodeViewModel node) => node.IsMarkdownFile || node.IsPlainFolder;

    private void HoldForTransfer(TreeNodeViewModel node, bool isCut)
    {
        _transferPath = node.FullPath;
        _isTransferCut = isCut;
        Tree.SetCutPath(isCut ? node.FullPath : null);
        ShowStatus(string.Format(isCut ? UiText.ClipboardCutFormat : UiText.ClipboardCopiedFormat, node.DisplayName));
    }

    /// <summary>
    /// 잘라내거나 복사해 둔 것(또는 그것이 든 폴더)의 이름이 바뀌거나 옮겨졌다 — 잡아 둔 경로와 잘라낸 표시가 새 경로를 따라가게 한다.
    /// 옛 경로에 두면 붙여 넣을 때 "없음"이 나오거나, 그 이름으로 새로 생긴 다른 것을 옮기게 된다(리뷰 2026-12-05).
    /// </summary>
    private void FollowHeldTransfer(string oldPath, string newPath)
    {
        if (_transferPath is not { } held || !PathScope.IsInside(held, oldPath))
        {
            return;
        }

        _transferPath = PathScope.Rebase(held, oldPath, newPath);
        Tree.SetCutPath(_isTransferCut ? _transferPath : null);
    }

    private void ForgetTransfer()
    {
        _transferPath = null;
        Tree.SetCutPath(null);
    }

    private async Task PasteAsync(TreeNodeViewModel target)
    {
        if (IsRefusedWhileFileWork())
        {
            return;
        }

        // 기다리는 사이 사용자가 다른 것을 잘라내거나 복사할 수 있다 — 시작할 때의 것으로 끝까지 간다
        var isCut = _isTransferCut;
        var targetFolder = target.IsMarkdownFile ? Path.GetDirectoryName(target.FullPath) : target.FullPath;
        if (_transferPath is not { } sourcePath || string.IsNullOrEmpty(targetFolder))
        {
            return;
        }

        if (!_files.Exists(sourcePath))
        {
            ForgetTransfer();
            _dialogs.ShowError(UiText.FileOperationFailedTitle, UiText.PasteSourceGone);
            return;
        }

        // 폴더를 자기 안에 넣으면 끝없이 이어지는 폴더가 된다
        var isFolder = _files.IsFolder(sourcePath);
        if (isFolder && PathScope.IsInside(targetFolder, sourcePath))
        {
            _dialogs.ShowInfo(UiText.PasteTitle, UiText.PasteIntoItself);
            return;
        }

        var (expanded, scope) = (isCut && isFolder ? Tree.ExpandedFoldersInside(sourcePath) : [], SearchScopeFolder);
        var pastedPath = isCut ? await MoveAsync(sourcePath, targetFolder) : await CopyAsync(sourcePath, targetFolder, isFolder);
        if (pastedPath is null)
        {
            return;
        }

        await ReloadFolderAsync(targetFolder);
        await RestoreExpandedAsync(expanded, sourcePath, pastedPath);
        await SelectPastedAsync(pastedPath, isFolder);
        ShowStatus(string.Format(isCut ? UiText.MovedFormat : UiText.CopiedFormat, Path.GetFileName(pastedPath)));

        // 복사해 둔 것은 남겨 여러 번 붙일 수 있게 한다
        if (isCut)
        {
            ForgetMovedTransfer(sourcePath, pastedPath);
            await OfferLinkFixesAsync(scope, sourcePath, pastedPath, string.Format(UiText.MovedFormat, Path.GetFileName(pastedPath)));
        }
    }

    // 옮긴 것은 그 자리에 더 없다. 그사이 다른 것을 잡았으면 그것은 둔다. 옮기면서 잡아 둔 경로도 새 경로를 따라갔다(FollowHeldTransfer)
    private void ForgetMovedTransfer(string sourcePath, string pastedPath)
    {
        if (string.Equals(_transferPath, sourcePath, StringComparison.Ordinal) || string.Equals(_transferPath, pastedPath, StringComparison.Ordinal))
        {
            ForgetTransfer();
        }
    }

    /// <returns>옮긴 뒤의 경로. 옮기지 않았으면 <c>null</c>.</returns>
    private async Task<string?> MoveAsync(string sourcePath, string targetFolder)
    {
        var sourceFolder = Path.GetDirectoryName(sourcePath);
        var targetPath = Path.Combine(targetFolder, Path.GetFileName(sourcePath));
        if (sourceFolder is not null && PathEquals(sourceFolder, targetFolder))
        {
            ShowStatus(UiText.PasteSameFolder);
            return null;
        }

        if (_files.Exists(targetPath))
        {
            _dialogs.ShowInfo(UiText.PasteTitle, UiText.FileNameExists);
            return null;
        }

        if (HasUnsavedTabUnder(sourcePath))
        {
            _dialogs.ShowInfo(UiText.PasteTitle, UiText.MoveUnsavedMessage);
            return null;
        }

        // 다른 드라이브로 옮기면 복사한 뒤 지우므로 오래 걸릴 수 있다 — 화면 스레드 밖에서 한다
        var moved = await RunUnwatchedAsync(
            sourcePath, () => TryFileOperationAsync(() => _files.Rename(sourcePath, targetPath), "옮기지 못했습니다.", UiText.MoveFailedMessage));
        if (moved)
        {
            await FollowMovedPathAsync(sourcePath, targetPath);
        }

        // 실패해도 다시 읽는다 — 다른 드라이브로 옮기다 실패하면 일부만 옮겨진 채일 수 있다(리뷰 2026-11-26)
        await ReloadFolderAsync(sourceFolder);
        if (!moved)
        {
            await ReloadFolderAsync(targetFolder);
        }

        return moved ? targetPath : null;
    }

    /// <returns>복사본의 경로. 복사하지 못했으면 <c>null</c>.</returns>
    private async Task<string?> CopyAsync(string sourcePath, string targetFolder, bool isFolder)
    {
        if (FindFreeCopyPath(sourcePath, targetFolder, isFolder) is not { } targetPath)
        {
            _dialogs.ShowError(UiText.FileOperationFailedTitle, UiText.CopyFailedMessage);
            return null;
        }

        Action copy = isFolder ? () => _files.CopyFolder(sourcePath, targetPath) : () => _files.CopyFile(sourcePath, targetPath);
        if (await TryFileOperationAsync(copy, "복사하지 못했습니다.", UiText.CopyFailedMessage))
        {
            return targetPath;
        }

        // 폴더를 복사하다 실패하면 일부만 든 복사본이 남을 수 있다 — 트리에 보이게 한다
        await ReloadFolderAsync(targetFolder);
        return null;
    }

    // 같은 이름이 있으면 덮지 않고 "이름 - 복사본", "이름 - 복사본 2"…로 붙인다(파일은 확장자 앞에)
    private string? FindFreeCopyPath(string sourcePath, string targetFolder, bool isFolder)
    {
        var name = Path.GetFileName(sourcePath);
        var extension = isFolder ? string.Empty : Path.GetExtension(name);
        var baseName = name[..(name.Length - extension.Length)];
        var candidates = Enumerable.Range(1, MaxCopyNameNumber)
            .Select(number => number == 1 ? $"{baseName}{UiText.CopyNameSuffix}{extension}" : $"{baseName}{UiText.CopyNameSuffix} {number}{extension}")
            .Prepend(name);
        return candidates.Select(candidate => Path.Combine(targetFolder, candidate)).FirstOrDefault(path => !_files.Exists(path));
    }

    // 붙인 것을 고른다 — 문서를 열지는 않는다
    private async Task SelectPastedAsync(string path, bool isFolder)
    {
        if (isFolder)
        {
            await SelectMovedFolderAsync(path);
        }
        else
        {
            await SelectFileInTreeAsync(path);
        }
    }

    /// <summary>
    /// 그 폴더를 보여 주는 트리의 노드를 모두 다시 읽는다 — 같은 폴더가 내 PC 아래와 즐겨찾기 아래에 함께 보일 수 있다.
    /// 감시(F-18)를 기다리지 않는 까닭은 F-27과 같다: 바뀐 것을 곧바로 골라야 하고, 감시가 안 되는 위치도 있다.
    /// </summary>
    private async Task ReloadFolderAsync(string? folderPath)
    {
        if (string.IsNullOrEmpty(folderPath))
        {
            return;
        }

        foreach (var node in Tree.FindLoadedNodes(folderPath))
        {
            await node.ReloadChildrenAsync();
        }
    }

    // 드라이브 루트(`C:\`)와 보통 폴더의 끝 구분자 차이를 없애고 견준다
    private static bool PathEquals(string first, string second) =>
        string.Equals(Path.TrimEndingDirectorySeparator(first), Path.TrimEndingDirectorySeparator(second), StringComparison.OrdinalIgnoreCase);
}
