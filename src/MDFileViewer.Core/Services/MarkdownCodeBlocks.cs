using Markdig.Extensions.Yaml;
using Markdig.Syntax;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 글의 한 곳이 코드 블록 안인지 Markdig로 가린다 (01 F-33·F-42 보완, 02 §17.19). 울타리(```)만 세던 것과 달리 인용(`&gt;`) 안의 코드 블록,
/// 네 칸 들여쓴 코드 블록도 알아본다. 문서를 해석하므로 키를 칠 때마다가 아니라 목록 줄에서 `Enter`·번호 다시 매기기를 할 때만 부른다.
/// </summary>
public static class MarkdownCodeBlocks
{
    /// <summary><paramref name="offset"/>이 코드 블록(울타리·들여쓰기) 안이다. front matter는 코드로 보지 않는다(YAML 목록을 이어 쓸 수 있게).</summary>
    public static bool Contains(string text, int offset)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, text.Length);

        // 빠른 길: 울타리도 들여쓴 줄도 없으면 코드 블록이 있을 수 없다
        if (!text.Contains("```", StringComparison.Ordinal) && !text.Contains("~~~", StringComparison.Ordinal)
            && !text.Contains("    ", StringComparison.Ordinal) && !text.Contains('\t'))
        {
            return false;
        }

        return MarkdownRenderer.Parse(text)
            .Descendants<CodeBlock>()
            .Any(block => block is not YamlFrontMatterBlock && block.Span.Start <= offset && offset <= EndOf(block));
    }

    // 닫지 않은 울타리 블록이 문서 끝까지 갈 때 Markdig의 Span은 여는 줄에서 끝난다(Markdig 1.6 확인) — 마지막 내용 줄 끝까지로 본다
    private static int EndOf(CodeBlock block) =>
        block.Lines.Count > 0 ? Math.Max(block.Span.End, block.Lines.Lines[block.Lines.Count - 1].Slice.End) : block.Span.End;
}
