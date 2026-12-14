using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 번호 목록의 번호를 차례대로 다시 매긴다 (01 F-42, 02 §17.32). 편집기 부품을 모르는 순수 함수다.
/// 한 목록은 "들여쓰기와 구분 기호(<c>.</c>·<c>)</c>)가 같은 번호 줄"의 이어짐이다 — 사이의 빈 줄과 더 들여쓴 줄(이어진 문단·안쪽 목록)은 건너뛰고,
/// 그 밖의 줄에서 끝난다.
/// </summary>
public static partial class ListRenumbering
{
    private const char LineFeed = '\n';
    private const char CarriageReturn = '\r';
    private const string IndentGroup = "indent";
    private const string NumberGroup = "number";
    private const string DelimiterGroup = "delimiter";

    /// <summary>
    /// 커서가 있는 번호 항목이 든 목록 전체를 첫 항목의 번호부터 차례로 매긴다. 첫 번호는 그대로 둔다(Markdown은 그 번호에서 목록을 시작한다).
    /// </summary>
    /// <returns>커서가 번호 항목 줄에 있지 않거나 바꿀 것이 없으면 <c>null</c>.</returns>
    public static TextEdit? RenumberList(string text, int caretOffset)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(caretOffset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(caretOffset, text.Length);

        // 코드 블록 안의 번호 줄은 목록이 아니다(2026-12-14 고침)
        if (MarkdownCodeBlocks.Contains(text, caretOffset))
        {
            return null;
        }

        var (renumbered, caret) = Renumber(text, caretOffset, fromCaretItem: false);
        return ReferenceEquals(renumbered, text) ? null : TextEdit.FromChange(text, renumbered, caret);
    }

    /// <summary>
    /// <paramref name="offset"/>이 든 번호 항목은 두고, 그 아래의 같은 목록 항목을 이어서 매긴 글을 돌려준다 — 새 항목을 끼워 넣은 뒤에 쓴다.
    /// 바꿀 것이 없으면 받은 글 그대로다.
    /// </summary>
    internal static string RenumberBelow(string text, int offset) => Renumber(text, offset, fromCaretItem: true).Text;

    /// <summary>
    /// <paramref name="offset"/>이 든 번호 목록이 항목 둘 이상이고 모두 같은 번호(`1.`, `1.`, …)로 적혔으면 다음 항목의 머리(`1. `)를,
    /// 아니면 <c>null</c>. 그런 목록은 Markdown이 차례대로 매겨 보여 주므로 쓰는 사람이 번호를 같게 둔 것이다.
    /// </summary>
    internal static string? RepeatedNumber(string text, int offset)
    {
        var lines = SplitLines(text);
        var caretLine = lines.FindLastIndex(line => line.Start <= offset);
        if (ReadItem(text, lines[caretLine]) is not { } anchor)
        {
            return null;
        }

        var siblings = Siblings(text, lines, caretLine, anchor, step: -1).Concat(Siblings(text, lines, caretLine, anchor, step: 1)).ToList();
        if (siblings.Count == 0 || siblings.Any(item => item.Number != anchor.Number))
        {
            return null;
        }

        // 들여쓰기·번호·기호·뒤 공백을 적힌 그대로 잇는다(`01.`처럼 적은 모양도 지킨다)
        var match = NumberedLine().Match(text, lines[caretLine].Start, lines[caretLine].End - lines[caretLine].Start);
        return match.Value;
    }

    private static (string Text, int Caret) Renumber(string text, int caretOffset, bool fromCaretItem)
    {
        var lines = SplitLines(text);
        var caretLine = lines.FindLastIndex(line => line.Start <= caretOffset);
        if (ReadItem(text, lines[caretLine]) is not { } anchor)
        {
            return (text, caretOffset);
        }

        var items = new List<Item> { anchor };
        if (!fromCaretItem)
        {
            items.InsertRange(0, Siblings(text, lines, caretLine, anchor, step: -1).Reverse());
        }

        items.AddRange(Siblings(text, lines, caretLine, anchor, step: 1));

        // 번호가 long을 넘으면 손대지 않는다
        if (items[0].Number > long.MaxValue - items.Count)
        {
            return (text, caretOffset);
        }

        return Rewrite(text, items, caretOffset);
    }

