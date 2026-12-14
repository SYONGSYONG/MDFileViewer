using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>옮긴 뒤 링크 고치기 (01 F-55, 02 §17.37).</summary>
public sealed class LinkRewriterTests
{
    // 경로 계산은 운영체제의 것을 쓴다 — 어느 곳에서 돌려도 같은 모양의 경로로 확인한다
    private static readonly string Docs = OperatingSystem.IsWindows() ? @"C:\Docs" : "/docs";

    private static string At(params string[] parts) => Path.Combine([Docs, .. parts]);

    [Theory]
    [InlineData("[안내](guide.md)", "[안내](Other/guide.md)")]
    [InlineData("[안내](guide.md#시작)", "[안내](Other/guide.md#시작)")]
    [InlineData("[안내](./guide.md \"제목\")", "[안내](./Other/guide.md \"제목\")")]
    [InlineData("![그림](guide.md)", "![그림](Other/guide.md)")]
    [InlineData("[g][안내]\r\n\r\n[안내]: guide.md", "[g][안내]\r\n\r\n[안내]: Other/guide.md")]
    [InlineData("> - [안내](guide.md) 와 [또](guide.md)", "> - [안내](Other/guide.md) 와 [또](Other/guide.md)")]
    [InlineData("| 가 |\r\n|---|\r\n| [안내](guide.md) |", "| 가 |\r\n|---|\r\n| [안내](Other/guide.md) |")]
    public void MovedTarget_LinksPointToTheNewPath(string markdown, string expected)
    {
        // Act
        var fixes = LinkRewriter.FindFixes(markdown, At("readme.md"), At("readme.md"), At("guide.md"), At("Other", "guide.md"));

        // Assert
        Assert.Equal(expected, LinkRewriter.Apply(markdown, fixes));
    }

    [Theory]
    [InlineData("[밖](https://example.com/guide.md)")]
    [InlineData("[앵커](#guide)")]
    [InlineData("[뿌리](/guide.md)")]
    [InlineData("[메일](mailto:a@example.com)")]
    [InlineData("`[안내](guide.md)`")]
    [InlineData("```\n[안내](guide.md)\n```")]
    [InlineData("    [안내](guide.md)")]
    [InlineData("<a href=\"guide.md\">안내</a>")]
    [InlineData("[다른 문서](readme.md)")]
    public void UnrelatedOrUnsupported_IsLeftAlone(string markdown)
    {
        // Act
        var fixes = LinkRewriter.FindFixes(markdown, At("readme.md"), At("readme.md"), At("guide.md"), At("Other", "guide.md"));

        // Assert
        Assert.Empty(fixes);
    }

    [Theory]
    [InlineData("[메모](Sub/note.md)", "[메모](../Sub/note.md)")]
    [InlineData("![그림](img/a.png)", "![그림](../img/a.png)")]
    [InlineData("[자신](guide.md#끝)", "[자신](guide.md#끝)")]
    [InlineData("[읽기](readme.md)", "[읽기](../readme.md)")]
    public void MovedDocument_ItsOwnLinksPointFromTheNewPlace(string markdown, string expected)
    {
        // Act — guide.md 자신이 Other로 옮겨졌다
        var fixes = LinkRewriter.FindFixes(markdown, At("guide.md"), At("Other", "guide.md"), At("guide.md"), At("Other", "guide.md"));

        // Assert
        Assert.Equal(expected, LinkRewriter.Apply(markdown, fixes));
    }

    [Theory]
    [InlineData("[폴더](Sub/)", "[폴더](Notes/)")]
    [InlineData("![그림](Sub/img/a.png)", "![그림](Notes/img/a.png)")]
    [InlineData("[메모](./Sub/note.md)", "[메모](./Notes/note.md)")]
    public void RenamedFolder_LinksIntoItFollow(string markdown, string expected)
    {
        // Act
        var fixes = LinkRewriter.FindFixes(markdown, At("readme.md"), At("readme.md"), At("Sub"), At("Notes"));

        // Assert
        Assert.Equal(expected, LinkRewriter.Apply(markdown, fixes));
    }

    [Fact]
    public void DocumentInsideRenamedFolder_LinksOutStayTheSame()
    {
        // Arrange — 폴더 이름만 바뀌어 깊이가 같다
        const string markdown = "[안내](../guide.md) [옆](other.md)";

        // Act
        var fixes = LinkRewriter.FindFixes(markdown, At("Sub", "note.md"), At("Notes", "note.md"), At("Sub"), At("Notes"));

        // Assert
        Assert.Empty(fixes);
    }

    [Theory]
    [InlineData("[안내](<guide.md>)", "새 안내.md", "[안내](<새 안내.md>)")]
    [InlineData("[안내](guide.md)", "새 안내.md", "[안내](<새 안내.md>)")]
    [InlineData("[안내](my%20guide.md)", "새 안내.md", "[안내](새%20안내.md)")]
    [InlineData("[안내](guide.md)", "안내(2).md", "[안내](<안내(2).md>)")]
    [InlineData("[안내](guide.md)", "100%.md", "[안내](100%25.md)")]
    public void NewName_IsWrittenSoMarkdownReadsItBack(string markdown, string newName, string expected)
    {
        // Arrange
        var oldName = markdown.Contains("my%20", StringComparison.Ordinal) ? "my guide.md" : "guide.md";

        // Act
        var fixes = LinkRewriter.FindFixes(markdown, At("readme.md"), At("readme.md"), At(oldName), At(newName));

        // Assert
        Assert.Equal(expected, LinkRewriter.Apply(markdown, fixes));
    }

    [Fact]
    public void CaseOnlyRename_IsFixed()
    {
        // Act
        var fixes = LinkRewriter.FindFixes("[안내](guide.md)", At("readme.md"), At("readme.md"), At("guide.md"), At("Guide.md"));

        // Assert
        Assert.Equal("Guide.md", Assert.Single(fixes).Url);
    }

    [Fact]
    public void NoLinks_ReturnsNothing()
    {
        // Act
        var fixes = LinkRewriter.FindFixes("# 제목\n\n본문", At("readme.md"), At("readme.md"), At("guide.md"), At("Other", "guide.md"));

        // Assert
        Assert.Empty(fixes);
    }
}
