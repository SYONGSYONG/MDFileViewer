using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>탭을 오갈 때 보던 곳의 주고받기 (01 F-54, 02 §17.36).</summary>
public sealed class ViewerScrollPositionTests
{
    [Fact]
    public void TryParse_ReadsLineOffsetAndRatio()
    {
        // Act
        var position = ViewerScrollPosition.TryParse("42\n18.5\n0.37");

        // Assert
        Assert.Equal(new ViewerScrollPosition(42, 18.5, 0.37), position);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("42\n18")]
    [InlineData("a\n1\n0.5")]
    [InlineData("-3\n1\n0.5")]
    [InlineData("3\nNaN\n0.5")]
    [InlineData("3\n1\nInfinity")]
    [InlineData("3\n1\n0.5\n9")]
    public void TryParse_MalformedAnswer_ReturnsNull(string? answer)
    {
        // Act & Assert — 뷰어 스크립트가 없거나 본문이 흉내 낸 값이면 되돌리지 않는다
        Assert.Null(ViewerScrollPosition.TryParse(answer));
    }

    [Fact]
    public void TryParse_ClampsOutOfRangeValues()
    {
        // Act
        var position = ViewerScrollPosition.TryParse("7\n-4\n1.6");

        // Assert
        Assert.Equal(new ViewerScrollPosition(7, 0, 1), position);
    }

    [Fact]
    public void RestoreScrollPosition_WritesInvariantNumbers()
    {
        // Arrange — 소수점이 쉼표인 문화권에서도 스크립트 인수가 갈라지지 않아야 한다
        var previous = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
        try
        {
            // Act
            var script = ViewerScriptBuilder.RestoreScrollPosition(new ViewerScrollPosition(12, 33.24, 0.5));

            // Assert
            Assert.Equal("if(window.mdfv){window.mdfv.restoreScrollPosition(12,33.2,0.5);}", script);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ScrollPosition_AsksViewerScriptOrEmpty()
    {
        // Assert
        Assert.Equal("(window.mdfv?window.mdfv.scrollPosition():\"\")", ViewerScriptBuilder.ScrollPosition);
    }
}
