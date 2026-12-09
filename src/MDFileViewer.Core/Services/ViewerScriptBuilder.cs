using System.Text.Encodings.Web;
using System.Text.Json;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// viewer.html에 `ExecuteScriptAsync`로 보낼 스크립트를 만든다 (02 §6.2 안 A). 문서 안 스크립트는 CSP가 막아도
/// 호스트가 보내는 이 스크립트는 실행된다(PoC-1). 값은 모두 JSON 문자열로 넣어 따옴표·줄 바꿈·비ASCII로 문법이 깨지지 않게 한다.
/// </summary>
/// <remarks>
/// 문서 본문의 원시 HTML이 DOM 속성을 덮을 수 있다(DOM clobbering): `&lt;img name="getElementById"&gt;`가 있으면
/// `document.getElementById`가 그 요소가 되어 다음 문서를 열 수 없게 되고, `&lt;img name="documentElement"&gt;`도 같다
/// (Chromium에서 확인, 2026-11-17). 그래서 `document.x` 대신 덮을 수 없는 프로토타입의 메서드를 `call`로 부른다.
/// 전역 생성자(`Document`·`Element`·`Object`)와 `window.scrollTo`는 같은 방법으로 덮이지 않음을 함께 확인했다.
/// </remarks>
public static class ViewerScriptBuilder
{
    // 아래 정적 속성 초기화(ExportHtml)가 Literal을 부르므로 맨 앞에 둔다(정적 필드는 선언 순서대로 초기화된다).
    // 스크립트는 HTML 안이 아니라 ExecuteScriptAsync로 바로 실행되므로 `<`·`'`·`&`·한글을 \uXXXX로 바꿀 까닭이 없다.
    // 기본 인코더는 비ASCII를 모두 바꿔 한글 한 글자가 6글자가 됐다 — 문서 표시·편집 미리보기마다 넘기는 스크립트가 몇 배로 커졌다.
    // 따옴표·역슬래시·제어 문자는 이 인코더도 이스케이프한다
    private static readonly JsonSerializerOptions LiteralOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // U+2028·U+2029는 ES2019 전 문법에서 문자열 리터럴을 끊는다. 인코더가 바꾸지 않더라도 여기서 확실히 바꿔 둔다
    // 글자 그대로 쓰면 C# 컴파일러가 줄 바꿈으로 읽으므로 코드 값으로 만든다(04 §4)
    private static readonly string LineSeparator = char.ConvertFromUtf32(0x2028);
    private static readonly string ParagraphSeparator = char.ConvertFromUtf32(0x2029);

    /// <summary>viewer.html의 &lt;base&gt; 요소 id. 문서 URL로 바꿔 상대 이미지·앵커를 문서 기준으로 푼다.</summary>
    public const string BaseElementId = "docbase";

    /// <summary>viewer.html에서 본문 HTML을 넣는 요소 id.</summary>
    public const string ContentElementId = "content";

    /// <summary>
    /// 본문의 Mermaid 코드 블록을 그림으로 바꾸라고 뷰어 스크립트(viewer.js)에 시킨다 (02 §17.16). 본문이나 테마를 바꾼 뒤에 붙인다.
    /// `mdfv`는 템플릿이 읽을 때 만든 바꿀 수 없는 속성이라 본문의 이름 있는 요소가 덮지 못한다. 스크립트를 읽지 못했으면 아무것도 하지 않는다.
    /// </summary>
    public const string RenderDiagrams = "if(window.mdfv){window.mdfv.renderDiagrams();}";

    /// <summary>
    /// 인쇄·내보내기 준비를 시킨다 (01 F-26, 02 §17.17) — 어두운 테마로 그려 둔 그림의 밝은 그림을 만든다. 끝났는지는 <see cref="IsOutputReady"/>로 묻는다.
    /// </summary>
    public const string PrepareOutput = "if(window.mdfv){window.mdfv.prepareOutput();}";

    /// <summary>준비가 끝났으면 <c>true</c>. 뷰어 스크립트를 읽지 못했으면 준비할 것이 없으므로 <c>true</c>다.</summary>
    public const string IsOutputReady = "(!window.mdfv||window.mdfv.isOutputReady())";

    /// <summary>지금 보이는 본문의 HTML(밝은 그림으로 바꾼 것). 뷰어 스크립트를 읽지 못했으면 본문 그대로다.</summary>
    public static string ExportHtml { get; } =
        $"(window.mdfv?window.mdfv.exportHtml():Object.getOwnPropertyDescriptor(Element.prototype,\"innerHTML\").get.call({GetElementById(ContentElementId)}))";

