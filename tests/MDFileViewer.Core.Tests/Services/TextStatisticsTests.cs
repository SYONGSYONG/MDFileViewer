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
