using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Resources;

/// <summary>알림 상자(01 F-47)와 코드 복사 단추(01 F-48)의 스타일·스크립트가 렌더러 출력과 03 §6.3·§6.4에 맞는지 확인한다.</summary>
public sealed partial class ViewerTemplateTests
{
    // 03 §6.3: 종류마다 새 토큰 없이 있는 토큰을 쓴다
    public static TheoryData<string, string> AlertColors => new()
    {
        { "note", "--accent" },
        { "tip", "--status-success" },
        { "important", "--code-function" },
        { "warning", "--code-type" },
        { "caution", "--status-danger" },
    };

    [Theory]
    [MemberData(nameof(AlertColors))]
    public void Stylesheet_PaintsEachAlertKindWithItsToken(string kind, string token)
    {
        // Arrange — 렌더러가 내는 클래스 이름과 스타일의 선택자가 함께 바뀌어야 한다
        var css = ReadStylesheet();
        var html = MarkdownRenderer.RenderBody($"> [!{kind.ToUpperInvariant()}]\n> x\n");
        Assert.Contains($"markdown-alert-{kind}", html, StringComparison.Ordinal);

        // Act
        var rule = ReadRule(css, $".markdown-body .markdown-alert-{kind} {{");

        // Assert
        Assert.Contains($"var({token})", rule, StringComparison.Ordinal);
    }

    [Fact]
    public void Stylesheet_DrawsAlertBarAndColoredTitleIcon()
    {
        // Act
        var css = ReadStylesheet();
        var box = ReadRule(css, ".markdown-body .markdown-alert {");
        var icon = ReadRule(css, ".markdown-body .markdown-alert-title svg {");

        // Assert — 왼쪽 막대는 종류 색(--alert-color), 아이콘은 제목 글자색을 따른다 (03 §6.3)
        Assert.Contains("border-left: 4px solid var(--alert-color);", box, StringComparison.Ordinal);
        Assert.Contains("--alert-color: var(--quote-bar);", box, StringComparison.Ordinal); // 모르는 종류는 인용처럼
        Assert.Contains("fill: currentColor;", icon, StringComparison.Ordinal);
    }

