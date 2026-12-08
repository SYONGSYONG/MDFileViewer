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

        // Esc와 본문·테마 바뀜이 닫는다
        Assert.Contains("event.key === 'Escape'", script, StringComparison.Ordinal);
        var render = script[script.IndexOf("function renderDiagrams()", StringComparison.Ordinal)..];
        Assert.Contains("hideImageZoom();", render[..render.IndexOf("collectTargets", StringComparison.Ordinal)], StringComparison.Ordinal);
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
        Assert.Contains("object-fit: contain;", image, StringComparison.Ordinal);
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
