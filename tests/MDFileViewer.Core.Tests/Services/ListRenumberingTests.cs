using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>
/// 번호 목록 번호 다시 매기기 (01 F-42, 02 §17.32). 커서를 <c>¦</c>로 적어 앞뒤의 글과 커서를 한 줄로 비교한다.
/// </summary>
public sealed class ListRenumberingTests
{
    private const char Caret = '¦';

    [Theory]
    [InlineData("1. a\n1. b¦\n1. c", "1. a\n2. b¦\n3. c")]
    [InlineData("1. a¦\n5. b\n2. c", "1. a¦\n2. b\n3. c")]
    [InlineData("1) a\n5) b¦", "1) a\n2) b¦")]
    public void RenumberList_NumbersSiblingsInOrder(string before, string expected) => Assert.Equal(expected, Renumber(before));

    [Fact]
    public void RenumberList_KeepsTheFirstNumber()
    {
        // Markdown은 첫 번호에서 목록을 시작한다 — 3부터 시작한 목록을 1로 되돌리지 않는다
        Assert.Equal("3. a¦\n4. b\n5. c", Renumber("3. a¦\n7. b\n7. c"));
    }

    [Fact]
    public void RenumberList_LeavesTheFirstItemAsWritten()
    {
        // 리뷰(2026-11-26): 앞에 0을 붙인 첫 번호(`01.`)를 고쳐 쓰지 않는다
        Assert.Equal("01. a\n2. b¦", Renumber("01. a\n05. b¦"));
        Assert.Null(Renumber("01. a¦\n2. b"));
    }

    // 01 F-42 보완(2026-12-14): 모두 같은 번호로 적은 목록은 그 번호를 잇고 아래 번호도 매기지 않는다. 항목이 하나면 차례대로 잇는다
    [Theory]
    [InlineData("1. a¦\n1. b\n1. c", "1. a\n1. ¦\n1. b\n1. c")]
    [InlineData("1. a\n1. b¦", "1. a\n1. b\n1. ¦")]
    [InlineData("  1) a\n  1) b¦", "  1) a\n  1) b\n  1) ¦")]
    [InlineData("1. a¦", "1. a\n2. ¦")]
    [InlineData("1. a\n1. b\n2. c¦", "1. a\n1. b\n2. c\n3. ¦")]
    public void OnEnter_InListNumberedAllTheSame_KeepsTheNumber(string before, string expected) => Assert.Equal(expected, PressEnter(before, "\n"));

    [Theory]
    [InlineData("```\n1. a¦\n3. b\n```")]
    [InlineData("> ```\n> 1. a¦\n> 3. b\n> ```")]
    public void RenumberList_InsideCodeBlock_ReturnsNull(string before) => Assert.Null(Renumber(before));

    [Fact]
    public void FromChange_DoesNotSplitSurrogatePairs()
    {
        // Arrange — 두 그림 글자는 앞쪽 절반(D83D)이 같다
        const string before = "a😀b";
        const string after = "a😁b";

        // Act
        var edit = Core.Models.TextEdit.FromChange(before, after, selectionStart: 0);

        // Assert
        Assert.Equal(new Core.Models.TextEdit(1, 2, "😁", 0, 0), edit);
    }

    [Theory]
    [InlineData("1. a\n   - x\n   1. y\n5. b¦", "1. a\n   - x\n   1. y\n2. b¦")]
    [InlineData("1. a\n\n   이어진 문단\n\n4. b¦", "1. a\n\n   이어진 문단\n\n2. b¦")]
    [InlineData("1. a\n\n4. b¦", "1. a\n\n2. b¦")]
    public void RenumberList_SkipsNestedAndBlankLines(string before, string expected) => Assert.Equal(expected, Renumber(before));

    [Theory]
    [InlineData("1. a\n글\n5. b¦\n9. c", "1. a\n글\n5. b¦\n6. c")]
    [InlineData("- x\n5. b¦\n9. c\n- y\n1. z", "- x\n5. b¦\n6. c\n- y\n1. z")]
    [InlineData("  1. a\n  9. b¦\n7. c", "  1. a\n  2. b¦\n7. c")]
    [InlineData("1. a\n   3. x¦\n   9. y\n8. b", "1. a\n   3. x¦\n   4. y\n8. b")]
    [InlineData("1) a\n5. b¦\n9. c", "1) a\n5. b¦\n6. c")]
    public void RenumberList_StopsWhereTheListEnds(string before, string expected) => Assert.Equal(expected, Renumber(before));

