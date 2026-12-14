using System.Text;
using System.Text.RegularExpressions;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 여러 줄에 걸친 굵게·기울임·취소선과 링크 벗기기 (01 F-28 보완, 02 §17.19).
/// </summary>
public static partial class MarkdownFormatter
{
    private const string TextGroup = "text";

    // 굵게 등을 여러 줄에 걸쳐 고르면 줄마다 따로 감싼다. 선택 전체의 양 끝에만 붙이면 빈 줄·목록 기호를 건너
    // Markdown이 서식으로 보지 않았다(01 F-28 알려진 한계, 2026-12-14 고침). 줄 머리의 인용·목록·제목 기호는 기호 밖에 둔다
    private static TextEdit ToggleInlineSpans(string text, int selectionStart, int selectionLength, string marker)
    {
        var (start, length) = TrimSelection(text, selectionStart, selectionLength);
        var segments = LineSegments(text, start, start + length);
        if (segments.Count <= 1)
        {
            return segments.Count == 1
                ? ToggleInline(text, segments[0].Start, segments[0].End - segments[0].Start, marker)
                : ToggleInline(text, selectionStart, selectionLength, marker);
        }

        // 모든 줄이 이미 감싸여 있으면 모두 벗기고, 아니면 감싸이지 않은 줄만 감싼다(같은 키를 다시 누르면 꺼진다)
        var applied = segments.Select(segment => AppliedVariant(text, segment, marker)).ToList();
        var isAllApplied = applied.All(variant => variant is not null);
        var rangeStart = segments[0].Start;
        var rangeEnd = segments[^1].End;
        var replacement = new StringBuilder();
        var position = rangeStart;
        for (var index = 0; index < segments.Count; index++)
        {
            var (segmentStart, segmentEnd) = segments[index];
            replacement.Append(text, position, segmentStart - position);
            var inner = text[segmentStart..segmentEnd];
            if (isAllApplied)
            {
                var size = applied[index]!.Length;
                replacement.Append(inner, size, inner.Length - (size * 2));
            }
            else
            {
                replacement.Append(applied[index] is null ? marker + inner + marker : inner);
            }

            position = segmentEnd;
        }

        var result = replacement.ToString();
        return new TextEdit(rangeStart, rangeEnd - rangeStart, result, rangeStart, result.Length);
    }

    // 줄 안에서 이미 그 서식으로 감싼 부분이면 감싼 기호(`**` 또는 `__`), 아니면 null
    private static string? AppliedVariant(string text, (int Start, int End) segment, string marker) =>
        VariantsOf(marker).FirstOrDefault(variant => segment.End - segment.Start >= variant.Length * 2
            && IsApplied(variant, RunForward(text, segment.Start, segment.End, variant[0]))
            && IsApplied(variant, RunBackward(text, segment.End, segment.Start, variant[0]))
            && IsEmphasisBoundary(text, variant[0], segment.Start - 1, segment.End));

    // 선택 안의 줄마다 감쌀 부분. 줄 머리 기호와 앞뒤 공백을 빼고, 빈 줄·코드 울타리·표 줄은 건너뛴다
    private static List<(int Start, int End)> LineSegments(string text, int start, int end)
    {
        var segments = new List<(int Start, int End)>();
        var lineStart = start == 0 ? 0 : text.LastIndexOf(LineFeed, start - 1) + 1;
        while (lineStart <= end && lineStart <= text.Length)
        {
            var lineFeed = text.IndexOf(LineFeed, lineStart);
            var lineEnd = lineFeed < 0 ? text.Length : lineFeed;
            var line = text[lineStart..lineEnd].TrimEnd(CarriageReturn);
            var content = line.TrimStart();
            if (!content.StartsWith("```", StringComparison.Ordinal) && !content.StartsWith("~~~", StringComparison.Ordinal)
                && !content.StartsWith('|'))
            {
                var segmentStart = Math.Max(start, lineStart + InlinePrefix().Match(line).Length);
                var segmentEnd = Math.Min(end, lineStart + line.Length);
                while (segmentStart < segmentEnd && char.IsWhiteSpace(text[segmentStart]))
                {
                    segmentStart++;
                }

                while (segmentEnd > segmentStart && char.IsWhiteSpace(text[segmentEnd - 1]))
                {
                    segmentEnd--;
                }

                if (segmentStart < segmentEnd)
                {
                    segments.Add((segmentStart, segmentEnd));
                }
            }

            if (lineFeed < 0)
            {
                break;
            }

            lineStart = lineFeed + 1;
        }

        return segments;
    }

    // 커서나 선택이 링크(`[글](주소)`) 안에 있으면 글만 남긴다 — 링크 단추를 다시 누르면 꺼진다(01 F-28 보완). 그림(`![…](…)`)은 벗기지 않는다
    private static TextEdit? TryUnwrapLink(string text, int selectionStart, int selectionLength)
    {
        var (start, length) = TrimSelection(text, selectionStart, selectionLength);
        var end = start + length;
        var lineStart = start == 0 ? 0 : text.LastIndexOf(LineFeed, start - 1) + 1;
        var lineFeed = text.IndexOf(LineFeed, lineStart);
        var lineEnd = lineFeed < 0 ? text.Length : lineFeed;
        if (end > lineEnd)
        {
            return null;
        }

        foreach (Match match in InlineLink().Matches(text, lineStart))
        {
            var linkStart = match.Index;
            if (linkStart >= lineEnd)
            {
                break;
            }

            if (linkStart <= start && end <= linkStart + match.Length && (linkStart == 0 || text[linkStart - 1] != '!'))
            {
                var label = match.Groups[TextGroup].Value;
                return new TextEdit(linkStart, match.Length, label, linkStart, label.Length);
            }
        }

        return null;
    }

    // 들여쓰기, 인용(`>`), 제목(`#`), 목록·작업 목록 기호
    [GeneratedRegex(@"^[ \t]*(?:>[ \t]?)*[ \t]*(?:#{1,6}[ \t]+|[-*+][ \t]+(?:\[[ xX]\][ \t]+)?|\d+[.)][ \t]+)?", RegexOptions.CultureInvariant)]
    private static partial Regex InlinePrefix();

    [GeneratedRegex(@"\[(?<text>[^\]\n]*)\]\([^)\n]*\)", RegexOptions.CultureInvariant)]
    private static partial Regex InlineLink();
}
