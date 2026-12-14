using System.Text;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 파일·폴더를 옮기거나 이름을 바꾼 뒤 문서 안의 상대 경로 링크·그림을 새 경로에 맞게 고친다 (01 F-55, 02 §17.37).
/// 옮긴 대상을 가리키는 링크와, 옮긴 문서 자신이 밖을 가리키는 링크 둘 다다. Markdown 링크(`[글](주소)`, `![그림](주소)`)와
/// 참조 정의(`[이름]: 주소`)만 고친다 — 코드 안의 글, 원시 HTML(`&lt;a href&gt;`, `&lt;img src&gt;`), 웹 주소, `/`로 시작하는 주소, 앵커만 있는 링크는 그대로 둔다.
/// </summary>
public static class LinkRewriter
{
    private const char Slash = '/';
    private const char Backslash = '\\';
    private const string CurrentFolderPrefix = "./";
    private const string ParentFolderPrefix = "../";

    // 표시와 같은 확장을 쓰되 주소의 정확한 위치를 얻는다
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseYamlFrontMatter()
        .UsePreciseSourceLocation()
        .Build();

    /// <summary>
    /// 고칠 곳을 찾는다. 문서 자신이 옮겨졌으면 <paramref name="oldDocumentPath"/>와 <paramref name="newDocumentPath"/>가 다르다.
    /// <paramref name="movedOldPath"/>(파일 또는 폴더)가 <paramref name="movedNewPath"/>로 옮겨졌다. 경로는 모두 전체 경로다.
    /// </summary>
    public static IReadOnlyList<LinkFix> FindFixes(
        string markdown, string oldDocumentPath, string newDocumentPath, string movedOldPath, string movedNewPath)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentException.ThrowIfNullOrEmpty(oldDocumentPath);
        ArgumentException.ThrowIfNullOrEmpty(newDocumentPath);
        ArgumentException.ThrowIfNullOrEmpty(movedOldPath);
        ArgumentException.ThrowIfNullOrEmpty(movedNewPath);

        // 링크가 없는 문서(대부분)는 해석하지 않는다
        if (!markdown.Contains("](", StringComparison.Ordinal) && !markdown.Contains("]:", StringComparison.Ordinal))
        {
            return [];
        }

        var oldFolder = Path.GetDirectoryName(oldDocumentPath)!;
        var newFolder = Path.GetDirectoryName(newDocumentPath)!;
        var fixes = new List<LinkFix>();
        foreach (var (start, length) in UrlSpans(markdown))
        {
            var written = markdown.Substring(start, length);
            if (Rewrite(written, oldFolder, newFolder, movedOldPath, movedNewPath) is { } url)
            {
                fixes.Add(new LinkFix(start, length, url));
            }
        }

