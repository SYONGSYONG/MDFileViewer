using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

public sealed class RecoveryMessagesTests
{
    [Fact]
    public void Question_ListsFileNames()
    {
        // Act
        var message = RecoveryMessages.Question(["README.md", "guide.md"]);

        // Assert — 03 §10.2
        Assert.Equal(
            string.Join('\n', "지난번에 저장하지 않은 편집 내용이 2개 남아 있습니다.", string.Empty, "README.md, guide.md", string.Empty, "되살릴까요?"),
            message);
    }

    [Fact]
    public void Question_ManyFiles_ShortensRest()
    {
        // Act
        var message = RecoveryMessages.Question(["1.md", "2.md", "3.md", "4.md", "5.md", "6.md", "7.md"]);

        // Assert
        Assert.Contains("7개", message, StringComparison.Ordinal);
        Assert.Contains("1.md, 2.md, 3.md, 4.md, 5.md …외 2개", message, StringComparison.Ordinal);
        Assert.DoesNotContain("6.md", message, StringComparison.Ordinal);
    }
}
