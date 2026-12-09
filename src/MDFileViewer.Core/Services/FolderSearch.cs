using System.Runtime.CompilerServices;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 폴더 안 내용 검색 (01 F-31, 02 §17.21). 파일을 몇 개씩 함께 읽어(인코딩 판별은 문서 열기와 같다) 글자 그대로 찾고, 결과는 파일 순서대로 낸다.
/// 너무 큰 파일과 읽지 못한 파일은 건너뛰고 수만 센다 — 파일 하나 때문에 검색 전체가 멈추지 않는다.
/// </summary>
public sealed class FolderSearch : IFolderSearch
{
    private const string Ellipsis = "…";

    private readonly IMarkdownFileFinder _finder;
    private readonly ITextFileCodec _codec;
    private readonly Func<string, long> _readLength;

    /// <param name="readLength">파일 크기(바이트). 기본은 실제 파일 시스템이고, 테스트는 가짜 크기로 바꾼다.</param>
    public FolderSearch(IMarkdownFileFinder finder, ITextFileCodec codec, Func<string, long>? readLength = null)
    {
        _finder = finder;
        _codec = codec;
        _readLength = readLength ?? (path => new FileInfo(path).Length);
    }

    public async IAsyncEnumerable<FolderSearchUpdate> SearchAsync(
        FolderSearchQuery query, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrEmpty(query.Term);
        using var work = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var run = new SearchRun(this, query, work.Token);
        var isScopeTruncated = false;
        var paths = _finder.FindAsync(query.RootFolder, work.Token, () => isScopeTruncated = true).GetAsyncEnumerator(work.Token);
        Task<bool>? nextPath = paths.MoveNextAsync().AsTask();
        try
        {
            // 다음 경로를 기다리는 동안에도 앞 파일의 결과가 나오면 바로 낸다 — 폴더를 훑는 동안 찾은 것부터 보여 준다
            while (nextPath is not null || run.HasPending)
            {
                // 이미 끝난 파일의 결과가 남아 있어도 취소를 먼저 알린다
                cancellationToken.ThrowIfCancellationRequested();

                // 찾기가 실패했으면 이미 읽기 시작한 파일의 결과를 다 낸 뒤에 그 실패를 던진다 — 하나씩 읽던 때와 같은 차례다
                if (nextPath is { IsCompletedSuccessfully: true } || (nextPath is { IsCompleted: true } && !run.HasPending))
                {
                    if (!await nextPath)
                    {
                        nextPath = null;
                        continue;
                    }

                    if (run.IsBudgetSpent)
                    {
                        // 남은 파일에 더 있는지는 모른다 — 상한까지 찼으니 "일부만"이라고 알린다
                        run.MarkTruncated();
                        break;
                    }

                    if (run.TryStart(paths.Current))
                    {
                        nextPath = paths.MoveNextAsync().AsTask();
                        continue;
                    }
                }

                if (!run.HasPending)
                {
                    await nextPath!;
                    continue;
                }

                // 다음 경로가 이미 나왔는데 자리가 없으면 맨 앞 파일만 기다린다. WhenAny는 실패를 던지지 않는다 — 꺼낼 때 던진다
                await (nextPath is { IsCompleted: false } ? Task.WhenAny(run.Head, nextPath) : Task.WhenAny(run.Head));
                if (await run.TryTakeHeadAsync() is { } update)
                {
                    yield return update;
                }
            }
        }
        finally
        {
            await work.CancelAsync();
            await run.AbandonAsync(nextPath);
            await paths.DisposeAsync();
        }

        cancellationToken.ThrowIfCancellationRequested();
        yield return run.FinalUpdate(isScopeTruncated);
    }

    /// <summary>
    /// 검색 한 번의 진행 상태. 파일을 <see cref="AppConstants.SearchParallelFiles"/>개까지 함께 읽되, 결과는 파일 순서대로 꺼낸다.
    /// 전체 상한을 넘지 않게 파일마다 모을 수(limit)를 미리 떼어 둔다. 남은 몫이 파일 하나의 상한보다 적으면 앞 파일이 끝날 때까지 새 파일을
    /// 시작하지 않는다 — 그러면 파일마다 받는 상한이 하나씩 읽을 때와 같고, 상한이 찬 뒤의 파일은 읽지 않는다.
    /// </summary>
    private sealed class SearchRun(FolderSearch owner, FolderSearchQuery query, CancellationToken token)
    {
        private readonly Queue<(Task<FolderSearchFileResult?> Work, int Limit)> _pending = new();
        private int _remaining = AppConstants.SearchMaxMatches;
        private int _reserved;
        private int _skipped;
        private bool _isTruncated;

        public bool HasPending => _pending.Count > 0;

        public Task Head => _pending.Peek().Work;

        public bool IsBudgetSpent => _remaining <= 0 && _pending.Count == 0;

        public void MarkTruncated() => _isTruncated = true;

