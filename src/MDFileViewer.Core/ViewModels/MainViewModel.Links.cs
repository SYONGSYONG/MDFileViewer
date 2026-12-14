using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// 이름을 바꾸거나 옮긴 뒤 링크 고치기 (01 F-55, 02 §17.37) — 옮긴 것을 가리키던 링크와 옮긴 문서 자신의 링크가 새 경로를 가리키게 한다.
/// 검색 범위 폴더의 문서와 옮긴 문서를 확인하고, 고칠 곳이 있으면 물은 뒤에 고친다(2026-12-14 사용자 결정 "검색 범위 폴더", "묻고 고침").
/// </summary>
public sealed partial class MainViewModel
{
    private IMarkdownFileFinder _linkFinder = null!;
    private ITextFileCodec _linkCodec = null!;

    private void InitializeLinkFixes(MainServices services)
    {
        _linkFinder = services.FileFinder;
        _linkCodec = services.Codec;
    }

    /// <summary>
    /// <paramref name="oldPath"/>(파일 또는 폴더)가 <paramref name="newPath"/>로 옮겨졌다. 고칠 링크가 없거나 고치지 않기로 하면
    /// <paramref name="doneStatus"/>(옮긴 것의 알림)를 다시 보여 준다 — 확인하는 동안 상태 표시줄을 썼다.
    /// </summary>
    /// <param name="scopeBefore">옮기기 전의 찾는 범위. 옮긴 뒤 트리에서 옮긴 폴더를 고르면 범위가 그 폴더로 좁아진다 — 사용자가 고른 범위로 확인한다.</param>
    private async Task OfferLinkFixesAsync(string? scopeBefore, string oldPath, string newPath, string doneStatus)
    {
        var isFolder = _files.IsFolder(newPath);
        var scope = scopeBefore is not null && PathScope.IsInside(scopeBefore, oldPath) ? PathScope.Rebase(scopeBefore, oldPath, newPath) : scopeBefore;
        IReadOnlyList<DocumentLinkFix> found;
        IsFileOperationRunning = true;
        ShowStatus(UiText.LinkFixChecking);
        try
        {
            // 문서를 많이 읽고 해석한다 — 화면을 멈추지 않게 스레드 밖에서 한다
            found = await Task.Run(() => FindLinkFixesAsync(scope, oldPath, newPath, isFolder));
        }
        finally
        {
            IsFileOperationRunning = false;
        }

        // 편집 중인 변경을 파일 내용으로 덮거나, 파일과 편집 내용이 엇갈리게 하지 않는다 — 저장하지 않은 문서는 건너뛴다
        var fixable = found.Where(fix => Tabs.Find(fix.Path) is not { IsDirty: true }).ToList();
        if (fixable.Count == 0 || !ConfirmLinkFixes(fixable, found.Count - fixable.Count))
        {
            ShowStatus(doneStatus);
            return;
        }

        await WriteLinkFixesAsync(fixable);
    }

