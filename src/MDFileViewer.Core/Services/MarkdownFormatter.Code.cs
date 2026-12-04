using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 코드 서식 — 코드 버튼은 인라인 코드(<c>`글`</c>)만 넣고, 코드 블록(<c>```</c> 울타리)을 넣고·언어를 바꾸고·푸는 일은
/// "코드 블록" 메뉴가 맡는다 (01 F-28·F-39, 2026-11-26 사용자 결정 — 버튼 하나가 상황을 짐작하던 것을 둘로 나눴다).
/// </summary>
public static partial class MarkdownFormatter
{
    private const string FenceMarker = "```";
    private const char FenceSymbol = '`';
    private const string CarriageReturnLineFeed = "\r\n";
    private const string LineFeedOnly = "\n";
    private const char TildeFenceSymbol = '~';
    private const char Space = ' ';

    // CommonMark: 울타리는 기호 3개 이상, 들여쓰기는 3칸까지다(4칸부터는 들여쓴 코드 블록)
    private const int MinFenceLength = 3;
    private const int MaxFenceIndent = 3;

    /// <summary>글에서 줄 범위 하나. <see cref="End"/>는 줄 끝 글자(<c>\r</c>·<c>\n</c>) 앞이다.</summary>
    private readonly record struct LineSpan(int Start, int End);

    /// <summary>
    /// 끝의 공백·줄 끝을 뺀 선택이 두 줄 이상에 걸치는지 — 한 줄을 줄 끝까지 끌어 고른 것은 한 줄이다.
    /// 인라인 코드는 줄을 넘길 수 없어, 창이 이것으로 코드 버튼을 막고 코드 블록 메뉴를 알린다.
    /// </summary>
    public static bool SpansLines(string text, int selectionStart, int selectionLength)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionStart);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(selectionStart + selectionLength, text.Length, nameof(selectionLength));

        var (start, length) = TrimSelection(text, selectionStart, selectionLength);
        return text.AsSpan(start, length).Contains(LineFeed);
    }

    // 여러 줄을 고른 채로는 아무것도 바꾸지 않는다 — 줄을 넘긴 `…`은 뜻한 모양이 아니다
    private static TextEdit ToggleCode(string text, int selectionStart, int selectionLength) =>
        SpansLines(text, selectionStart, selectionLength)
            ? new TextEdit(selectionStart, 0, string.Empty, selectionStart, selectionLength)
            : ToggleInline(text, selectionStart, selectionLength, CodeMarker);

    /// <summary>
    /// 선택의 시작이 든 코드 블록의 울타리 두 줄을 지운다 — "코드 블록" 메뉴의 "코드 블록 풀기"가 쓴다. 닫히지 않은 블록은 여는 줄만 지운다.
    /// 코드 블록 밖이면 <c>null</c>. 선택은 본문의 같은 글에 그대로 두고, 울타리 줄에 있던 것은 본문 끝으로 옮긴다.
    /// </summary>
    public static TextEdit? RemoveCodeBlock(string text, int selectionStart, int selectionLength)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionStart);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(selectionStart + selectionLength, text.Length, nameof(selectionLength));

        if (FindFence(text, selectionStart) is not { } fence)
        {
            return null;
        }

        var afterOpening = NextLineStart(text, new LineSpan(fence.LineStart, fence.LineEnd));
        var bodyStart = Math.Min(afterOpening, text.Length);
        var (blockEnd, bodyEnd) = (text.Length, text.Length);
        if (FindClosingLine(text, fence, afterOpening) is { } closing)
        {
            // 닫는 줄 앞의 줄 끝 글자는 본문에 넣지 않는다 — 닫는 줄 뒤의 것이 그 자리를 잇는다
            blockEnd = closing.End;
            bodyEnd = closing.Start > bodyStart ? LineAt(text, closing.Start - 1).End : bodyStart;
        }

        var body = text[bodyStart..bodyEnd];
        var shift = bodyStart - fence.LineStart;
        var start = Math.Clamp(selectionStart - shift, fence.LineStart, fence.LineStart + body.Length);
        var end = Math.Clamp(selectionStart + selectionLength - shift, start, fence.LineStart + body.Length);
        return new TextEdit(fence.LineStart, blockEnd - fence.LineStart, body, start, end - start);
    }

    /// <summary>
    /// 코드 블록의 언어 이름을 정한다 (01 F-39) — 도구 모음의 "코드 블록" 메뉴가 쓴다. 선택의 시작이 코드 블록 안이면 여는 울타리의 이름을 바꾸고,
    /// 밖이면 선택이 걸친 줄(빈 줄이면 빈 블록)을 그 언어의 코드 블록으로 감싼다. <paramref name="language"/>가 비면 이름을 지운다.
    /// </summary>
    /// <param name="newLine">블록을 새로 넣을 때 쓸 줄 끝. 주지 않으면 글에 쓰인 것을 따른다.</param>
    public static TextEdit SetCodeLanguage(string text, int selectionStart, int selectionLength, string language, string? newLine = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(language);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionStart);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionLength);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(selectionStart + selectionLength, text.Length, nameof(selectionLength));

        if (FindFence(text, selectionStart) is { } fence)
        {
            // 이름 뒤의 다른 글(```js title)은 남기지 않는다 — 뷰어는 첫 낱말만 언어로 읽는다
            var delta = language.Length - (fence.LineEnd - fence.InfoStart);
            return selectionStart > fence.LineEnd
                ? new TextEdit(fence.InfoStart, fence.LineEnd - fence.InfoStart, language, selectionStart + delta, selectionLength)
                : new TextEdit(fence.InfoStart, fence.LineEnd - fence.InfoStart, language, fence.InfoStart + language.Length, 0);
        }

        var (start, length) = TrimSelection(text, selectionStart, selectionLength);
        var range = new LineSpan(LineAt(text, start).Start, LineAt(text, start + length).End);
        newLine ??= text.Contains(CarriageReturnLineFeed, StringComparison.Ordinal) ? CarriageReturnLineFeed : LineFeedOnly;

        // 언어는 이미 적혔으니 커서(선택)는 코드 자리에 둔다
        var opening = FenceMarker + language + newLine;
        var body = text[range.Start..range.End];
        return string.IsNullOrWhiteSpace(body)
            ? new TextEdit(range.Start, body.Length, opening + newLine + FenceMarker, range.Start + opening.Length, 0)
            : new TextEdit(range.Start, body.Length, opening + body + newLine + FenceMarker, range.Start + opening.Length, body.Length);
    }

    /// <summary>
    /// <paramref name="offset"/>이 든 코드 블록의 언어 이름(여는 울타리 뒤의 첫 낱말). 이름이 없으면 빈 문자열, 코드 블록 밖이면 <c>null</c>.
    /// </summary>
    public static string? GetCodeLanguage(string text, int offset)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, text.Length);
        if (FindFence(text, offset) is not { } fence)
        {
            return null;
        }

        var info = text.AsSpan(fence.InfoStart, fence.LineEnd - fence.InfoStart).Trim();
        var nameEnd = info.IndexOfAny(Space, '\t');
        return (nameEnd < 0 ? info : info[..nameEnd]).ToString();
    }

    /// <summary>울타리 줄 하나. <see cref="InfoStart"/>부터 <see cref="LineEnd"/>까지가 언어 이름 자리다.</summary>
    private readonly record struct Fence(char Symbol, int Length, int LineStart, int InfoStart, int LineEnd);

    /// <summary>
    /// <paramref name="offset"/>이 든 줄을 품은 코드 블록의 여는 울타리 — 울타리 줄 자체도 블록 안으로 본다. 닫히지 않은 블록은 글 끝까지다.
    /// 위에서부터 세어야 여는 것과 닫는 것을 가릴 수 있다.
    /// </summary>
    private static Fence? FindFence(string text, int offset)
    {
        Fence? open = null;
        var start = 0;
        while (true)
        {
            var line = LineAt(text, start);
            var next = NextLineStart(text, line);
            var fence = ReadFence(text, line);

            var closes = open is { } current && fence is { } closing && Closes(text, current, closing);
            open ??= fence;
            if (offset < next)
            {
                return open;
            }

            if (closes)
            {
                open = null;
            }

            start = next;
        }
    }

    /// <summary><paramref name="from"/>(여는 줄의 다음 줄)부터 찾은, <paramref name="open"/>을 닫는 줄. 닫히지 않았으면 <c>null</c>.</summary>
    private static LineSpan? FindClosingLine(string text, Fence open, int from)
    {
        // 마지막 줄의 다음 줄 시작은 글 길이보다 크다(NextLineStart) — 여는 줄이 마지막 줄이면 돌지 않는다
        var start = from;
        while (start <= text.Length)
        {
            var line = LineAt(text, start);
            if (ReadFence(text, line) is { } fence && Closes(text, open, fence))
            {
                return line;
            }

            start = NextLineStart(text, line);
        }

        return null;
    }

    // 닫는 울타리는 여는 것과 같은 기호로 그 이상 길고, 뒤에 글이 없다
    private static bool Closes(string text, Fence open, Fence candidate) =>
        candidate.Symbol == open.Symbol && candidate.Length >= open.Length
        && text.AsSpan(candidate.InfoStart, candidate.LineEnd - candidate.InfoStart).IsWhiteSpace();

    private static Fence? ReadFence(string text, LineSpan line)
    {
        var start = line.Start;
        while (start < line.End && start - line.Start < MaxFenceIndent && text[start] == Space)
        {
            start++;
        }

        if (start == line.End || text[start] is not (FenceSymbol or TildeFenceSymbol))
        {
            return null;
        }

        var symbol = text[start];
        var end = start;
        while (end < line.End && text[end] == symbol)
        {
            end++;
        }

        // 백틱 울타리는 같은 줄 뒤쪽에 백틱이 없어야 한다(있으면 인라인 코드다)
        var isFence = end - start >= MinFenceLength && (symbol != FenceSymbol || !text.AsSpan(end, line.End - end).Contains(FenceSymbol));
        return isFence ? new Fence(symbol, end - start, line.Start, end, line.End) : null;
    }

    /// <summary><paramref name="offset"/>이 든 줄. 줄 끝 글자는 넣지 않는다.</summary>
    private static LineSpan LineAt(string text, int offset)
    {
        var start = offset == 0 ? 0 : text.LastIndexOf(LineFeed, offset - 1) + 1;
        var lineFeed = text.IndexOf(LineFeed, offset);
        var end = lineFeed < 0 ? text.Length : lineFeed;

        // CRLF 문서의 `\r`은 줄 끝 글자다 — 줄에 넣으면 바꾼 글이 `\r`과 `\n` 사이에 끼어든다
        return new LineSpan(start, end > start && text[end - 1] == CarriageReturn ? end - 1 : end);
    }

    /// <summary>다음 줄이 시작하는 곳. 마지막 줄이면 글 길이보다 큰 값.</summary>
    private static int NextLineStart(string text, LineSpan line)
    {
        var lineFeed = text.IndexOf(LineFeed, line.End);
        return lineFeed < 0 ? text.Length + 1 : lineFeed + 1;
    }
}
