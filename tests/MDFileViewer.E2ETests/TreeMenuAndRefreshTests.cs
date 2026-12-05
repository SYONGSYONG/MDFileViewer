using System.Drawing;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using MDFileViewer.Core;

namespace MDFileViewer.E2ETests;

/// <summary>
/// 트리 우클릭 메뉴(01 F-16 즐겨찾기, F-17 새 탭으로 열기)와 자동 새로고침(01 F-18 수용 기준 세 가지) E2E (05 11-3 보강).
/// 즐겨찾기는 세션마다 새 설정 파일에 저장되므로(AppSession.Launch) 사용자 설정을 바꾸지 않는다.
/// </summary>
public sealed class TreeMenuAndRefreshTests : IDisposable
{
    private const string SubfolderName = "하위";
    private const string SubfolderFileName = "sub.md";
    private const string AppearingFileName = "appearing.md";
    private const string ChangedHeading = "바깥에서 고친 제목";

    // F-18 수용 기준의 "몇 초 안에". 자동 새로고침은 마지막 변경 뒤 0.5초 기다린다
    private static readonly TimeSpan RefreshTimeout = TimeSpan.FromSeconds(10);

    private readonly SampleDocuments _samples = new();

    public void Dispose() => _samples.Dispose();

    [Fact]
    public void FolderContextMenu_AddsAndRemovesFavorite()
    {
        // Arrange
        using var session = AppSession.Launch(_samples.FolderPath);
        var tree = session.FindById("FolderTree");

        // Act — 하위 폴더 우클릭 → 즐겨찾기에 추가
        RightClickRow(session, session.FindSelectable(tree, SubfolderName));
        EditorActions.FindMenuItem(session, UiText.AddFavorite).AsMenuItem().Invoke();

        // Assert — 트리 맨 위 "즐겨찾기" 아래에 그 폴더가 생긴다
        var favorites = session.FindSelectable(tree, UiText.Favorites);
        AppSession.WaitUntil(() => FavoriteEntry(favorites) is not null, "즐겨찾기에 추가한 폴더가 즐겨찾기 아래에 없습니다.", RefreshTimeout);

        // Act — 그 항목 우클릭 → 즐겨찾기에서 제거
        RightClickRow(session, FavoriteEntry(favorites)!);
        EditorActions.FindMenuItem(session, UiText.RemoveFavorite).AsMenuItem().Invoke();

        // Assert — 즐겨찾기 항목은 사라지고, 원래 폴더 행은 그대로다
        AppSession.WaitUntil(() => FavoriteEntry(favorites) is null, "즐겨찾기에서 제거한 폴더가 남아 있습니다.", RefreshTimeout);
        session.FindSelectable(tree, SubfolderName);
    }

    [Fact]
    public void FileContextMenu_OpenInNewTab_KeepsCurrentTab()
    {
        // Arrange — guide.md를 열어 둔다
        using var session = AppSession.Launch(_samples.PathOf(SampleDocuments.GuideFileName));
        session.FindByName(SampleDocuments.GuideHeading);
        var tree = session.FindById("FolderTree");

        // Act — other.md 우클릭 → 새 탭으로 열기
        RightClickRow(session, session.FindSelectable(tree, SampleDocuments.OtherFileName));
        EditorActions.FindMenuItem(session, UiText.OpenInNewTab).AsMenuItem().Invoke();

        // Assert — 탭이 두 개가 되고 새 탭이 활성이다
        EditorActions.WaitForTitle(session, SampleDocuments.OtherFileName);
        AppSession.WaitUntil(
            () => TabNames(session).SequenceEqual([SampleDocuments.GuideFileName, SampleDocuments.OtherFileName]), "새 탭으로 열리지 않았습니다.");
    }

    [Fact]
    public void FileCreatedAndDeletedInExpandedFolder_AppearsAndDisappearsWithoutF5()
    {
        // Arrange — 샘플 폴더가 펼쳐진 채 시작한다
        using var session = AppSession.Launch(_samples.FolderPath);
        var tree = session.FindById("FolderTree");
        session.FindSelectable(tree, SampleDocuments.GuideFileName);

        // Act & Assert — 앱 밖에서 만들면 나타나고, 지우면 사라진다 (F-18 수용 기준 1)
        _samples.AddMarkdownFile(AppearingFileName);
        AppSession.WaitUntil(() => TreeRow(tree, AppearingFileName) is not null, "앱 밖에서 만든 파일이 트리에 나타나지 않았습니다.", RefreshTimeout);
        File.Delete(_samples.PathOf(AppearingFileName));
        AppSession.WaitUntil(() => TreeRow(tree, AppearingFileName) is null, "앱 밖에서 지운 파일이 트리에 남아 있습니다.", RefreshTimeout);
    }