    private const string ScrollToTop = "window.scrollTo(0,0);";

    private const string DocumentElement =
        "Object.getOwnPropertyDescriptor(Document.prototype,\"documentElement\").get.call(document)";

    /// <summary>새 문서를 보여 준다. 이미지가 새 문서 기준으로 풀리도록 &lt;base&gt;를 본문보다 먼저 바꾸고, 맨 위로 스크롤한다.</summary>
    public static string ShowDocument(string bodyHtml, string documentUrl) =>
        $"{GetElementById(BaseElementId)}.href={Literal(documentUrl)};" +
        SetContent(bodyHtml) +
        ScrollToTop +
        RenderDiagrams;

    /// <summary>
    /// 같은 문서의 본문만 바꾼다. 스크롤 위치는 그대로 둔다(편집 미리보기, 01 F-09). 뷰어 스크립트가 바뀐 블록만 바꾼다(02 §17.26) —
    /// 스크립트를 읽지 못했으면 통째로 넣는다. 본문은 스크립트에 한 번만 넣는다(큰 문서에서 두 배가 되지 않게).
    /// </summary>
    public static string UpdateBody(string bodyHtml) =>
        "(function(h){if(window.mdfv){window.mdfv.updateBody(h);}else{" +
        $"{GetElementById(ContentElementId)}.innerHTML=h;" +
        $"}}}})({Literal(bodyHtml)});" +
        RenderDiagrams;

    /// <summary>id가 같은 요소로 스크롤한다. 빈 id는 문서 처음으로 간다. 없는 id는 아무것도 하지 않는다.</summary>
    public static string ScrollToAnchor(string anchorId)
    {
        ArgumentNullException.ThrowIfNull(anchorId);

        // 본문 요소 안에서 먼저 찾는다 — 제목 "Content"의 자동 id `content`처럼 템플릿 요소(<main id="content">, <base id="docbase">)와
        // 겹치면 getElementById는 문서 순서상 먼저인 템플릿 요소를 돌려줘 맨 위로 갔다(리뷰 2026-12-05). 본문 밖 id만 페이지 전체에서 찾는다.
        // 대상이 폼이면 `<input name="scrollIntoView">`가 요소의 메서드도 덮으므로 메서드는 모두 프로토타입으로 부른다
        return anchorId.Length == 0
            ? ScrollToTop
            : "(function(){" +
              $"var t={Literal(anchorId)};var c={GetElementById(ContentElementId)};var e=null;" +
              "if(c){var l=Element.prototype.querySelectorAll.call(c,'[id]');" +
              "for(var i=0;i<l.length;i++){if(Element.prototype.getAttribute.call(l[i],'id')===t){e=l[i];break;}}}" +
              "if(!e){e=Document.prototype.getElementById.call(document,t);}" +
              "if(e){Element.prototype.scrollIntoView.call(e);}})();";
    }