        public bool TryStart(string path)
        {
            var free = _remaining - _reserved;
            if (_pending.Count >= AppConstants.SearchParallelFiles
                || (_pending.Count > 0 && free < AppConstants.SearchMaxMatchesPerFile))
            {
                return false;
            }

            var limit = Math.Min(free, AppConstants.SearchMaxMatchesPerFile);

            // 5MB에 가까운 파일을 읽고 찾는 동안 화면이 멈추지 않게 UI 스레드 밖에서 한다
            _pending.Enqueue((Task.Run(() => owner.SearchFileAsync(path, query, limit, token), token), limit));
            _reserved += limit;
            return true;
        }

        /// <summary>맨 앞 파일이 끝났으면 꺼내 수치에 더한다. 찾은 곳이 있으면 낼 소식을, 아직 안 끝났거나 없으면 <c>null</c>.</summary>
        public async Task<FolderSearchUpdate?> TryTakeHeadAsync()
        {
            var (work, limit) = _pending.Peek();
            if (!work.IsCompleted)
            {
                return null;
            }

            _pending.Dequeue();
            _reserved -= limit;
            var result = await work;
            if (result is null)
            {
                _skipped++;
                return null;
            }

            if (result.Hits.Count == 0)
            {
                return null;
            }

            _remaining -= result.Hits.Count;
            _isTruncated |= result.IsTruncated;
            return new FolderSearchUpdate(result, _skipped, _isTruncated);
        }

        public FolderSearchUpdate FinalUpdate(bool isScopeTruncated) => new(File: null, _skipped, _isTruncated, isScopeTruncated);

        // 그만둔 검색(취소·상한·실패)의 남은 일이 끝나기를 기다린다 — 버린 작업의 예외가 관찰되지 않은 채 남지 않게, 그리고 찾기가
        // 다음 경로를 내는 중에 열거자를 닫지 않게. 결과와 실패는 이미 쓸모없으므로 버린다
        public async Task AbandonAsync(Task<bool>? nextPath)
        {
            var leftovers = _pending.Select(item => (Task)item.Work).ToList();
            if (nextPath is not null)
            {
                leftovers.Add(nextPath);
            }

            _pending.Clear();
            try
            {
                await Task.WhenAll(leftovers);
            }
            catch (Exception)
            {
                // 위 주석대로 버린다. 검색 자체의 실패는 이 finally 밖으로 이미 나가고 있다
            }
        }
    }

    private async Task<FolderSearchFileResult?> SearchFileAsync(string path, FolderSearchQuery query, int limit, CancellationToken cancellationToken)
    {
        string text;
        try
        {
            if (_readLength(path) > AppConstants.LargeFileWarningBytes)
            {
                return null;
            }

            text = (await _codec.ReadAsync(path, cancellationToken)).Text;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // 그사이 지워졌거나 다른 프로그램이 잡고 있거나 권한이 없다 — 찾을 수 없는 파일로 센다
            return null;
        }

        // 상한보다 하나 더 찾아 "더 있다"를 안다
        var matches = TextSearch.FindAll(text, query.Term, query.MatchCase, limit + 1);
        var isTruncated = matches.Count > limit;
        return new FolderSearchFileResult(path, BuildHits(text, matches.Take(limit)), CountLines(text), isTruncated);
    }

    private static List<FolderSearchHit> BuildHits(string text, IEnumerable<TextMatch> matches)
    {
        var hits = new List<FolderSearchHit>();
        var lineNumber = 1;
        var lineStart = 0;
        foreach (var match in matches)
        {
            // 찾은 곳은 앞에서부터 오므로 줄 번호를 이어서 센다(파일을 매번 처음부터 세지 않는다)
            for (var newLine = text.IndexOf('\n', lineStart); newLine >= 0 && newLine < match.Start; newLine = text.IndexOf('\n', lineStart))
            {
                lineNumber++;
                lineStart = newLine + 1;
            }

            hits.Add(new FolderSearchHit(lineNumber, BuildPreview(text, lineStart, match)));
        }

        return hits;
    }

    private static string BuildPreview(string text, int lineStart, TextMatch match)
    {
        var lineEnd = text.IndexOf('\n', match.Start);
        lineEnd = lineEnd < 0 ? text.Length : lineEnd;
        if (lineEnd > lineStart && text[lineEnd - 1] == '\r')
        {
            lineEnd--;
        }

        // 찾는 말에 줄바꿈이 들어 있지는 않다(입력란이 한 줄이다) — 그래도 범위가 줄을 넘지 않게 막는다
        var start = Math.Max(lineStart, match.Start - AppConstants.SearchPreviewLead);
        var end = Math.Min(Math.Max(lineEnd, start), start + AppConstants.SearchPreviewMaxLength);
        var body = text[start..end];
        var prefix = start > lineStart ? Ellipsis : string.Empty;
        var suffix = end < lineEnd ? Ellipsis : string.Empty;

        // 들여쓴 줄(목록·코드)은 앞의 빈칸을 떼어 좁은 패널에서 내용이 먼저 보이게 한다
        return prefix + (start == lineStart ? body.TrimStart() : body) + suffix;
    }

    private static int CountLines(string text) => text.AsSpan().Count('\n') + 1;
}