    [Theory]
    [InlineData("9. a\n9. b¦", "9. a\n10. b¦")]
    [InlineData("9. a\n9¦. b", "9. a\n10¦. b")]
    [InlineData("1. a\n10. b¦", "1. a\n2. b¦")]
    [InlineData("1. a\n10. b\n¦", null)]
    public void RenumberList_KeepsTheCaretInItsPlace(string before, string? expected) => Assert.Equal(expected, Renumber(before));

    [Fact]
    public void RenumberList_WithCarriageReturnLineFeed_KeepsLineEndings()
    {
        Assert.Equal("1. a\r\n2. b¦\r\n3. c\r\n", Renumber("1. a\r\n5. b¦\r\n5. c\r\n"));
    }

    [Theory]
    [InlineData("1. a\n2. b¦\n3. c")]
    [InlineData("보통 글¦")]
    [InlineData("- a¦\n- b")]
    [InlineData("1. a\n   글¦\n5. b")]
    [InlineData("¦")]
    [InlineData("5. a¦")]
    public void RenumberList_NothingToChangeOrNotOnANumberedItem_ReturnsNull(string before) => Assert.Null(Renumber(before));

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void RenumberList_CaretOutsideText_Throws(int caret) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ListRenumbering.RenumberList("1. a", caret));

    [Theory]
    [InlineData("1. a¦\n2. b\n3. c", "1. a\n2. ¦\n3. b\n4. c")]
    [InlineData("1. 앞¦뒤\n2. b", "1. 앞\n2. ¦뒤\n3. b")]
    [InlineData("1. a¦\n\n2. b", "1. a\n2. ¦\n\n3. b")]
    [InlineData("1. a\n2. b¦\n3. c\n글\n3. d", "1. a\n2. b\n3. ¦\n4. c\n글\n3. d")]
    [InlineData("1. a¦\n   1. x\n2. b", "1. a\n2. ¦\n   1. x\n3. b")]
    [InlineData("1. a¦\n- x\n2. b", "1. a\n2. ¦\n- x\n2. b")]
    public void OnEnter_InNumberedList_RenumbersTheItemsBelow(string before, string expected) => Assert.Equal(expected, PressEnter(before, "\n"));

    [Fact]
    public void OnEnter_InNumberedList_WithCarriageReturnLineFeed()
    {
        Assert.Equal("1. a\r\n2. ¦\r\n3. b\r\n", PressEnter("1. a¦\r\n2. b\r\n", "\r\n"));
    }

    [Fact]
    public void OnEnter_InNumberedList_LeavesItemsAboveAlone()
    {
        // 위쪽은 사용자가 적은 대로 둔다 — 새 항목 아래만 이어 매긴다
        Assert.Equal("7. a\n7. b\n8. ¦\n9. c", PressEnter("7. a\n7. b¦\n8. c", "\n"));
    }

    private static string? Renumber(string marked)
    {
        var (text, caret) = Parse(marked);
        return ListRenumbering.RenumberList(text, caret) is { } edit ? Apply(text, edit) : null;
    }

    private static string PressEnter(string marked, string newLine)
    {
        var (text, caret) = Parse(marked);
        var edit = ListContinuation.OnEnter(text, caret, newLine);
        Assert.NotNull(edit);
        return Apply(text, edit);
    }

    private static (string Text, int Caret) Parse(string marked)
    {
        var caret = marked.IndexOf(Caret, StringComparison.Ordinal);
        Assert.True(caret >= 0, "커서 표시가 없습니다.");
        return (marked.Remove(caret, 1), caret);
    }

    private static string Apply(string text, Core.Models.TextEdit edit)
    {
        Assert.Equal(0, edit.SelectionLength);
        var result = text.Remove(edit.Start, edit.Length).Insert(edit.Start, edit.Text);
        return result.Insert(edit.SelectionStart, Caret.ToString());
    }
}
