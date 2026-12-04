using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>
/// 코드 블록 언어 고르기 (01 F-39, 02 §17.29). 선택을 <c>«…»</c>, 선택 없는 커서를 <c>¦</c>로 적는다(<see cref="MarkdownFormatterTests"/>와 같다).
/// </summary>
public sealed class CodeLanguageTests
{
    private const char SelectionOpen = '«';
    private const char SelectionClose = '»';
    private const char Caret = '¦';

    [Theory]
    [InlineData("```\n가¦\n```", "```cs\n가¦\n```")]
    [InlineData("```js\n가¦\n```", "```cs\n가¦\n```")]
    [InlineData("```js title\n가¦\n```", "```cs\n가¦\n```")]
    [InlineData("위\n```\n가\n¦나\n```\n아래", "위\n```cs\n가\n¦나\n```\n아래")]
    [InlineData("```\n가\n``¦`", "```cs\n가\n``¦`")]
    [InlineData("```\n«가»\n```", "```cs\n«가»\n```")]
    [InlineData("```\r\n가¦\r\n```", "```cs\r\n가¦\r\n```")]
    public void SetCodeLanguage_InsideBlock_WritesTheNameOnTheOpeningFence(string input, string expected) =>
        Assert.Equal(expected, Run(input, "cs"));

    [Theory]
    [InlineData("```j¦s\n가\n```", "```cs¦\n가\n```")]
    [InlineData("¦```\n가\n```", "```cs¦\n가\n```")]
    public void SetCodeLanguage_CaretOnOpeningFence_MovesToTheEndOfThatLine(string input, string expected) =>
        Assert.Equal(expected, Run(input, "cs"));

    [Theory]
    [InlineData("  ~~~py\n가¦\n  ~~~", "  ~~~cs\n가¦\n  ~~~")]
    [InlineData("````\n```\n가¦\n```\n````", "````cs\n```\n가¦\n```\n````")]
    [InlineData("```\n가¦", "```cs\n가¦")]
    public void SetCodeLanguage_KeepsTheFenceAsWritten(string input, string expected) => Assert.Equal(expected, Run(input, "cs"));

    [Theory]
    [InlineData("```js\n가¦\n```", "```\n가¦\n```")]
    [InlineData("```\n가¦\n```", "```\n가¦\n```")]
    public void SetCodeLanguage_EmptyName_RemovesTheLanguage(string input, string expected) => Assert.Equal(expected, Run(input, string.Empty));

    [Theory]
    [InlineData("위\n¦\n아래", "위\n```cs\n¦\n```\n아래")]
    [InlineData("¦", "```cs\n¦\n```")]
    [InlineData("  ¦", "```cs\n¦\n```")]
    public void SetCodeLanguage_OnBlankLineOutsideBlock_InsertsEmptyBlock(string input, string expected) =>
        Assert.Equal(expected, Run(input, "cs"));

    [Theory]
    [InlineData("«가\n나»", "```cs\n«가\n나»\n```")]
    [InlineData("위\n가«나\n다»라\n아래", "위\n```cs\n«가나\n다라»\n```\n아래")]
    [InlineData("가¦나", "```cs\n«가나»\n```")]
    [InlineData("```\n가\n```\n나¦", "```\n가\n```\n```cs\n«나»\n```")]
    [InlineData("«가\r\n나»\r\n", "```cs\r\n«가\r\n나»\r\n```\r\n")]
    public void SetCodeLanguage_OutsideBlock_WrapsTheLines(string input, string expected) => Assert.Equal(expected, Run(input, "cs"));

    [Fact]
    public void SetCodeLanguage_EmptyDocument_UsesTheGivenLineEnding()
    {
        // Act
        var edit = MarkdownFormatter.SetCodeLanguage(string.Empty, 0, 0, "cs", "\r\n");

        // Assert
        Assert.Equal(new TextEdit(0, 0, "```cs\r\n\r\n```", 7, 0), edit);
    }