    /// <summary>문서 테마를 바꾼다. viewer.css가 `data-theme` 값으로 색 토큰을 고른다 (02 §6.6).</summary>
    public static string SetTheme(EffectiveTheme theme)
    {
        var value = theme switch
        {
            EffectiveTheme.Light => "light",
            EffectiveTheme.Dark => "dark",
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "알 수 없는 테마입니다."),
        };
        return $"Element.prototype.setAttribute.call({DocumentElement},{Literal("data-theme")},{Literal(value)});" + RenderDiagrams;
    }

    /// <summary>
    /// 문서 세로 위치를 비율로 맞춘다(편집기 스크롤 동기화, 01 F-09). 0은 맨 위, 1은 맨 아래다. 범위 밖 값은 자른다.
    /// </summary>
    public static string ScrollToRatio(double ratio)
    {
        if (double.IsNaN(ratio))
        {
            throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "비율이 숫자가 아닙니다.");
        }

        var value = Math.Clamp(ratio, 0, 1).ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
        return $"(function(){{var r={DocumentElement};window.scrollTo(0,{value}*Math.max(0,r.scrollHeight-window.innerHeight));}})();";
    }

    /// <summary>
    /// 원본의 <paramref name="line"/>번 줄이 든 블록으로 스크롤하라고 뷰어 스크립트에 시킨다 (01 F-35, 02 §17.25).
    /// 그런 블록이 없으면 <paramref name="fallbackRatio"/>로 스크롤한다.
    /// </summary>
    public static string ScrollToLine(int line, double fallbackRatio)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(line);
        if (double.IsNaN(fallbackRatio))
        {
            throw new ArgumentOutOfRangeException(nameof(fallbackRatio), fallbackRatio, "비율이 숫자가 아닙니다.");
        }

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var ratio = Math.Clamp(fallbackRatio, 0, 1).ToString("0.####", culture);
        return $"if(window.mdfv){{window.mdfv.scrollToLine({line.ToString(culture)},{ratio});}}";
    }

    /// <summary>
    /// 편집기의 맨 위 줄이 미리보기의 맨 위에 오게 스크롤하라고 뷰어 스크립트에 시킨다 (01 F-36, 02 §17.26).
    /// 뷰어 스크립트를 읽지 못했으면 비율로 맞춘다.
    /// </summary>
    /// <param name="line">편집기 맨 위의 원본 줄(1부터). 소수 부분은 그 줄이 얼마나 지나갔는지다.</param>
    /// <param name="totalLines">원본의 줄 수 — 마지막 블록 안에서의 위치를 잡는 데 쓴다.</param>
    /// <param name="ratio">편집기의 세로 위치 비율(0~1). 0과 1은 미리보기도 맨 위·맨 아래로 보낸다.</param>
    public static string SyncToLine(double line, int totalLines, double ratio)
    {
        if (double.IsNaN(line) || line < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(line), line, "줄 번호는 1 이상이어야 합니다.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalLines);
        var byRatio = ScrollToRatio(ratio);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var ratioText = Math.Clamp(ratio, 0, 1).ToString("0.####", culture);
        return $"if(window.mdfv){{window.mdfv.syncToLine({line.ToString("0.###", culture)},{totalLines.ToString(culture)},{ratioText});}}else{{{byRatio}}}";
    }

    /// <summary>탭을 떠날 때 보던 곳을 묻는다 (01 F-54, 02 §17.36). 답은 <see cref="ViewerScrollPosition.TryParse"/>가 읽는다. 뷰어 스크립트를 읽지 못했으면 빈 글이다.</summary>
    public const string ScrollPosition = "(window.mdfv?window.mdfv.scrollPosition():\"\")";

    /// <summary>탭으로 돌아왔을 때 보던 곳으로 되돌리라고 뷰어 스크립트에 시킨다 (01 F-54, 02 §17.36).</summary>
    public static string RestoreScrollPosition(ViewerScrollPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var line = Math.Max(0, position.Line).ToString(culture);
        var offset = (double.IsFinite(position.Offset) ? Math.Max(0, position.Offset) : 0).ToString("0.#", culture);
        var ratio = (double.IsFinite(position.Ratio) ? Math.Clamp(position.Ratio, 0, 1) : 0).ToString("0.####", culture);
        return $"if(window.mdfv){{window.mdfv.restoreScrollPosition({line},{offset},{ratio});}}";
    }

    /// <summary>지금 읽는 곳을 묻는다 (01 F-37, 02 §17.27). 답은 <see cref="ViewerReadingPosition.TryParse"/>가 읽는다. 뷰어 스크립트를 읽지 못했으면 빈 글이다.</summary>
    public const string ReadingPosition = "(window.mdfv?window.mdfv.readingPosition():\"\")";

    /// <summary>
    /// 본문에서 <paramref name="term"/>이 나오는 곳을 칠하라고 뷰어 스크립트에 시킨다 (01 F-28, 02 §17.19). 비었으면 지운다.
    /// 본문을 바꾸면 칠한 것이 사라지므로 본문을 바꾼 뒤에 다시 보낸다.
    /// </summary>
    public static string HighlightText(string? term, bool matchCase) =>
        $"if(window.mdfv){{window.mdfv.highlightText({Literal(term ?? string.Empty)},{(matchCase ? "true" : "false")});}}";

    // 템플릿의 <base>·<main>은 본문보다 앞에 있으므로, 본문에 같은 id가 있어도 문서 순서상 먼저인 템플릿 요소가 잡힌다
    private static string SetContent(string bodyHtml) =>
        $"{GetElementById(ContentElementId)}.innerHTML={Literal(bodyHtml)};";

    private static string GetElementById(string id) =>
        $"Document.prototype.getElementById.call(document,{Literal(id)})";

    private static string Literal(string value) =>
        JsonSerializer.Serialize(value, LiteralOptions)
            .Replace(LineSeparator, "\\u2028", StringComparison.Ordinal)
            .Replace(ParagraphSeparator, "\\u2029", StringComparison.Ordinal);
}
