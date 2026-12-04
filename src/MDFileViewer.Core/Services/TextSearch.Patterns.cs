using System.Text;
using System.Text.RegularExpressions;

namespace MDFileViewer.Core.Services;

/// <summary>찾는 방법 (01 F-28·F-41). 셋 다 끄면 글자 그대로, 대소문자를 가리지 않고 찾는다.</summary>
/// <param name="MatchCase">대소문자를 가린다.</param>
/// <param name="WholeWord">낱말 전체가 같을 때만 찾는다 — 앞뒤가 글자·숫자·밑줄이 아니어야 한다.</param>
/// <param name="UseRegex">찾을 말을 .NET 정규식으로 읽는다.</param>
public sealed record SearchOptions(bool MatchCase, bool WholeWord = false, bool UseRegex = false)
{
    /// <summary>정규식 엔진 없이 글자 비교만으로 찾을 수 있는가.</summary>
    internal bool IsPlain => !WholeWord && !UseRegex;
}

/// <summary>
/// 단어 단위·정규식 찾기 (01 F-41, 02 §17.31). 두 옵션은 .NET 정규식으로 찾는다 — 단어 단위는 찾을 말을 글자 그대로(이스케이프) 넣고 앞뒤 경계를 붙인다.
/// 잘못된 정규식과 시간이 너무 걸리는 정규식은 예외로 올리지 않고 "찾은 곳 없음"으로 돌려준다(치는 도중의 식은 대개 미완성이다).
/// </summary>
public static partial class TextSearch
{
    // `\b`를 쓰지 않는다 — 기호로 시작하거나 끝나는 말(`c++`)에서는 `\b`가 기호와 공백 사이를 경계로 보지 않아 찾지 못한다
    private const string WordStart = @"(?<![\p{L}\p{N}_])";
    private const string WordEnd = @"(?![\p{L}\p{N}_])";

    // .NET의 `$`는 `\n` 앞에서만 맞고 `.`은 `\r`도 잡는다 — 줄 끝이 `\r\n`인 문서에서 줄 끝의 글을 찾지 못하고,
    // `.+`를 바꾸면 `\r`이 지워져 줄 끝이 섞인다(리뷰 2026-11-26). 두 기호를 줄 끝 두 가지를 모두 아는 식으로 바꿔 넣는다
    private const string LineEndAnchor = @"(?=\r?$)";
    private const string AnyButLineEnd = @"[^\r\n]";
    private const char Escape = '\\';
    private const char ClassOpen = '[';
    private const char ClassClose = ']';
    private const char ClassNegation = '^';
    private const char Dollar = '$';
    private const char Dot = '.';

    /// <summary>찾을 말이 쓸 수 있는 식인가. 정규식이 아니면 늘 <c>true</c>.</summary>
    public static bool IsValidPattern(string pattern, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        ArgumentNullException.ThrowIfNull(options);
        return !options.UseRegex || pattern.Length == 0 || BuildRegex(pattern, options) is not null;
    }

    /// <inheritdoc cref="FindNext(string, string, int, bool)"/>
    public static TextMatch? FindNext(string text, string pattern, int from, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.IsPlain)
        {
            return FindNext(text, pattern, from, options.MatchCase);
        }

        ValidateOffset(text, from);
        if (string.IsNullOrEmpty(pattern) || BuildRegex(pattern, options) is not { } regex)
        {
            return null;
        }

