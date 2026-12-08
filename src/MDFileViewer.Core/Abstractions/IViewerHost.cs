using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Abstractions;

/// <summary>문서 표시 영역(WebView2). App의 WebViewHost가 구현한다 (02 §4.1, §6.2).</summary>
public interface IViewerHost
{
    /// <summary>사용자가 문서 안 링크를 눌렀다. 문서가 스스로 일으킨 이동은 알리지 않는다 (02 §6.4).</summary>
    event EventHandler<LinkActivatedEventArgs>? LinkActivated;

    /// <summary>새 문서를 보여 주고 맨 위로 스크롤한다. 상대 경로는 <paramref name="documentPath"/> 기준으로 푼다.</summary>
    Task ShowDocumentAsync(string bodyHtml, string documentPath, CancellationToken cancellationToken);

    /// <summary>같은 문서의 본문만 바꾼다. 스크롤 위치를 유지한다(새로고침, 편집 미리보기).</summary>
    Task UpdateBodyAsync(string bodyHtml, CancellationToken cancellationToken);

    Task ScrollToAnchorAsync(string anchorId, CancellationToken cancellationToken);

    /// <summary>
    /// 편집기의 맨 위 줄이 미리보기의 맨 위에 오게 맞춘다 — 편집기와 미리보기 스크롤 동기화 (01 F-09·F-36, 02 §17.26).
    /// <paramref name="line"/>은 원본 줄(1부터, 소수는 줄 안의 위치), <paramref name="ratio"/>는 편집기의 세로 위치 비율(0~1)이다.
    /// </summary>
    Task SyncScrollAsync(double line, int totalLines, double ratio, CancellationToken cancellationToken);

    /// <summary>지금 읽는 곳(스크롤 위치와 지나온 마지막 제목) — 목차가 따라가는 데 쓴다 (01 F-37, 02 §17.27). 알 수 없으면 <c>null</c>.</summary>
    Task<ViewerReadingPosition?> GetReadingPositionAsync(CancellationToken cancellationToken);

    /// <summary>지금 보던 곳 — 탭을 떠날 때 기억한다 (01 F-54, 02 §17.36). 알 수 없으면 <c>null</c>.</summary>
    Task<ViewerScrollPosition?> GetScrollPositionAsync(CancellationToken cancellationToken);

    /// <summary>기억해 둔 곳으로 되돌린다 — 탭으로 돌아왔을 때 (01 F-54). 그림이 늦게 그려져 밀리면 뷰어가 잠시 다시 맞춘다.</summary>
    Task RestoreScrollPositionAsync(ViewerScrollPosition position, CancellationToken cancellationToken);

    /// <summary>
    /// 원본의 <paramref name="line"/>번 줄(1부터)이 든 블록이 보이게 스크롤한다 — 검색 결과 열기 (01 F-35, 02 §17.25).
    /// 줄 번호를 단 블록이 없는 문서는 <paramref name="fallbackRatio"/>(0~1)로 스크롤한다.
    /// </summary>
    Task ScrollToLineAsync(int line, double fallbackRatio, CancellationToken cancellationToken);

    /// <summary>문서 테마를 바꾼다. 문서를 아직 보여 주지 않았으면 기억해 두었다가 처음 보여 줄 때 쓴다 (02 §6.6·§17.3).</summary>
    Task ApplyThemeAsync(EffectiveTheme theme, CancellationToken cancellationToken);

    /// <summary>표시 배율을 넣는다. 뷰어를 다시 만들어도 이 값을 유지한다 (01 F-06, 02 §17.2).</summary>
    void SetZoomFactor(double factor);

    /// <summary>사용자가 `Ctrl+휠`로 배율을 바꿨다. <see cref="SetZoomFactor"/>로 넣은 값은 알리지 않는다.</summary>
    event EventHandler<double>? ZoomFactorChanged;

    /// <summary>
    /// 문서에서 <paramref name="term"/>을 처음부터 찾는다 (01 F-20, 02 §17.11). 비어 있으면 안 된다 — 빈 글자는 <see cref="StopFind"/>를 쓴다.
    /// 찾는 동안 문서가 바뀌면(다른 문서 표시·본문 교체) 뷰어가 새 내용에서 같은 글자로 다시 찾는다.
    /// </summary>
    Task StartFindAsync(string term, CancellationToken cancellationToken);

    /// <summary>다음 찾은 곳으로 간다. 끝에서는 처음으로 돈다. 찾는 중이 아니면 아무것도 하지 않는다.</summary>
    void FindNext();

    /// <summary>이전 찾은 곳으로 간다. 처음에서는 끝으로 돈다.</summary>
    void FindPrevious();

    /// <summary>찾기를 끝내고 강조를 지운다.</summary>
    void StopFind();

    /// <summary>
    /// 문서에서 <paramref name="term"/>이 나오는 곳을 모두 형광펜처럼 칠한다 (01 F-28 — 편집기에서 찾는 말을 미리보기에도 보여 준다).
    /// 스크롤과 찾기(<see cref="StartFindAsync"/>)의 위치는 건드리지 않는다. 본문을 바꿔도 다시 칠한다. 비었거나 <c>null</c>이면 지운다.
    /// </summary>
    Task SetTextHighlightAsync(string? term, bool matchCase, CancellationToken cancellationToken);

    /// <summary>찾은 개수나 지금 위치가 바뀌었다. <see cref="StopFind"/> 뒤에는 알리지 않는다.</summary>
    event EventHandler<FindMatchesChangedEventArgs>? FindMatchesChanged;

    /// <summary>
    /// 지금 보이는 문서의 인쇄 미리보기 창을 연다 (01 F-26, 02 §17.17). 창을 띄우면 돌아온다 — 인쇄가 끝나기를 기다리지 않는다.
    /// 결과물은 테마와 상관없이 밝은 테마다(아래 두 메서드도 같다).
    /// </summary>
    Task ShowPrintDialogAsync(CancellationToken cancellationToken);

    /// <summary>지금 보이는 문서를 PDF 파일로 만든다. 만들지 못하면 <c>false</c>.</summary>
    Task<bool> SaveAsPdfAsync(string filePath, CancellationToken cancellationToken);

    /// <summary>지금 보이는 본문의 HTML — 구문 색상과 그림으로 바뀐 다이어그램(밝은 테마)이 들어 있다. HTML 내보내기에 쓴다.</summary>
    Task<string> GetOutputHtmlAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 사용자가 문서 영역 위에 파일·폴더를 놓았다 (01 F-19). 한 번에 놓은 항목을 놓은 순서대로 모아 알린다 —
    /// 문서 영역은 창의 드롭 이벤트로 오지 않아 뷰어가 따로 알린다 (02 §17.10).
    /// </summary>
    event EventHandler<PathsDroppedEventArgs>? PathsDropped;
}

/// <summary>문서 영역 위에 놓은 항목의 로컬 경로(놓은 순서).</summary>
public sealed class PathsDroppedEventArgs(IReadOnlyList<string> paths) : EventArgs
{
    public IReadOnlyList<string> Paths { get; } = paths;
}

/// <summary>찾은 개수와 지금 위치(1부터, 찾은 곳이 없으면 0).</summary>
public sealed class FindMatchesChangedEventArgs(int matchCount, int activeMatchIndex) : EventArgs
{
    public int MatchCount { get; } = matchCount;

    public int ActiveMatchIndex { get; } = activeMatchIndex;
}

/// <summary>눌린 링크의 절대 URL(&lt;base href&gt; 기준으로 풀린 값).</summary>
public sealed class LinkActivatedEventArgs(string url) : EventArgs
{
    public string Url { get; } = url;
}