    [Fact]
    public void OpenDocumentChangedOutside_ViewerShowsNewContent()
    {
        // Arrange
        var path = _samples.PathOf(SampleDocuments.OtherFileName);
        using var session = AppSession.Launch(path);
        session.FindByName(SampleDocuments.OtherHeading);

        // Act — 다른 편집기가 고쳐 저장한 것처럼 파일을 바꾼다 (F-18 수용 기준 2)
        File.WriteAllText(path, $"# {ChangedHeading}\n\n바깥에서 저장했습니다.\n");

        // Assert — 저장하지 않은 변경이 없는 탭이라 묻지 않고 다시 읽는다
        AppSession.WaitUntil(
            () => session.MainWindow.FindFirstDescendant(cf => cf.ByName(ChangedHeading)) is not null, "바깥에서 바꾼 내용이 뷰어에 보이지 않습니다.", RefreshTimeout);
        AppSession.WaitUntil(
            () => session.MainWindow.FindFirstDescendant(cf => cf.ByName(SampleDocuments.OtherHeading)) is null, "바깥에서 바꾸기 전 내용이 남아 있습니다.", RefreshTimeout);
        Assert.Equal(EditorActions.TitleOf(SampleDocuments.OtherFileName), session.MainWindow.Title);
    }

    [Fact]
    public void FileCreatedWhileFolderCollapsed_AppearsWhenExpandedAgain()
    {
        // Arrange — 하위 폴더를 펼쳐 sub.md를 한 번 읽은 뒤 접는다
        using var session = AppSession.Launch(_samples.FolderPath);
        var tree = session.FindById("FolderTree");
        var folder = session.FindSelectable(tree, SubfolderName);
        var expander = folder.Patterns.ExpandCollapse.Pattern;
        expander.Expand();
        session.FindSelectable(folder, SubfolderFileName);
        expander.Collapse();
        AppSession.WaitUntil(() => expander.ExpandCollapseState.Value == ExpandCollapseState.Collapsed, "하위 폴더가 접히지 않았습니다.");

        // Act — 접힌 사이 앱 밖에서 파일을 만들고 다시 펼친다 (F-18 수용 기준 3, 2026-12-04)
        _samples.AddMarkdownFile(Path.Combine(SubfolderName, AppearingFileName));
        expander.Expand();

        // Assert — 새 파일과 원래 파일이 모두 보인다
        AppSession.WaitUntil(() => TreeRow(folder, AppearingFileName) is not null, "접어 둔 사이 만든 파일이 다시 펼쳐도 보이지 않습니다.", RefreshTimeout);
        session.FindSelectable(folder, SubfolderFileName);
    }

    // 행 가운데는 이름 길이에 따라 빈 곳일 수 있어 아이콘 자리를 우클릭한다(FileManagementTests와 같은 방식)
    private static void RightClickRow(AppSession session, AutomationElement row)
    {
        Assert.True(session.BringToForeground(), SafeInput.NotForegroundMessage);
        row.Patterns.ScrollItem.Pattern.ScrollIntoView();
        var bounds = row.BoundingRectangle;
        var point = new Point((int)(bounds.X + (MainWindowTests.RowIconOffsetDips * session.DpiScale)), bounds.Y + (bounds.Height / 2));
        SafeInput.EnsureCanSendAt(session, point);
        Mouse.Click(point, MouseButton.Right);
    }

    // 즐겨찾기가 접혀 있으면 자식이 화면 접근성 트리에 없어 먼저 펼친다
    private static AutomationElement? FavoriteEntry(AutomationElement favorites)
    {
        if (favorites.Patterns.ExpandCollapse.TryGetPattern(out var expander)
            && expander.ExpandCollapseState.Value == ExpandCollapseState.Collapsed)
        {
            expander.Expand();
        }

        return TreeRow(favorites, SubfolderName);
    }

    private static AutomationElement? TreeRow(AutomationElement scope, string name) =>
        scope.FindAllDescendants(cf => cf.ByName(name)).FirstOrDefault(element => element.Patterns.SelectionItem.IsSupported);

    private static List<string> TabNames(AppSession session) =>
        session.MainWindow.FindAllDescendants(cf => cf.ByAutomationId("DocumentTabName")).Select(element => element.Name).ToList();
}
