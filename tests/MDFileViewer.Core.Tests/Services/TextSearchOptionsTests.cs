using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>편집기 찾기의 단어 단위·정규식 옵션 (01 F-41, 02 §17.31).</summary>
public sealed class TextSearchOptionsTests
{
    private static readonly SearchOptions WholeWord = new(MatchCase: false, WholeWord: true);
    private static readonly SearchOptions Regex = new(MatchCase: false, UseRegex: true);

    // 되돌아가며 찾는 수가 글 길이에 따라 폭발하는 식 — .NET이 최적화로 피하지 못해 시간 제한(0.5초)에 걸린다(2026-12-05 확인)
    private const string CatastrophicPattern = "(a+)+$";
    private static readonly string CatastrophicText = new string('a', 40) + "!";

    [Fact]
    public void FindAll_RegexTimesOut_SaysSo()
    {
        // Act
        var matches = TextSearch.FindAll(CatastrophicText, CatastrophicPattern, Regex, out var timedOut);

        // Assert — "찾은 곳 없음"과 구분한다(리뷰 2026-12-05)
        Assert.True(timedOut);
        Assert.Empty(matches);
    }

    [Fact]
    public void FindAll_RegexInTime_IsNotTimedOut()
    {
        Assert.Equal([new TextMatch(0, 2)], TextSearch.FindAll("ab", "a.", Regex, out var timedOut));
        Assert.False(timedOut);
    }

    [Fact]
    public void TryGetReplacements_ExpansionTimesOut_ReturnsNull()
    {
        // Arrange — 모두 바꾸기가 일부만 바꾸고 "모두 바꿨다"고 하지 않게, 하나라도 시간 초과면 아무것도 돌려주지 않는다
        var matches = new[] { new TextMatch(0, 40) };

        // Act
        var replacements = TextSearch.TryGetReplacements(CatastrophicText, matches, CatastrophicPattern, "$1", Regex);

        // Assert
        Assert.Null(replacements);
    }

    [Fact]
    public void TryGetReplacements_InTime_FillsGroups()
    {
        // Arrange
        const string text = "2026-11 2025-01";
        var matches = TextSearch.FindAll(text, @"(\d+)-(\d+)", Regex);

        // Act & Assert
        Assert.Equal(["11/2026", "01/2025"], TextSearch.TryGetReplacements(text, matches, @"(\d+)-(\d+)", "$2/$1", Regex));
    }

    [Fact]
    public void FindAll_WholeWord_SkipsWordsThatOnlyContainThePattern()
    {
        // Arrange — `concat` 안의 cat, `cat_1`의 cat은 낱말이 아니다
        const string text = "cat concat cat_1 Cat";

        // Act
        var matches = TextSearch.FindAll(text, "cat", WholeWord);

        // Assert
        Assert.Equal([new TextMatch(0, 3), new TextMatch(17, 3)], matches);
    }

    [Fact]
    public void FindAll_WholeWord_TreatsHangulAsWordCharacters()
    {
        // 조사가 붙은 말(`단어를`)은 다른 낱말로 본다 — 01 F-41 알려진 한계
        Assert.Equal([new TextMatch(0, 2)], TextSearch.FindAll("단어 단어를", "단어", WholeWord));
    }

    [Fact]
    public void FindAll_WholeWord_PatternWithSymbols_IsTakenLiterally()
    {
        Assert.Equal([new TextMatch(0, 3)], TextSearch.FindAll("c++ c++x", "c++", WholeWord));
    }

    [Fact]
    public void FindAll_Regex_ReturnsEachMatchWithItsOwnLength()
    {
        Assert.Equal(
            [new TextMatch(1, 1), new TextMatch(4, 2), new TextMatch(8, 3)],
            TextSearch.FindAll("a1 b22 c333", @"\d+", Regex));
    }

    [Fact]
    public void FindAll_Regex_SkipsEmptyMatches()
    {
        // 길이 0인 곳은 고를 수도 바꿀 수도 없다
        Assert.Empty(TextSearch.FindAll("abc", "x*", Regex));
    }

    [Fact]
    public void FindAll_Regex_CaretAnchorsMatchEveryLine()
    {
        Assert.Equal([new TextMatch(0, 1), new TextMatch(4, 1)], TextSearch.FindAll("가\n나\n가", "^가", Regex));
    }

    [Fact]
    public void FindAll_Regex_DollarMatchesBeforeCarriageReturnLineFeed()
    {
        // 리뷰(2026-11-26): .NET의 `$`는 `\n` 앞에서만 맞아 CRLF 문서에서 줄 끝의 글을 찾지 못했다
        Assert.Equal([new TextMatch(0, 3), new TextMatch(9, 3)], TextSearch.FindAll("foo\r\nbar foo", "foo$", Regex));
    }

    [Fact]
    public void FindAll_Regex_DotDoesNotSwallowCarriageReturn()
    {
        // `.+`가 `\r`까지 잡으면 바꾼 뒤 `\n`만 남아 문서의 줄 끝이 섞인다
        Assert.Equal([new TextMatch(0, 1), new TextMatch(3, 1)], TextSearch.FindAll("a\r\nb", ".+", Regex));
    }

    [Theory]
    [InlineData(@"a\.b\$", "a.b$ axb", 0, 4)]
    [InlineData("a[.$]b", "axb a$b", 4, 3)]
    [InlineData(@"[]$.]+", "ab ].$ cd", 3, 3)]
    [InlineData(@"\\.", @"a\b", 1, 2)]
    public void FindAll_Regex_EscapedOrBracketedDotAndDollarStayLiteral(string pattern, string text, int start, int length)
    {
        Assert.Equal([new TextMatch(start, length)], TextSearch.FindAll(text, pattern, Regex));
    }

