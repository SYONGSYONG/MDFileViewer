using System.Globalization;
using System.Text;
using Markdig.Syntax;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 문서의 글자 수와 읽는 시간 어림 (01 F-49, 02 §17.34). 글자는 그렸을 때 보이는 글자(Markdown 기호·front matter 제외)에서 공백을 뺀 것이다.
/// </summary>
public sealed record TextStatistics(int Characters, int ReadingMinutes)
{
    /// <summary>문서를 센다. 문서를 한 번 더 해석하므로 UI 스레드 밖에서 부른다.</summary>
    public static TextStatistics Measure(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        return FromPlainText(MarkdownRenderer.ToPlainText(markdown));
    }

    /// <summary>표시하며 이미 해석한 문서를 센다 — 다시 해석하지 않는다. UI 스레드 밖에서 부른다.</summary>
    internal static TextStatistics MeasureParsed(MarkdownDocument document) => FromPlainText(MarkdownRenderer.ToPlainText(document));

    private static TextStatistics FromPlainText(string plainText)
    {
        var characters = CountVisible(plainText);
        var minutes = (characters + AppConstants.ReadingCharactersPerMinute - 1) / AppConstants.ReadingCharactersPerMinute;
        return new TextStatistics(characters, minutes);
    }

    /// <summary>상태 표시줄 글자. 예: <c>글자 1,234자 · 약 3분</c>, 1분이 안 되면 <c>… · 1분 미만</c>.</summary>
    public string Format()
    {
        var count = Characters.ToString("N0", CultureInfo.InvariantCulture);
        return Characters < AppConstants.ReadingCharactersPerMinute
            ? string.Format(CultureInfo.InvariantCulture, UiText.StatisticsUnderMinuteFormat, count)
            : string.Format(CultureInfo.InvariantCulture, UiText.StatisticsFormat, count, ReadingMinutes);
    }

    // 이모지처럼 UTF-16 두 단위로 된 글자도 한 글자로 센다
    private static int CountVisible(string text)
    {
        var count = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsWhiteSpace(rune))
            {
                count++;
            }
        }

        return count;
    }
}