        return fixes;
    }

    /// <summary>고칠 곳을 글에 적용한다. 서로 겹치지 않는 <see cref="FindFixes"/>의 결과를 받는다.</summary>
    public static string Apply(string markdown, IReadOnlyList<LinkFix> fixes)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(fixes);
        var builder = new StringBuilder(markdown);
        foreach (var fix in fixes.OrderByDescending(fix => fix.Start))
        {
            builder.Remove(fix.Start, fix.Length).Insert(fix.Start, fix.Url);
        }

        return builder.ToString();
    }

    private static IEnumerable<(int Start, int Length)> UrlSpans(string markdown)
    {
        var document = Markdown.Parse(markdown, Pipeline);
        var spans = new List<(int Start, int Length)>();

        // 참조 링크(`[글][이름]`)는 정의 쪽 주소를 고친다 — 링크 자리의 Span은 주소가 아니다
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (link is { Reference: null, IsAutoLink: false, Url.Length: > 0 } && IsWrittenUrl(markdown, link.UrlSpan, link.Url))
            {
                spans.Add((link.UrlSpan.Start, link.UrlSpan.Length));
            }
        }

        foreach (var definition in document.Descendants<LinkReferenceDefinition>())
        {
            if (definition.Url is { Length: > 0 } url && IsWrittenUrl(markdown, definition.UrlSpan, url))
            {
                spans.Add((definition.UrlSpan.Start, definition.UrlSpan.Length));
            }
        }

        return spans.Distinct();
    }

    // Span이 실제로 그 주소를 적은 곳인지 확인한다 — 다르면(Markdig가 만든 링크 등) 고치지 않는다
    private static bool IsWrittenUrl(string markdown, SourceSpan span, string url)
    {
        if (span.Length <= 0 || span.Start < 0 || span.Start + span.Length > markdown.Length)
        {
            return false;
        }

        var written = markdown.AsSpan(span.Start, span.Length);
        return written.SequenceEqual(url) || (written.Length >= 2 && written[0] == '<' && written[^1] == '>' && written[1..^1].SequenceEqual(url));
    }

    // 적힌 주소를 새 주소로. 바꿀 필요가 없거나 다룰 수 없는 주소면 null
    private static string? Rewrite(string written, string oldFolder, string newFolder, string movedOldPath, string movedNewPath)
    {
        var isAngled = written.Length >= 2 && written[0] == '<' && written[^1] == '>';
        var url = isAngled ? written[1..^1] : written;
        if (!IsRelativePath(url))
        {
            return null;
        }

        var suffixStart = url.IndexOfAny(['#', '?']);
        var pathPart = suffixStart < 0 ? url : url[..suffixStart];
        var suffix = suffixStart < 0 ? string.Empty : url[suffixStart..];
        if (pathPart.Length == 0)
        {
            return null;
        }

        // 뷰어(브라우저)가 주소를 푸는 것과 같게 퍼센트 인코딩을 풀고 `\`를 `/`로 본다
        var relative = Uri.UnescapeDataString(pathPart).Replace(Backslash, Slash);
        string oldTarget;
        try
        {
            oldTarget = Path.GetFullPath(Path.Combine(oldFolder, relative));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        var newTarget = PathScope.IsInside(oldTarget, movedOldPath) ? PathScope.Rebase(oldTarget, movedOldPath, movedNewPath) : oldTarget;
        var oldRelative = Path.GetRelativePath(oldFolder, oldTarget).Replace(Backslash, Slash);
        var newRelative = Path.GetRelativePath(newFolder, newTarget).Replace(Backslash, Slash);

        // 다른 드라이브로 가서 상대 경로로 적을 수 없거나, 가리키는 곳이 그대로면 고치지 않는다(대소문자만 바뀐 이름은 고친다)
        if (Path.IsPathRooted(newRelative) || string.Equals(oldRelative, newRelative, StringComparison.Ordinal))
        {
            return null;
        }

        return Format(newRelative, pathPart, suffix, isAngled);
    }

    // 웹 주소(`https:`), 드라이브 경로(`C:`), `//`·`/`로 시작하는 주소, 빈 주소, 앵커만 있는 주소는 고치지 않는다
    private static bool IsRelativePath(string url) =>
        url.Length > 0
        && url[0] is not ('#' or '?' or Slash or Backslash)
        && !HasScheme(url);

    private static bool HasScheme(string url)
    {
        var colon = url.IndexOf(':', StringComparison.Ordinal);
        var firstSeparator = url.IndexOfAny([Slash, Backslash, '#', '?']);
        return colon >= 0 && (firstSeparator < 0 || colon < firstSeparator);
    }

    // 적은 사람의 모양을 따른다: `./`로 시작했으면 남기고, 폴더 주소의 끝 `/`를 남기고, 공백을 %20으로 적었으면 그렇게 적는다.
    // 공백·괄호가 있으면 꺾쇠(`<…>`)로 감싼다 — 그대로 두면 Markdown이 주소의 끝으로 본다
    private static string Format(string newRelative, string writtenPath, string suffix, bool isAngled)
    {
        var path = newRelative == "." ? string.Empty : newRelative;
        if (writtenPath.EndsWith(Slash) && path.Length > 0 && !path.EndsWith(Slash))
        {
            path += Slash;
        }

        if (writtenPath.StartsWith(CurrentFolderPrefix, StringComparison.Ordinal) && !path.StartsWith(ParentFolderPrefix, StringComparison.Ordinal))
        {
            path = CurrentFolderPrefix + path;
        }

        // 이름에 든 `%`는 인코딩으로 읽히지 않게 적는다
        path = path.Replace("%", "%25", StringComparison.Ordinal);
        var usesPercentSpaces = writtenPath.Contains("%20", StringComparison.Ordinal);
        if (usesPercentSpaces)
        {
            path = path.Replace(" ", "%20", StringComparison.Ordinal);
        }

        var url = path + suffix;
        var needsAngles = isAngled || url.Any(character => character is ' ' or '(' or ')' or '<' or '>');
        return needsAngles ? $"<{url.Replace("<", "%3C", StringComparison.Ordinal).Replace(">", "%3E", StringComparison.Ordinal)}>" : url;
    }
}