    // 뒤에서부터 바꿔 앞쪽 위치가 밀리지 않게 한다
    private static (string Text, int Caret) Rewrite(string text, List<Item> items, int caretOffset)
    {
        var builder = new StringBuilder(text);
        var caret = caretOffset;
        var changed = false;
        // 첫 항목(index 0)은 적힌 그대로 둔다 — 기준 번호이고, `01.`처럼 적은 모양도 지킨다
        for (var index = items.Count - 1; index >= 1; index--)
        {
            var item = items[index];
            var wanted = (items[0].Number + index).ToString(CultureInfo.InvariantCulture);
            if (text.AsSpan(item.NumberStart, item.NumberLength).SequenceEqual(wanted.AsSpan()))
            {
                continue;
            }

            builder.Remove(item.NumberStart, item.NumberLength).Insert(item.NumberStart, wanted);
            changed = true;
            if (caretOffset >= item.NumberStart + item.NumberLength)
            {
                caret += wanted.Length - item.NumberLength;
            }
            else if (caretOffset > item.NumberStart)
            {
                // 커서가 바뀌는 번호 안에 있었다 — 새 번호 뒤에 둔다
                caret += item.NumberStart + wanted.Length - caretOffset;
            }
        }

        return changed ? (builder.ToString(), caret) : (text, caretOffset);
    }

    // 한 방향으로 같은 목록의 항목을 모은다(가까운 것부터)
    private static IEnumerable<Item> Siblings(string text, List<Line> lines, int from, Item anchor, int step)
    {
        for (var index = from + step; index >= 0 && index < lines.Count; index += step)
        {
            var line = lines[index];
            var content = text.AsSpan(line.Start, line.End - line.Start);
            var indent = content.Length - content.TrimStart(" \t").Length;
            if (content.IsWhiteSpace() || indent > anchor.Indent)
            {
                continue;
            }

            if (ReadItem(text, line) is not { } item || item.Indent != anchor.Indent || item.Delimiter != anchor.Delimiter)
            {
                yield break;
            }

            yield return item;
        }
    }

    private static Item? ReadItem(string text, Line line)
    {
        var match = NumberedLine().Match(text, line.Start, line.End - line.Start);
        var number = match.Groups[NumberGroup];
        if (!match.Success || !long.TryParse(number.ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return null;
        }

        return new Item(number.Index, number.Length, value, match.Groups[IndentGroup].Length, match.Groups[DelimiterGroup].ValueSpan[0]);
    }

    private static List<Line> SplitLines(string text)
    {
        var lines = new List<Line>();
        var start = 0;
        while (true)
        {
            var lineFeed = text.IndexOf(LineFeed, start);
            var end = lineFeed < 0 ? text.Length : lineFeed;
            lines.Add(new Line(start, end > start && text[end - 1] == CarriageReturn ? end - 1 : end));
            if (lineFeed < 0)
            {
                return lines;
            }

            start = lineFeed + 1;
        }
    }

    // ListContinuation의 번호 줄과 같은 꼴이다 — 기호 뒤에 공백이 있어야 목록이다
    [GeneratedRegex(@"\G(?<indent>[ \t]*)(?<number>[0-9]+)(?<delimiter>[.)])[ \t]+", RegexOptions.CultureInvariant)]
    private static partial Regex NumberedLine();

    /// <summary>줄 하나. <see cref="End"/>는 줄 끝 글자 앞이다.</summary>
    private readonly record struct Line(int Start, int End);

    private readonly record struct Item(int NumberStart, int NumberLength, long Number, int Indent, char Delimiter);
}