    [Fact]
    public void IsValidPattern_WholeWordDoesNotHideAnUnbalancedPattern()
    {
        // `a)(b`는 단어 경계로 감싸면 맞는 식이 된다 — 감싸기 전의 식으로 가린다
        Assert.False(TextSearch.IsValidPattern("a)(b", new SearchOptions(MatchCase: false, WholeWord: true, UseRegex: true)));
    }

    [Fact]
    public void GetReplacements_Regex_ExpandsEachMatchSeparately()
    {
        // Arrange
        const string text = "1-2 3-4";
        var matches = TextSearch.FindAll(text, @"(\d)-(\d)", Regex);

        // Act
        var replacements = TextSearch.GetReplacements(text, matches, @"(\d)-(\d)", "$2$1", Regex);

        // Assert
        Assert.Equal(["21", "43"], replacements);
    }

    [Fact]
    public void GetReplacement_Regex_RangeThatIsNotAMatch_KeepsTheOriginalText()
    {
        // 다시 맞춰 보지 못한 곳에 `$1`을 글자로 넣지 않는다
        Assert.Equal("ab", TextSearch.GetReplacement("ab 12", new TextMatch(0, 2), @"(\d+)", "$1!", Regex));
    }

    [Fact]
    public void FindAll_Regex_HonorsMatchCase()
    {
        Assert.Equal([new TextMatch(2, 1)], TextSearch.FindAll("A a", "a", new SearchOptions(MatchCase: true, UseRegex: true)));
    }

    [Fact]
    public void FindAll_Regex_StopsAtMaxCount()
    {
        Assert.Equal(2, TextSearch.FindAll("a a a a", "a", Regex, maxCount: 2).Count);
    }

    [Fact]
    public void FindAll_PlainOptions_SameAsMatchCaseOverload()
    {
        Assert.Equal(TextSearch.FindAll("Ab ab", "ab", matchCase: true), TextSearch.FindAll("Ab ab", "ab", new SearchOptions(MatchCase: true)));
    }

    [Theory]
    [InlineData("(")]
    [InlineData("[a-")]
    [InlineData(@"\")]
    public void InvalidRegex_IsReportedAndFindsNothing(string pattern)
    {
        Assert.False(TextSearch.IsValidPattern(pattern, Regex));
        Assert.Empty(TextSearch.FindAll("( [a- \\", pattern, Regex));
        Assert.Null(TextSearch.FindNext("( [a- \\", pattern, 0, Regex));
        Assert.Null(TextSearch.FindPrevious("( [a- \\", pattern, 0, Regex));
        Assert.False(TextSearch.IsMatch("(", 0, 1, pattern, Regex));
    }

    [Fact]
    public void IsValidPattern_PlainText_IsAlwaysValid()
    {
        Assert.True(TextSearch.IsValidPattern("(", new SearchOptions(MatchCase: false)));
        Assert.True(TextSearch.IsValidPattern("(", WholeWord));
        Assert.True(TextSearch.IsValidPattern(@"\d+", Regex));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 3)]
    [InlineData(3, 3)]
    [InlineData(4, 0)]
    public void FindNext_Regex_StartsAtOffsetAndWrapsAround(int from, int expectedStart)
    {
        Assert.Equal(new TextMatch(expectedStart, 2), TextSearch.FindNext("ab ab", "a.", from, Regex));
    }

    [Theory]
    [InlineData(5, 3)]
    [InlineData(3, 0)]
    [InlineData(2, 0)]
    [InlineData(0, 3)]
    public void FindPrevious_Regex_EndsBeforeOffsetAndWrapsAround(int before, int expectedStart)
    {
        Assert.Equal(new TextMatch(expectedStart, 2), TextSearch.FindPrevious("ab ab", "a.", before, Regex));
    }

    [Fact]
    public void FindNext_WholeWord_SkipsPartialWords()
    {
        Assert.Equal(new TextMatch(7, 3), TextSearch.FindNext("concat cat", "cat", 0, WholeWord));
    }

    [Theory]
    [InlineData(2, 3, true)]
    [InlineData(2, 2, false)]
    [InlineData(0, 1, false)]
    public void IsMatch_Regex_OnlyWhenSelectionIsExactlyTheMatch(int start, int length, bool expected)
    {
        Assert.Equal(expected, TextSearch.IsMatch("x 123 y", start, length, @"\d+", Regex));
    }

    [Fact]
    public void IsMatch_WholeWord_RejectsPartOfALongerWord()
    {
        Assert.False(TextSearch.IsMatch("concat", 3, 3, "cat", WholeWord));
        Assert.True(TextSearch.IsMatch("a cat", 2, 3, "cat", WholeWord));
    }

    [Fact]
    public void GetReplacement_Regex_ExpandsGroupReferences()
    {
        // Arrange
        const string text = "날짜 2026-11 끝";
        var match = new TextMatch(3, 7);

        // Act
        var replacement = TextSearch.GetReplacement(text, match, @"(\d+)-(\d+)", "$2/$1", Regex);

        // Assert
        Assert.Equal("11/2026", replacement);
    }

    [Fact]
    public void GetReplacement_PlainOrWholeWord_UsesTheTextAsIs()
    {
        Assert.Equal("$1", TextSearch.GetReplacement("cat", new TextMatch(0, 3), "cat", "$1", WholeWord));
        Assert.Equal("$1", TextSearch.GetReplacement("cat", new TextMatch(0, 3), "cat", "$1", new SearchOptions(MatchCase: true)));
    }
}