        return FirstNonEmpty(regex, text, from) ?? (from > 0 ? FirstNonEmpty(regex, text, 0) : null);
    }

    /// <inheritdoc cref="FindPrevious(string, string, int, bool)"/>
    public static TextMatch? FindPrevious(string text, string pattern, int before, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.IsPlain)
        {
            return FindPrevious(text, pattern, before, options.MatchCase);
        }

        ValidateOffset(text, before);

        // 정규식은 뒤에서부터 찾으면 다른 곳이 나올 수 있다(욕심 많은 수량자) — 앞에서부터 찾은 목록에서 고른다
        var matches = FindAll(text, pattern, options);
        return matches.LastOrDefault(match => match.Start + match.Length <= before) ?? matches.LastOrDefault();
    }

    /// <inheritdoc cref="FindAll(string, string, bool, int)"/>
    public static IReadOnlyList<TextMatch> FindAll(string text, string pattern, SearchOptions options, int maxCount = int.MaxValue) =>
        FindAll(text, pattern, options, out _, maxCount);

    /// <inheritdoc cref="FindAll(string, string, bool, int)"/>
    /// <param name="timedOut">
    /// 정규식이 시간 제한(<see cref="AppConstants.RegexSearchTimeout"/>)에 걸렸다 — 돌려준 목록은 그때까지 찾은 것뿐이다.
    /// "찾은 곳 없음"과 구분해 알리고, 모두 바꾸기는 하지 않는다(리뷰 2026-12-05).
    /// </param>
    public static IReadOnlyList<TextMatch> FindAll(string text, string pattern, SearchOptions options, out bool timedOut, int maxCount = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(options);
        timedOut = false;
        if (options.IsPlain)
        {
            return FindAll(text, pattern, options.MatchCase, maxCount);
        }

        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrEmpty(pattern) || BuildRegex(pattern, options) is not { } regex)
        {
            return [];
        }

        var matches = new List<TextMatch>();
        try
        {
            for (var match = regex.Match(text); match.Success && matches.Count < maxCount; match = match.NextMatch())
            {
                // 길이 0인 곳(`x*`)은 고를 수도 바꿀 수도 없다
                if (match.Length > 0)
                {
                    matches.Add(new TextMatch(match.Index, match.Length));
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            // 시간 안에 찾은 데까지만 돌려준다 — 편집기가 멈추는 것보다 낫다
            timedOut = true;
        }

        return matches;
    }

    /// <inheritdoc cref="IsMatch(string, int, int, string, bool)"/>
    public static bool IsMatch(string text, int start, int length, string pattern, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.IsPlain)
        {
            return IsMatch(text, start, length, pattern, options.MatchCase);
        }

        return MatchAt(text, start, length, pattern, options) is not null;
    }

    /// <summary>
    /// 찾은 곳 하나를 바꿀 글. 정규식일 때는 바꿀 말의 <c>$1</c>·<c>${이름}</c>을 그곳에서 잡힌 묶음으로 채운다(<c>$$</c>는 <c>$</c>).
    /// 그 밖에는 바꿀 말 그대로다.
    /// </summary>
    public static string GetReplacement(string text, TextMatch match, string pattern, string replacement, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(match);
        return GetReplacements(text, [match], pattern, replacement, options)[0];
    }

    /// <summary>찾은 곳마다의 바꿀 글 — 모두 바꾸기가 쓴다. 식을 한 번만 만든다.</summary>
    public static IReadOnlyList<string> GetReplacements(
        string text, IReadOnlyList<TextMatch> matches, string pattern, string replacement, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(matches);
        ArgumentNullException.ThrowIfNull(replacement);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.UseRegex || string.IsNullOrEmpty(pattern) || BuildRegex(pattern, options) is not { } regex)
        {
            return [.. matches.Select(_ => replacement)];
        }

        return [.. matches.Select(match => Expand(regex, text, match, replacement))];
    }

    /// <summary>
    /// <see cref="GetReplacements"/>와 같되, 한 곳이라도 시간 제한에 걸리면 바로 멈추고 <c>null</c>을 돌려준다 — 모두 바꾸기가 일부만 바꾸고
    /// "모두 바꿨다"고 하지 않게 한다. 멈추므로 시간 초과가 곳마다 쌓이지 않는다(리뷰 2026-12-05).
    /// </summary>
    public static IReadOnlyList<string>? TryGetReplacements(
        string text, IReadOnlyList<TextMatch> matches, string pattern, string replacement, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(matches);
        ArgumentNullException.ThrowIfNull(replacement);
        ArgumentNullException.ThrowIfNull(options);
        if (!options.UseRegex || string.IsNullOrEmpty(pattern) || BuildRegex(pattern, options) is not { } regex)
        {
            return [.. matches.Select(_ => replacement)];
        }

        var replacements = new List<string>(matches.Count);
        foreach (var match in matches)
        {
            if (TryExpand(regex, text, match, replacement, out var expanded) is false)
            {
                return null;
            }

            replacements.Add(expanded);
        }

        return replacements;
    }

    // 그곳을 다시 맞춰 보지 못하면(시간 초과, 찾은 곳이 아닌 범위) 원래 글을 그대로 둔다 — `$1`을 글자 그대로 넣는 것보다 안전하다
    private static string Expand(Regex regex, string text, TextMatch match, string replacement)
    {
        _ = TryExpand(regex, text, match, replacement, out var expanded);
        return expanded;
    }

    /// <returns>시간 제한에 걸렸으면 <c>false</c>(<paramref name="expanded"/>는 원래 글).</returns>
    private static bool TryExpand(Regex regex, string text, TextMatch match, string replacement, out string expanded)
    {
        expanded = text.Substring(match.Start, match.Length);
        try
        {
            var found = regex.Match(text, match.Start);
            if (found.Success && found.Index == match.Start && found.Length == match.Length)
            {
                expanded = found.Result(replacement);
            }

            return true;
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }
    }

    // 그 자리에서 시작해 그 길이로 끝나는 곳일 때만 돌려준다
    private static Match? MatchAt(string text, int start, int length, string pattern, SearchOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrEmpty(pattern) || length <= 0 || start < 0 || start + length > text.Length
            || BuildRegex(pattern, options) is not { } regex)
        {
            return null;
        }

        try
        {
            var match = regex.Match(text, start);
            return match.Success && match.Index == start && match.Length == length ? match : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private static TextMatch? FirstNonEmpty(Regex regex, string text, int from)
    {
        try
        {
            var match = regex.Match(text, from);
            while (match.Success && match.Length == 0)
            {
                match = match.NextMatch();
            }

            return match.Success ? new TextMatch(match.Index, match.Length) : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    // 이스케이프(`\$`)와 대괄호 안(`[.$]`)의 기호는 글자이므로 그대로 둔다
    private static string AdaptToLineEndings(string pattern)
    {
        var builder = new StringBuilder(pattern.Length);
        var isInClass = false;
        for (var index = 0; index < pattern.Length; index++)
        {
            var symbol = pattern[index];
            if (symbol == Escape && index + 1 < pattern.Length)
            {
                builder.Append(symbol).Append(pattern[++index]);
            }
            else if (isInClass)
            {
                isInClass = symbol != ClassClose;
                builder.Append(symbol);
            }
            else if (symbol == ClassOpen)
            {
                isInClass = true;
                builder.Append(symbol);

                // 여는 대괄호 바로 뒤의 `^`와 `]`는 닫는 기호가 아니다(`[^]]`, `[]a]`)
                index = AppendIfNext(builder, pattern, index, ClassNegation);
                index = AppendIfNext(builder, pattern, index, ClassClose);
            }
            else
            {
                _ = symbol switch
                {
                    Dollar => builder.Append(LineEndAnchor),
                    Dot => builder.Append(AnyButLineEnd),
                    _ => builder.Append(symbol),
                };
            }
        }

        return builder.ToString();
    }

    /// <returns>다음 글자가 <paramref name="expected"/>면 붙이고 그 위치를, 아니면 받은 위치를 돌려준다.</returns>
    private static int AppendIfNext(StringBuilder builder, string pattern, int index, char expected)
    {
        if (index + 1 < pattern.Length && pattern[index + 1] == expected)
        {
            builder.Append(expected);
            return index + 1;
        }

        return index;
    }

    /// <returns>식이 잘못됐으면 <c>null</c>.</returns>
    private static Regex? BuildRegex(string pattern, SearchOptions options)
    {
        // Multiline: `^`·`$`가 줄마다 맞는다. 문화권 규칙은 쓰지 않는다(글자 그대로 찾기와 같게)
        var regexOptions = RegexOptions.CultureInvariant | RegexOptions.Multiline | (options.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase);
        var body = options.UseRegex ? AdaptToLineEndings(pattern) : Regex.Escape(pattern);
        try
        {
            if (!options.WholeWord)
            {
                return new Regex(body, regexOptions, AppConstants.RegexSearchTimeout);
            }

            // 감싸기 전의 식부터 맞아야 한다 — `a)(b`는 감싸면 맞는 식이 되어 버린다
            if (options.UseRegex)
            {
                _ = new Regex(body, regexOptions, AppConstants.RegexSearchTimeout);
            }

            return new Regex($"{WordStart}(?:{body}){WordEnd}", regexOptions, AppConstants.RegexSearchTimeout);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