    [Theory]
    [InlineData("```cs\n가¦\n```", "cs")]
    [InlineData("```C# title\n가¦\n```", "C#")]
    [InlineData("```\n가¦\n```", "")]
    [InlineData("~~~py\n¦\n~~~", "py")]
    [InlineData("```cs¦\n가\n```", "cs")]
    [InlineData("```cs\n가\n```¦", "cs")]
    [InlineData("```cs\n가¦", "cs")]
    [InlineData("```cs\n가\n```\n¦", null)]
    [InlineData("글¦\n```cs\n가\n```", null)]
    [InlineData("¦", null)]
    [InlineData("``` a`b\n가¦", null)]
    public void GetCodeLanguage_ReadsTheBlockAroundTheCaret(string input, string? expected)
    {
        var (text, start, _) = Parse(input);

        Assert.Equal(expected, MarkdownFormatter.GetCodeLanguage(text, start));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(2, 1)]
    public void SetCodeLanguage_SelectionOutsideText_Throws(int start, int length) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MarkdownFormatter.SetCodeLanguage("가나", start, length, "cs"));

    // 코드 블록 풀기 — 메뉴의 마지막 항목 (2026-11-26 사용자 결정: 코드 버튼은 인라인 전용이라 블록을 푸는 길을 여기에 둔다)
    [Theory]
    [InlineData("```cs\n가¦\n```", "가¦")]
    [InlineData("위\n```\n가\n¦나\n```\n아래", "위\n가\n¦나\n아래")]
    [InlineData("위\r\n```\r\n«가\r\n나»\r\n```\r\n아래", "위\r\n«가\r\n나»\r\n아래")]
    [InlineData("  ~~~py\n가¦\n  ~~~", "가¦")]
    [InlineData("````\n```\n가¦\n```\n````", "```\n가¦\n```")]
    [InlineData("```\n\n¦\n```", "\n¦")]
    public void RemoveCodeBlock_InsideBlock_RemovesBothFenceLines(string input, string expected) => Assert.Equal(expected, Unwrap(input));

    [Theory]
    [InlineData("``¦`cs\n가\n```", "¦가")]
    [InlineData("```\n가\n``¦`", "가¦")]
    [InlineData("«```\n가\n```»", "«가»")]
    [InlineData("```\n¦```", "¦")]
    public void RemoveCodeBlock_SelectionOnFenceLines_MovesIntoTheBody(string input, string expected) =>
        Assert.Equal(expected, Unwrap(input));

    [Theory]
    [InlineData("위\n```cs\n가¦", "위\n가¦")]
    [InlineData("```cs\r\n가¦\r\n나", "가¦\r\n나")]
    [InlineData("```¦", "¦")]
    public void RemoveCodeBlock_UnclosedBlock_RemovesTheOpeningFence(string input, string expected) => Assert.Equal(expected, Unwrap(input));

    [Theory]
    [InlineData("가¦")]
    [InlineData("```\n가\n```\n¦")]
    [InlineData("¦")]
    public void RemoveCodeBlock_OutsideBlock_ReturnsNull(string input)
    {
        var (text, start, length) = Parse(input);

        Assert.Null(MarkdownFormatter.RemoveCodeBlock(text, start, length));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(2, 1)]
    public void RemoveCodeBlock_SelectionOutsideText_Throws(int start, int length) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => MarkdownFormatter.RemoveCodeBlock("가나", start, length));

    [Fact]
    public void LanguageChoices_AreNamesTheViewerCanColor()
    {
        // 목록에서 고른 이름에 색이 입혀지지 않으면 고르는 뜻이 없다. mermaid는 그림으로 바뀐다(01 F-25)
        var uncolored = AppConstants.CodeLanguageChoices
            .Where(name => name != AppConstants.DiagramLanguageName)
            .Where(name => CodeHighlighter.Highlight(name, "x = 1", CancellationToken.None) is null)
            .ToList();

        Assert.Empty(uncolored);
        Assert.Contains(AppConstants.DiagramLanguageName, AppConstants.CodeLanguageChoices);
        Assert.Equal(AppConstants.CodeLanguageChoices.Count, AppConstants.CodeLanguageChoices.Distinct().Count());
    }

    private static string Run(string marked, string language)
    {
        var (text, start, length) = Parse(marked);
        return Mark(text, MarkdownFormatter.SetCodeLanguage(text, start, length, language));
    }

    private static string Unwrap(string marked)
    {
        var (text, start, length) = Parse(marked);
        var edit = MarkdownFormatter.RemoveCodeBlock(text, start, length);
        Assert.NotNull(edit);
        return Mark(text, edit);
    }

    private static string Mark(string text, TextEdit edit)
    {
        var result = text.Remove(edit.Start, edit.Length).Insert(edit.Start, edit.Text);
        return edit.SelectionLength == 0
            ? result.Insert(edit.SelectionStart, Caret.ToString())
            : result.Insert(edit.SelectionStart + edit.SelectionLength, SelectionClose.ToString())
                .Insert(edit.SelectionStart, SelectionOpen.ToString());
    }

    private static (string Text, int Start, int Length) Parse(string marked)
    {
        var caret = marked.IndexOf(Caret);
        if (caret >= 0)
        {
            return (marked.Remove(caret, 1), caret, 0);
        }

        var open = marked.IndexOf(SelectionOpen);
        var close = marked.IndexOf(SelectionClose);
        return (marked.Remove(close, 1).Remove(open, 1), open, close - open - 1);
    }
}