    [Fact]
    public void ViewerScript_UsesOneFloatingCopyButtonOutsideTheBody()
    {
        // Act
        var script = ReadViewerScript();
        var css = ReadStylesheet();

        // Assert — 단추 하나를 본문 밖에 두고 마우스가 올라간 블록으로 옮긴다. 본문을 넣을 때 블록마다 DOM을 고치지 않는다(02 §17.34, 01 §7)
        Assert.Contains("'copy-code'", script, StringComparison.Ordinal);
        Assert.Contains("appendChild.call(bodyOf.call(doc), copyButton)", script, StringComparison.Ordinal);
        Assert.Contains("listen.call(window, 'mouseover', onCopyHover", script, StringComparison.Ordinal);
        Assert.DoesNotContain("code-block", script, StringComparison.Ordinal);

        // 본문이 바뀌면 단추를 숨긴다. 보이는 글자만 복사한다
        var render = script[script.IndexOf("function renderDiagrams()", StringComparison.Ordinal)..];
        Assert.Contains("hideCopyButton();", render[..render.IndexOf("collectTargets", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("innerTextOf.call(", script, StringComparison.Ordinal);

        // 단추 글자는 생성 글자, 선택자는 본문 밖 단추로만 좁힌다(문서의 같은 클래스 요소를 숨기지 않게)
        Assert.Contains("content: attr(data-label);", ReadRule(css, "body > button.copy-code::before {"), StringComparison.Ordinal);
        Assert.DoesNotContain("\n.copy-code", css.ReplaceLineEndings("\n"), StringComparison.Ordinal);

        // 단추는 블록 오른쪽 끝에서 왼쪽으로 밀어 두므로 남은 폭이 좁다 — 글자가 꺾이지 않게(E2E 2026-12-06에 "복사됨"이 두 줄로 보였다)
        Assert.Contains("white-space: nowrap;", ReadRule(css, "body > button.copy-code {"), StringComparison.Ordinal);
    }

    [Fact]
    public void Stylesheet_HidesCopyButtonsInPrint()
    {
        // Act
        var css = ReadStylesheet().ReplaceLineEndings("\n");
        var print = css[css.IndexOf("@media print", StringComparison.Ordinal)..];

        // Assert
        Assert.Contains("  body > button.copy-code[data-state] {\n    display: none;", print, StringComparison.Ordinal);
    }

    [Fact]
    public void ViewerScript_ZoomsImagesWithOneOverlayOutsideTheBody()
    {
        // Act
        var script = ReadViewerScript();

        // Assert — 크게 보기는 요소 하나를 누를 때 만들어 본문 밖에 둔다. 본문을 넣을 때 그림마다 하는 일이 없다(01 F-53, 02 §17.35)
        Assert.Contains("'image-zoom'", script, StringComparison.Ordinal);
        Assert.Contains("appendChild.call(bodyOf.call(doc), zoomOverlay)", script, StringComparison.Ordinal);
        Assert.Contains("listen.call(window, 'click', onImageClick, true)", script, StringComparison.Ordinal);

        // 링크 안의 그림은 링크가 먼저다. 읽지 못한 그림은 열지 않는다
        Assert.Contains("closest.call(target, 'a[href], button, summary')", script, StringComparison.Ordinal);
        Assert.Contains("naturalWidthOf.call(target) > 0", script, StringComparison.Ordinal);

        // Esc와 본문·테마 바뀜이 닫는다. 클릭은 바탕일 때만 닫는다 — 그림 위 클릭·끌기는 닫지 않는다(2026-12-08 사용자 결정)
        Assert.Contains("event.key === 'Escape'", script, StringComparison.Ordinal);
        Assert.Contains("event.target === zoomOverlay", script, StringComparison.Ordinal);
        Assert.Contains("zoomDragMoved", script, StringComparison.Ordinal);
        var render = script[script.IndexOf("function renderDiagrams()", StringComparison.Ordinal)..];
        Assert.Contains("hideImageZoom();", render[..render.IndexOf("collectTargets", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public void ViewerScript_ZoomsWithWheelPansWithDragAndTogglesFitOnDoubleClick()
    {
        // Act
        var script = ReadViewerScript();

        // Assert — 휠은 포인터 자리 중심, 끌기는 포인터를 잡아 옮기기, 더블클릭은 맞춤 ↔ 100%, 창 크기가 바뀌면 맞춤 (01 F-53, 02 §17.35)
        Assert.Contains("listen.call(zoomOverlay, 'wheel', onZoomWheel, { passive: false })", script, StringComparison.Ordinal);
        Assert.Contains("listen.call(zoomImage, 'pointerdown', onZoomPointerDown)", script, StringComparison.Ordinal);
        Assert.Contains("setPointerCapture.call(zoomImage, event.pointerId)", script, StringComparison.Ordinal);
        Assert.Contains("listen.call(zoomImage, 'dblclick', onZoomDoubleClick)", script, StringComparison.Ordinal);
        Assert.Contains("var ZOOM_STEP = 1.2;", script, StringComparison.Ordinal);
        Assert.Contains("ZOOM_MIN_OF_FIT", script, StringComparison.Ordinal);
        Assert.Contains("ZOOM_MAX_OF_LARGER", script, StringComparison.Ordinal);

        // Ctrl+휠은 앱 줌이다 — 크게 보기 확대로 가로채지 않는다
        var wheel = script[script.IndexOf("function onZoomWheel(event)", StringComparison.Ordinal)..];
        Assert.Contains("if (event.ctrlKey)", wheel[..wheel.IndexOf("preventDefault", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public void ViewerScript_RemembersPositionByLineAndFollowsLateLayout()
    {
        // Act
        var script = ReadViewerScript();

        // Assert — 줄·블록 안 거리·비율로 주고받고(ViewerScrollPosition과 같은 칸 나눔), 그림 읽기·다이어그램 그리기 뒤 다시 맞춘다 (01 F-54, 02 §17.36)
        Assert.Contains("scrollPosition: scrollPosition, restoreScrollPosition: restoreScrollPosition", script, StringComparison.Ordinal);
        Assert.Contains("var POSITION_SEPARATOR = '\\n';", script, StringComparison.Ordinal);
        Assert.Contains("listen.call(window, 'load', followRestore, true)", script, StringComparison.Ordinal);
        Assert.Contains("}).then(followRestore);", script, StringComparison.Ordinal);

        // 사용자가 그사이 스크롤했으면 다시 맞추지 않는다
        var follow = script[script.IndexOf("function followRestore()", StringComparison.Ordinal)..];
        Assert.Contains("Math.abs(window.scrollY - restoredY) > 1", follow[..follow.IndexOf("applyRestore();", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public void Stylesheet_ShowsZoomOverlayFittedAndHidesItInPrint()
    {
        // Act
        var css = ReadStylesheet().ReplaceLineEndings("\n");
        var overlay = ReadRule(css, "body > div.image-zoom {");
        var image = ReadRule(css, "body > div.image-zoom > img {");
        var print = css[css.IndexOf("@media print", StringComparison.Ordinal)..];

        // Assert — 문서 영역 전체를 덮고, 그림은 비율을 지켜 가득 맞춘다(03 §6.5)
        Assert.Contains("position: fixed;", overlay, StringComparison.Ordinal);
        Assert.Contains("inset: 0;", overlay, StringComparison.Ordinal);
        Assert.Contains("display: none;", overlay, StringComparison.Ordinal);
        Assert.Contains("transform-origin: 0 0;", image, StringComparison.Ordinal);
        Assert.Contains("cursor: grab;", image, StringComparison.Ordinal);
        Assert.Contains("cursor: grabbing;", ReadRule(css, "body > div.image-zoom[data-dragging] > img {"), StringComparison.Ordinal);
        Assert.Contains("cursor: zoom-in;", ReadRule(css, ".markdown-body img {"), StringComparison.Ordinal);
        Assert.Contains("cursor: pointer;", ReadRule(css, ".markdown-body summary img {"), StringComparison.Ordinal);
        Assert.Contains("  body > div.image-zoom[data-visible] {\n    display: none;", print, StringComparison.Ordinal);
    }

    private static string ReadStylesheet() =>
        File.ReadAllText(Path.Combine(ResourcesFolder, AppConstants.ViewerStylesheetFileName));

    private static string ReadRule(string css, string selector)
    {
        var start = css.IndexOf(selector, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{selector} 규칙이 없습니다.");
        return css[start..css.IndexOf('}', start)];
    }
}