    private async Task<IReadOnlyList<DocumentLinkFix>> FindLinkFixesAsync(string? scope, string oldPath, string newPath, bool isFolder)
    {
        var fixes = new List<DocumentLinkFix>();
        foreach (var path in await CollectLinkDocumentsAsync(scope, newPath, isFolder))
        {
            try
            {
                var content = await _linkCodec.ReadAsync(path, CancellationToken.None);

                // 고쳐 쓰면 읽지 못한 글자가 깨진 채 굳는다. 큰 파일은 읽기만 오래 걸린다
                if (content.HasDecodingErrors || content.Text.Length > AppConstants.LargeFileWarningBytes)
                {
                    continue;
                }

                // 옮겨진 문서는 옛 자리에서 적은 링크다 — 옛 경로에서 풀고 새 경로에서 다시 적는다
                var oldDocument = PathScope.IsInside(path, newPath) ? PathScope.Rebase(path, newPath, oldPath) : path;
                var found = LinkRewriter.FindFixes(content.Text, oldDocument, path, oldPath, newPath);
                if (found.Count > 0)
                {
                    fixes.Add(new DocumentLinkFix(path, LinkRewriter.Apply(content.Text, found), content.Format, found.Count));
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.Info($"링크를 확인하려던 문서를 읽지 못했습니다. ({exception.GetType().Name})");
            }
        }

        return fixes;
    }

    // 옮긴 문서(폴더면 그 안의 문서)를 먼저, 그다음 검색 범위 폴더의 문서. 같은 문서는 한 번만, 상한까지만
    private async Task<IReadOnlyList<string>> CollectLinkDocumentsAsync(string? scope, string newPath, bool isFolder)
    {
        var paths = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!isFolder && MarkdownPath.HasMarkdownExtension(newPath) && seen.Add(newPath))
        {
            paths.Add(newPath);
        }

        foreach (var root in new[] { isFolder ? newPath : null, scope }.OfType<string>())
        {
            await foreach (var path in _linkFinder.FindAsync(root, CancellationToken.None))
            {
                if (paths.Count >= AppConstants.LinkFixMaxFiles)
                {
                    _logger.Info("링크를 확인할 문서가 많아 일부만 확인했습니다.");
                    return paths;
                }

                if (seen.Add(path))
                {
                    paths.Add(path);
                }
            }
        }

        return paths;
    }

    private bool ConfirmLinkFixes(IReadOnlyList<DocumentLinkFix> fixable, int skippedUnsaved)
    {
        var names = fixable.Take(AppConstants.LinkFixListedFiles).Select(fix => Environment.NewLine + "· " + Path.GetFileName(fix.Path));
        var details = string.Concat(names);
        if (fixable.Count > AppConstants.LinkFixListedFiles)
        {
            details += string.Format(UiText.LinkFixMoreFilesFormat, fixable.Count - AppConstants.LinkFixListedFiles);
        }

        if (skippedUnsaved > 0)
        {
            details += string.Format(UiText.LinkFixSkippedUnsavedFormat, skippedUnsaved);
        }

        var message = string.Format(UiText.LinkFixConfirmFormat, fixable.Count, fixable.Sum(fix => fix.LinkCount), details);
        return _dialogs.Confirm(UiText.LinkFixTitle, message, UiText.LinkFixButton);
    }

    // 읽을 때의 형식(인코딩·줄 끝)대로 쓴다. 한 문서를 못 써도 나머지는 고친다. 열린 탭은 고친 내용으로 맞춘다
    private async Task WriteLinkFixesAsync(IReadOnlyList<DocumentLinkFix> fixable)
    {
        var written = new List<DocumentLinkFix>();
        IsFileOperationRunning = true;
        try
        {
            foreach (var fix in fixable)
            {
                try
                {
                    await _linkCodec.WriteAsync(fix.Path, fix.Text, fix.Format, CancellationToken.None);
                    written.Add(fix);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    _logger.Warn($"링크를 고친 문서를 쓰지 못했습니다. ({exception.GetType().Name})");
                }
            }
        }
        finally
        {
            IsFileOperationRunning = false;
        }

        foreach (var tab in written.Select(fix => Tabs.Find(fix.Path)).OfType<DocumentTabViewModel>())
        {
            await Document.RefreshRewrittenTabAsync(tab);
        }

        var links = written.Sum(fix => fix.LinkCount);
        var failed = fixable.Count - written.Count;
        ShowStatus(failed == 0
            ? string.Format(UiText.LinkFixDoneFormat, written.Count, links)
            : string.Format(UiText.LinkFixPartFailedFormat, written.Count, links, failed));
    }

    // 고칠 문서 하나: 고친 글, 읽을 때의 형식, 고친 링크 수
    private sealed record DocumentLinkFix(string Path, string Text, TextFileFormat Format, int LinkCount);
}
