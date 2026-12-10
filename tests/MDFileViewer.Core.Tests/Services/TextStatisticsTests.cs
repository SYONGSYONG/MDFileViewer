using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

public sealed class TextStatisticsTests
{
    [Fact]
    public void Measure_CountsVisibleCharactersWithoutMarkupOrWhitespace()
    {
        // Act — 01 F-49 수용 기준: 제목 기호 `#`와 공백은 세지 않는다
        var statistics = TextStatistics.Measure("# 제목\n\n가나다 abc");

        // Assert
        Assert.Equal(8, statistics.Characters);
    }

    [Fact]
    public void Measure_SkipsMarkupOfEmphasisLinksAndFrontMatter()
    {
        // Arrange
        const string Markdown = "---\ntitle: 안 보임\n---\n\n**굵게** [링크](https://example.com) `코드`\n";

        // Act
        var statistics = TextStatistics.Measure(Markdown);

        // Assert — 보이는 글자 "굵게링크코드"만
        Assert.Equal(6, statistics.Characters);
    }

    [Fact]
    public void Measure_CountsCodeBlockText()
    {
        // Act
        var statistics = TextStatistics.Measure("```\nab cd\n```\n");

        // Assert
        Assert.Equal(4, statistics.Characters);
    }

    [Fact]
    public void Measure_CountsSurrogatePairAsOneCharacter()
    {
        // Act — 이모지 한 개는 UTF-16 두 단위지만 한 글자다
        var statistics = TextStatistics.Measure("가😀");

        // Assert
        Assert.Equal(2, statistics.Characters);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(500, 1)]
    [InlineData(501, 2)]
    [InlineData(1500, 3)]
    public void Measure_RoundsReadingMinutesUp(int characters, int minutes)
    {
        // Act
        var statistics = TextStatistics.Measure(new string('가', characters));

        // Assert
        Assert.Equal(characters, statistics.Characters);
        Assert.Equal(minutes, statistics.ReadingMinutes);
    }

    [Fact]
    public void Measure_Null_Throws()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => TextStatistics.Measure(null!));
    }

    [Theory]
    [InlineData("---\ntitle: 안 보임\n---\n\n# 제목\n\n**굵게** [링크](https://example.com) `코드`\n")]
    [InlineData("| 이름 | 날짜 |\n|---|---|\n| a-b 2026-12-09 | x--y foo-bar-baz |\n")]
    [InlineData("> [!NOTE]\n> 노트 <b>원시 html</b>\n\n- [x] 끝냄[^1]\n\n[^1]: 각주\n")]
    [InlineData("```csharp\nvar x = 1;\n```\n\n```mermaid\ngraph TD\n```\n")]
    public void Measure_DocumentRenderedForDisplay_CountsSameAsText(string markdown)
    {
        // Arrange — 표시가 해석·고친 문서(표 칸 하이픈 span, 줄 번호)를 넘겨받아 다시 해석하지 않는다 (02 §17.34)
        MarkdownRenderer.RenderBody(markdown, withSourceLines: true, out _, out var document);

        // Act
        var fromDocument = TextStatistics.MeasureParsed(document);

        // Assert
        Assert.Equal(TextStatistics.Measure(markdown), fromDocument);
        Assert.Equal(MarkdownRenderer.ToPlainText(markdown), MarkdownRenderer.ToPlainText(document));
    }

    [Theory]
    [InlineData(1234, 3, "글자 1,234자 · 약 3분")]
    [InlineData(8, 1, "글자 8자 · 1분 미만")]
    [InlineData(500, 1, "글자 500자 · 약 1분")]
    [InlineData(0, 0, "글자 0자 · 1분 미만")]
    public void Format_ShowsCountAndReadingTime(int characters, int minutes, string expected)
    {
        // Act
        var text = new TextStatistics(characters, minutes).Format();

        // Assert
        Assert.Equal(expected, text);
    }
}
