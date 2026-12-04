using MDFileViewer.Core.Services;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>
/// 폴더 관리·옮기기·탭 순서의 순수 규칙 (01 F-43·F-44·F-45, 02 §17.33) — 폴더 이름, 경로가 폴더 아래인지, 즐겨찾기 따라가기, 탭 끌기.
/// </summary>
public sealed class FolderManagementRulesTests
{
    [Theory]
    [InlineData("자료", "자료")]
    [InlineData("  자료  ", "자료")]
    [InlineData("v1.2", "v1.2")]
    [InlineData(".github", ".github")]
    [InlineData("notes.md", "notes.md")]
    [InlineData("CONSOLE", "CONSOLE")]
    public void TryNormalizeFolder_AcceptsUsableNames(string input, string expected)
    {
        // Act
        var name = FileNameRules.TryNormalizeFolder(input, out var error);

        // Assert — 폴더에는 확장자를 붙이지 않는다
        Assert.Equal(expected, name);
        Assert.Null(error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void TryNormalizeFolder_Empty_IsRejected(string? input)
    {
        Assert.Null(FileNameRules.TryNormalizeFolder(input, out var error));
        Assert.Equal(UiText.FileNameEmpty, error);
    }

    [Theory]
    [InlineData(@"a\b")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    [InlineData("a?")]
    public void TryNormalizeFolder_InvalidCharacters_AreRejected(string input)
    {
        Assert.Null(FileNameRules.TryNormalizeFolder(input, out var error));
        Assert.Equal(UiText.FileNameInvalidCharacters, error);
    }

    [Theory]
    [InlineData("끝.")]
    [InlineData("..")]
    [InlineData(".")]
    public void TryNormalizeFolder_EndingWithDot_IsRejected(string input)
    {
        // Windows가 끝의 점을 조용히 떼어 내 적은 것과 다른 이름이 된다
        Assert.Null(FileNameRules.TryNormalizeFolder(input, out var error));
        Assert.Equal(UiText.FolderNameEndsWithDot, error);
    }

    [Theory]
    [InlineData("CON")]
    [InlineData("nul")]
    [InlineData("COM1.old")]
    public void TryNormalizeFolder_DeviceNames_AreRejected(string input)
    {
        Assert.Null(FileNameRules.TryNormalizeFolder(input, out var error));
        Assert.Equal(UiText.FileNameReserved, error);
    }

    [Fact]
    public void TryNormalizeFolder_TooLong_IsRejected()
    {
        Assert.NotNull(FileNameRules.TryNormalizeFolder(new string('a', AppConstants.MaxFileNameLength), out _));
        Assert.Null(FileNameRules.TryNormalizeFolder(new string('a', AppConstants.MaxFileNameLength + 1), out var error));
        Assert.Equal(UiText.FileNameTooLong, error);
    }

    [Theory]
    [InlineData(@"C:\Docs\Sub\a.md", @"C:\Docs\Sub", true)]
    [InlineData(@"C:\Docs\Sub", @"C:\Docs\Sub", true)]
    [InlineData(@"c:\docs\sub\deep\a.md", @"C:\Docs\Sub", true)]
    [InlineData(@"C:\Docs\Sub\a.md", @"C:\Docs\Sub\", true)]
    [InlineData(@"C:\Docs\Subway\a.md", @"C:\Docs\Sub", false)]
    [InlineData(@"C:\Docs\a.md", @"C:\Docs\Sub", false)]
    [InlineData(@"C:\Docs\a.md", @"C:\", true)]
    [InlineData(@"D:\Docs\a.md", @"C:\", false)]
    public void IsInside_ComparesWholeSegmentsIgnoringCase(string path, string folder, bool expected) =>
        Assert.Equal(expected, PathScope.IsInside(path, folder));

    [Theory]
    [InlineData(@"C:\Docs\Sub\a.md", @"C:\Docs\Sub", @"C:\Docs\Notes", @"C:\Docs\Notes\a.md")]
    [InlineData(@"C:\Docs\Sub", @"C:\Docs\Sub", @"D:\Moved\Sub", @"D:\Moved\Sub")]
    [InlineData(@"c:\docs\sub\Deep\a.md", @"C:\Docs\Sub", @"C:\Other\Sub", @"C:\Other\Sub\Deep\a.md")]
    [InlineData(@"C:\Docs\a.md", @"C:\Docs\a.md", @"C:\Other\a.md", @"C:\Other\a.md")]
    public void Rebase_SwapsTheFolderPartAndKeepsTheRest(string path, string oldFolder, string newFolder, string expected) =>
        Assert.Equal(expected, PathScope.Rebase(path, oldFolder, newFolder));

    [Fact]
    public void Favorites_Rebase_FollowsTheFolderAndKeepsTheOrder()
    {
        // Arrange
        var favorites = new FavoritesList([@"C:\A", @"C:\Docs\Sub", @"C:\Docs\Sub\Deep", @"C:\Docs\Subway"]);
        var changes = 0;
        favorites.Changed += (_, _) => changes++;

        // Act
        var changed = favorites.Rebase(@"C:\Docs\Sub", @"C:\Docs\Notes");

        // Assert — 알림은 한 번이다(트리 다시 그리기와 설정 저장이 그만큼 돈다)
        Assert.True(changed);
        Assert.Equal([@"C:\A", @"C:\Docs\Notes", @"C:\Docs\Notes\Deep", @"C:\Docs\Subway"], favorites.Paths);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Favorites_Rebase_NothingUnderTheFolder_DoesNotNotify()
    {
        // Arrange
        var favorites = new FavoritesList([@"C:\A"]);
        var changes = 0;
        favorites.Changed += (_, _) => changes++;

        // Act & Assert
        Assert.False(favorites.Rebase(@"C:\Docs\Sub", @"C:\Docs\Notes"));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Favorites_Rebase_OntoAnExistingFavorite_KeepsOneEntry()
    {
        // Arrange — 옮겨 간 자리가 이미 즐겨찾기다
        var favorites = new FavoritesList([@"C:\Docs\Sub", @"C:\Docs\Notes"]);

        // Act
        favorites.Rebase(@"C:\Docs\Sub", @"C:\Docs\Notes");

        // Assert
        Assert.Equal([@"C:\Docs\Notes"], favorites.Paths);
    }

    [Fact]
    public void Favorites_RemoveUnder_DropsTheFolderAndItsDescendants()
    {
        // Arrange
        var favorites = new FavoritesList([@"C:\A", @"C:\Docs\Sub", @"C:\Docs\Sub\Deep", @"C:\Docs\Subway"]);
        var changes = 0;
        favorites.Changed += (_, _) => changes++;

        // Act
        var changed = favorites.RemoveUnder(@"C:\Docs\Sub");

        // Assert
        Assert.True(changed);
        Assert.Equal([@"C:\A", @"C:\Docs\Subway"], favorites.Paths);
        Assert.Equal(1, changes);
        Assert.False(favorites.RemoveUnder(@"C:\Nowhere"));
    }

    [Theory]
    [InlineData(0, 120, 0)]
    [InlineData(0, 160, 1)]
    [InlineData(0, 260, 2)]
    [InlineData(0, 999, 2)]
    [InlineData(2, 240, 2)]
    [InlineData(2, 140, 1)]
    [InlineData(2, 40, 0)]
    [InlineData(1, 150, 1)]
    [InlineData(1, -50, 0)]
    public void TabDragOrder_MovesPastTheMidpointOfNeighbours(int dragged, double pointerX, int expected)
    {
        // Arrange — 너비 100인 탭 셋
        TabBounds[] tabs = [new(0, 100), new(100, 100), new(200, 100)];

        // Act & Assert
        Assert.Equal(expected, TabDragOrder.TargetIndex(tabs, dragged, pointerX));
    }

    [Fact]
    public void TabDragOrder_AfterSwappingWithAWiderTab_DoesNotSwapBack()
    {
        // Arrange — 좁은 탭(50)을 넓은 탭(200)의 가운데 너머로 끌었다
        TabBounds[] before = [new(0, 50), new(50, 200)];
        const double pointerX = 151;

        // Act
        var target = TabDragOrder.TargetIndex(before, 0, pointerX);
        TabBounds[] after = [new(0, 200), new(200, 50)];

        // Assert — 자리를 바꾼 뒤 같은 포인터 위치에서 되돌아가지 않는다(탭이 떨지 않는다)
        Assert.Equal(1, target);
        Assert.Equal(1, TabDragOrder.TargetIndex(after, 1, pointerX));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void TabDragOrder_DraggedOutOfRange_Throws(int dragged) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => TabDragOrder.TargetIndex([new(0, 10), new(10, 10), new(20, 10)], dragged, 5));

    [Fact]
    public void Tabs_Move_ReordersAndKeepsTheActiveTab()
    {
        // Arrange
        var tabs = new DocumentTabsViewModel();
        var a = tabs.OpenOrGet(@"C:\a.md", isPreview: false);
        tabs.Activate(a);
        var b = tabs.OpenOrGet(@"C:\b.md", isPreview: false);
        tabs.Activate(b);
        var c = tabs.OpenOrGet(@"C:\c.md", isPreview: false);
        tabs.Activate(a);

        // Act
        var moved = tabs.Move(a, 2);

        // Assert
        Assert.True(moved);
        Assert.Equal([b, c, a], tabs.Tabs);
        Assert.Same(a, tabs.ActiveTab);
        Assert.Equal(2, tabs.Snapshot().ActiveIndex);
    }

    [Fact]
    public void Tabs_Move_SamePlaceOrOutOfRange_DoesNothing()
    {
        // Arrange
        var tabs = new DocumentTabsViewModel();
        var a = tabs.OpenOrGet(@"C:\a.md", isPreview: false);
        tabs.Activate(a);
        var b = tabs.OpenOrGet(@"C:\b.md", isPreview: false);
        var other = new DocumentTabsViewModel().OpenOrGet(@"C:\x.md", isPreview: false);

        // Act & Assert
        Assert.False(tabs.Move(a, 0));
        Assert.False(tabs.Move(a, -1));
        Assert.False(tabs.Move(a, 2));
        Assert.False(tabs.Move(other, 0));
        Assert.Equal([a, b], tabs.Tabs);
    }

    [Fact]
    public void Tabs_CanMove_IsFalseAtTheEnds()
    {
        // Arrange
        var tabs = new DocumentTabsViewModel();
        var a = tabs.OpenOrGet(@"C:\a.md", isPreview: false);
        tabs.Activate(a);
        var b = tabs.OpenOrGet(@"C:\b.md", isPreview: false);

        // Act & Assert
        Assert.False(tabs.CanMove(a, -1));
        Assert.True(tabs.CanMove(a, 1));
        Assert.True(tabs.CanMove(b, -1));
        Assert.False(tabs.CanMove(b, 1));
    }
}
