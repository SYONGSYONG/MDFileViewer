// 뷰어 템플릿(viewer.html)이 읽는 앱 스크립트 (.claude/02-specs.md §17.16, 01 F-25).
// 본문의 ```mermaid 코드 블록을 그림(SVG)으로 바꾼다. 앱이 본문·테마를 바꾼 뒤 window.mdfv.renderDiagrams()를 부른다.
// 인쇄·내보내기(01 F-26, 02 §17.17) 전에는 앱이 prepareOutput()을 부르고 isOutputReady()가 참이 되기를 기다린다 — 결과물은 늘 밝은 테마라,
// 어두운 테마로 그려 둔 그림 옆에 밝은 그림을 숨겨서 넣어 둔다(인쇄용 스타일이 그쪽을 보여 준다). exportHtml()은 그 밝은 그림으로 바꾼 본문을 준다.
//
// 문서 안 스크립트는 CSP(script-src는 앱 폴더뿐)가 막는다. 이 파일과 mermaid.min.js만 실행된다.
// 본문의 원시 HTML이 document.getElementById 같은 속성을 덮을 수 있으므로(DOM clobbering, ViewerScriptBuilder 참고)
// 이 파일은 document.x를 읽지 않고, 덮을 수 없는 프로토타입의 메서드를 call로 부른다. 필요한 것은 본문이 들어오기 전인 지금 잡아 둔다.
(function () {
  'use strict';

  var CONTENT_ID = 'content';
  var LIBRARY_URL = 'https://appassets.example/mermaid.min.js';
  var BLOCK_SELECTOR = 'pre > code.language-mermaid';
  var DIAGRAM_CLASS = 'diagram';
  var FAILED_ATTRIBUTE = 'data-diagram-failed';
  var THEME_ATTRIBUTE = 'data-theme';
  var DARK = 'dark';
  var LIGHT = 'default';
  var LIGHT_COPY_CLASS = 'diagram-light';
  var HAS_LIGHT_ATTRIBUTE = 'data-has-light';

  // 그린 결과를 기억하는 개수. 넘으면 전부 비운다 — 편집 미리보기는 입력마다 본문을 다시 넣으므로 바뀌지 않은 그림을 다시 그리지 않게 한다
  var CACHE_LIMIT = 200;

  // 편집기에서 찾는 말을 미리보기에 칠하는 강조의 이름(viewer.css의 ::highlight와 같아야 한다)과 칠하는 곳의 한도.
  // 한두 글자를 찾으면 수만 곳이 될 수 있다 — 넘는 곳은 칠하지 않는다(개수와 바꾸기는 편집기가 기준이다)
  var FIND_HIGHLIGHT = 'mdfv-find';
  var FIND_HIGHLIGHT_LIMIT = 5000;

  var doc = document;
  var getElementById = Document.prototype.getElementById;
  var createElement = Document.prototype.createElement;
  var rootElement = Object.getOwnPropertyDescriptor(Document.prototype, 'documentElement').get.call(doc);
  var headElement = Object.getOwnPropertyDescriptor(Document.prototype, 'head').get.call(doc);
  var querySelectorAll = Element.prototype.querySelectorAll;
  var getAttribute = Element.prototype.getAttribute;
  var removeAttribute = Element.prototype.removeAttribute;
  var scrollIntoView = Element.prototype.scrollIntoView;
  var closest = Element.prototype.closest;
  var getRect = Element.prototype.getBoundingClientRect;

  // 블록에 단 원본 줄 번호(AppConstants.SourceLineAttribute와 같아야 한다)
  var LINE_ATTRIBUTE = 'data-line';
  var setAttribute = Element.prototype.setAttribute;
  var appendChild = Node.prototype.appendChild;
  var textContentOf = Object.getOwnPropertyDescriptor(Node.prototype, 'textContent').get;
  var parentOf = Object.getOwnPropertyDescriptor(Node.prototype, 'parentElement').get;
  var setInnerHtml = Object.getOwnPropertyDescriptor(Element.prototype, 'innerHTML').set;
  var setClassName = Object.getOwnPropertyDescriptor(Element.prototype, 'className').set;
  var replaceWith = Element.prototype.replaceWith;
  var removeElement = Element.prototype.remove;
  var cloneNode = Node.prototype.cloneNode;
  var getInnerHtml = Object.getOwnPropertyDescriptor(Element.prototype, 'innerHTML').get;
  var createTreeWalker = Document.prototype.createTreeWalker;
  var MutationObserverType = window.MutationObserver;
  var templateContentOf = Object.getOwnPropertyDescriptor(HTMLTemplateElement.prototype, 'content').get;
  var childNodesOf = Object.getOwnPropertyDescriptor(Node.prototype, 'childNodes').get;
  var getOuterHtml = Object.getOwnPropertyDescriptor(Element.prototype, 'outerHTML').get;
  var insertBefore = Node.prototype.insertBefore;
  var removeChild = Node.prototype.removeChild;
  var replaceChild = Node.prototype.replaceChild;

  // 코드 복사 단추 (01 F-48, 03 §6.4). 단추는 하나만 만들어 본문 밖에 두고, 마우스가 올라간 코드 블록 위로 옮긴다 —
  // 블록마다 단추를 붙이면 본문을 넣을 때마다(편집 미리보기는 입력마다) 모든 블록의 DOM을 고쳐 표시가 느려진다.
  // 클래스 이름은 viewer.css와 같아야 한다. 단추 글자는 CSS가 data-label로 그린다(문서 글자에 섞이지 않게)
  var COPY_BUTTON_CLASS = 'copy-code';
  var COPY_LABEL = '복사';
  var COPY_DONE_LABEL = '복사됨';
  var COPY_FAILED_LABEL = '복사하지 못함';
  var COPY_ARIA_LABEL = '코드 복사';
  var COPY_FEEDBACK_MS = 1500;
  var COPY_INSET_PX = 6;
  var copyButton = null;    // 처음 코드 블록에 마우스를 올릴 때 만든다
  var copyTarget = null;    // 단추가 지금 붙어 있는 pre
  var copyFeedback = 0;     // "복사됨" 표시를 되돌리는 타이머
  var bodyOf = Object.getOwnPropertyDescriptor(Document.prototype, 'body').get;
  var containsNode = Node.prototype.contains;
  var nodeTypeOf = Object.getOwnPropertyDescriptor(Node.prototype, 'nodeType').get;
  var innerTextOf = Object.getOwnPropertyDescriptor(HTMLElement.prototype, 'innerText').get;
  var execCommand = Document.prototype.execCommand;
  var selectText = HTMLTextAreaElement.prototype.select;
  var setValue = Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value').set;

  // 그림 크게 보기 (01 F-53, 03 §6.5). 복사 단추처럼 요소 하나를 처음 누를 때 만들어 본문 밖에 둔다 — 본문을 넣을 때 그림마다 하는 일이 없다.
  // 클래스 이름은 viewer.css와 같아야 한다
  var ZOOM_CLASS = 'image-zoom';
  var zoomOverlay = null;   // 처음 그림을 누를 때 만든다
  var zoomImage = null;
  var naturalWidthOf = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'naturalWidth').get;
  var completeOf = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'complete').get;
  var currentSrcOf = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'currentSrc').get;
  var setImageSrc = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'src').set;
  var setImageAlt = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'alt').set;
  var getImageAlt = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'alt').get;
  var naturalHeightOf = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, 'naturalHeight').get;
  var setPointerCapture = Element.prototype.setPointerCapture;

  // 크게 보기의 확대·축소 (01 F-53, 2026-12-08 사용자 결정 — 휠 + 끌기). 그림은 원래 크기로 두고 transform으로만 그린다 — 다시 배치하지 않아 가볍다
  var ZOOM_PADDING_PX = 24;      // 화면 맞춤 때 사방 여백(viewer.css의 03 §6.5와 같다)
  var ZOOM_STEP = 1.2;           // 휠 한 칸의 배율
  var WHEEL_NOTCH = 100;         // 마우스 휠 한 칸의 deltaY(픽셀 단위). 터치패드는 잘게 여러 번 오므로 굴린 양에 비례해 바꾼다
  var ZOOM_MIN_OF_FIT = 0.25;    // 가장 작게: 화면 맞춤의 1/4
  var ZOOM_MAX_OF_LARGER = 8;    // 가장 크게: 화면 맞춤과 원래 크기 중 큰 쪽의 8배
  var ZOOM_DRAG_THRESHOLD_PX = 4; // 이만큼 넘게 움직여야 끌기다 — 그 뒤의 클릭은 닫기로 보지 않는다
  var zoomWidth = 0;        // 그림의 원래 크기
  var zoomHeight = 0;
  var zoomScale = 1;
  var zoomX = 0;            // 그림 왼쪽 위의 화면 위치
  var zoomY = 0;
  var zoomDrag = null;      // 끄는 중: { pointerId, startX, startY, originX, originY }
  var zoomDragMoved = false;

  var library = null;        // 불러온 mermaid
  var libraryLoading = null; // 불러오는 중인 Promise
  var cache = new Map();     // 테마 + 원문 → SVG
  var sources = new WeakMap(); // 이 파일이 만든 그림 요소 → 원문. 본문이 흉내 낸 요소는 여기에 없다
  var drawnThemes = new WeakMap(); // 그림 요소 → 그린 테마. 본문을 고쳐 넣어도 남은 그림은 테마가 같으면 다시 그리지 않는다
  var generation = 0;        // 본문·테마가 다시 바뀌면 앞선 그리기를 그만둔다
  var sequence = 0;
  var queue = Promise.resolve(); // 그리기는 한 번에 하나씩 한다 — mermaid 설정(테마)이 전역이라 겹치면 다른 테마로 그려진다
  var outputReady = true;

  function currentTheme() {
    return getAttribute.call(rootElement, THEME_ATTRIBUTE) === DARK ? DARK : 'default';
  }

  // 그림이 든 문서를 처음 볼 때만 불러온다(3.6MB) — 그림이 없는 문서와 시작 시간에 부담을 주지 않는다
  function loadLibrary() {
    if (library) {
      return Promise.resolve(library);
    }

    if (!libraryLoading) {
      libraryLoading = new Promise(function (resolve, reject) {
        var script = createElement.call(doc, 'script');
        script.onload = function () {
          // 라이브러리가 window에 대입해 만든 자체 속성이라, 본문에 이름이 같은 요소(<img name="mermaid">)가 있어도 이쪽이 잡힌다
          var loaded = window.mermaid;
          if (loaded && typeof loaded.render === 'function') {
            library = loaded;
            resolve(loaded);
          } else {
            // 읽기 실패(onerror)와 같이 다음 호출에서 다시 시도하게 둔다
            libraryLoading = null;
            reject(new Error('mermaid를 불러왔지만 쓸 수 없습니다.'));
          }
        };
        script.onerror = function () {
          libraryLoading = null;
          reject(new Error('mermaid를 불러오지 못했습니다.'));
        };
        script.src = LIBRARY_URL;
        appendChild.call(headElement, script);
      });
    }

    return libraryLoading;
  }

  function show(target, source, svg, theme) {
    var holder = createElement.call(doc, 'div');
    setClassName.call(holder, DIAGRAM_CLASS);
    setInnerHtml.call(holder, svg);
    sources.set(holder, source);
    drawnThemes.set(holder, theme);

    // 본문 바로 아래의 블록이었으면 비교 열쇠를 넘겨 다음 본문 고쳐 넣기에서 그대로 남게 한다(updateBody).
    // 바꾸기 전의 코드 블록은 넣은 그대로라 지금 모양이 곧 열쇠다
    if (parentOf.call(target) === getElementById.call(doc, CONTENT_ID)) {
      blockKeys.set(holder, storedKeyOf(target));
    }

    replaceWith.call(target, holder);
  }

  // 그리지 못하면 라이브러리가 임시 요소를 body에 남긴다 — 문서 아래에 오류 그림이 쌓이지 않게 지운다
  function removeLeftovers(id) {
    var names = [id, 'd' + id, 'i' + id];
    for (var index = 0; index < names.length; index++) {
      var leftover = getElementById.call(doc, names[index]);
      if (leftover) {
        removeElement.call(leftover);
      }
    }
  }

  function enqueue(work) {
    queue = queue.then(work, work);
    return queue;
  }

  // strict: 그림 원문의 스크립트·이벤트 속성을 지우고 클릭 동작을 만들지 않는다. 스크립트를 막는 경계는 CSP이고 이것은 그 안쪽의 한 겹이다
  function configure(mermaid, theme) {
    mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme: theme });
  }

  // 그리지 못하면(문법이 틀린 블록) null
  async function renderSvg(mermaid, source) {
    var id = 'mdfv-diagram-' + (++sequence);
    try {
      return (await mermaid.render(id, source)).svg;
    } catch (error) {
      removeLeftovers(id);
      return null;
    }
  }

  function remember(theme, source, svg) {
    if (cache.size >= CACHE_LIMIT) {
      cache.clear();
    }

    cache.set(theme + '\n' + source, svg);
  }

  // 그릴 대상: 아직 코드 블록인 것(<pre>를 통째로 바꾼다)과, 테마가 바뀌어 다시 그릴 이미 그린 그림
  function collectTargets(content, theme) {
    var targets = [];
    var blocks = querySelectorAll.call(content, BLOCK_SELECTOR);
    for (var index = 0; index < blocks.length; index++) {
      var pre = parentOf.call(blocks[index]);
      if (pre && !getAttribute.call(pre, FAILED_ATTRIBUTE)) {
        targets.push({ element: pre, source: textContentOf.call(blocks[index]) });
      }
    }

    var drawn = querySelectorAll.call(content, 'div.' + DIAGRAM_CLASS);
    for (var drawnIndex = 0; drawnIndex < drawn.length; drawnIndex++) {
      var source = sources.get(drawn[drawnIndex]);
      if (typeof source === 'string' && drawnThemes.get(drawn[drawnIndex]) !== theme) {
        targets.push({ element: drawn[drawnIndex], source: source });
      }
    }

    return targets;
  }

  async function renderPending(pending, theme, mine) {
    var mermaid = await loadLibrary();
    if (mine !== generation) {
      return;
    }

    configure(mermaid, theme);
    for (var index = 0; index < pending.length; index++) {
      var item = pending[index];

      // 문법이 틀린 블록은 null — 아래에서 원문 그대로 둔다
      var svg = await renderSvg(mermaid, item.source);

      // 그리는 사이 본문·테마가 바뀌었으면 결과를 버린다. 기억하지도 않는다 — 뒤 호출이 설정(테마)을 바꾼 뒤에 끝난 그림일 수 있다
      if (mine !== generation) {
        return;
      }

      if (typeof svg !== 'string') {
        // 다시 그리려 들지 않게 코드 블록에 표시해 둔다(본문이 바뀌면 새 요소라 다시 시도한다).
        // 테마를 바꿔 다시 그리던 그림이면 앞 테마의 그림을 그대로 둔다
        if (!sources.has(item.element)) {
          setAttribute.call(item.element, FAILED_ATTRIBUTE, '1');
        }

        continue;
      }

      remember(theme, item.source, svg);
      show(item.element, item.source, svg, theme);
    }
  }

  // 어두운 테마로 그려 둔 그림마다 밝은 그림을 숨겨서 붙인다. 밝은 테마면 화면의 그림이 곧 결과물이라 할 일이 없다
  async function addLightCopies() {
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content || currentTheme() !== DARK) {
      return;
    }

    var mermaid = null;
    var drawn = querySelectorAll.call(content, 'div.' + DIAGRAM_CLASS);
    for (var index = 0; index < drawn.length; index++) {
      var holder = drawn[index];
      var source = sources.get(holder);
      if (typeof source !== 'string' || getAttribute.call(holder, HAS_LIGHT_ATTRIBUTE)) {
        continue;
      }

      var svg = cache.get(LIGHT + '\n' + source);
      if (typeof svg !== 'string') {
        if (!mermaid) {
          mermaid = await loadLibrary();
          configure(mermaid, LIGHT);
        }

        svg = await renderSvg(mermaid, source);
        if (typeof svg !== 'string') {
          continue;
        }

        remember(LIGHT, source, svg);
      }

      var copy = createElement.call(doc, 'div');
      setClassName.call(copy, LIGHT_COPY_CLASS);
      setInnerHtml.call(copy, svg);
      appendChild.call(holder, copy);
      setAttribute.call(holder, HAS_LIGHT_ATTRIBUTE, '1');
    }
  }

  // 앞서 시작한 그리기가 끝난 뒤에 준비한다 — 아직 코드 블록인 그림이 결과물에 원문으로 나가지 않게
  function prepareOutput() {
    outputReady = false;
    enqueue(function () {
      return addLightCopies().catch(function () { });
    }).then(function () {
      outputReady = true;
    });
  }

  function isOutputReady() {
    return outputReady;
  }

  // 화면의 본문은 건드리지 않고 복사본에서 어두운 그림을 밝은 그림으로 바꿔 돌려준다
  function exportHtml() {
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content) {
      return '';
    }

    var clone = cloneNode.call(content, true);
    var copies = querySelectorAll.call(clone, 'div.' + DIAGRAM_CLASS + '[' + HAS_LIGHT_ATTRIBUTE + '] > div.' + LIGHT_COPY_CLASS);
    for (var index = 0; index < copies.length; index++) {
      var holder = parentOf.call(copies[index]);
      var replacement = createElement.call(doc, 'div');
      setClassName.call(replacement, DIAGRAM_CLASS);
      setInnerHtml.call(replacement, getInnerHtml.call(copies[index]));
      replaceWith.call(holder, replacement);
    }

    // 줄 번호는 화면에서 줄을 찾는 데만 쓴다 — 내보낸 파일에는 남기지 않는다 (01 F-35)
    var marked = querySelectorAll.call(clone, '[' + LINE_ATTRIBUTE + ']');
    for (var markedIndex = 0; markedIndex < marked.length; markedIndex++) {
      removeAttribute.call(marked[markedIndex], LINE_ATTRIBUTE);
    }

    return getInnerHtml.call(clone);
  }

  function ensureCopyButton() {
    if (copyButton) {
      return copyButton;
    }

    copyButton = createElement.call(doc, 'button');
    setAttribute.call(copyButton, 'type', 'button');
    setClassName.call(copyButton, COPY_BUTTON_CLASS);
    setAttribute.call(copyButton, 'data-label', COPY_LABEL);
    setAttribute.call(copyButton, 'aria-label', COPY_ARIA_LABEL);
    appendChild.call(bodyOf.call(doc), copyButton);
    return copyButton;
  }

  // 마우스가 지나는 요소에서 코드 블록을 찾는다. Mermaid 원문 블록(그림이 되기 전·그리지 못한 것)은 대상이 아니다
  function codeBlockAt(target) {
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content || !(target instanceof Node) || nodeTypeOf.call(target) !== Node.ELEMENT_NODE) {
      return null;
    }

    var pre = closest.call(target, 'pre');
    if (!pre || !containsNode.call(content, pre) || querySelectorAll.call(pre, ':scope > code.language-mermaid').length > 0) {
      return null;
    }

    return pre;
  }

  function showCopyButton(pre) {
    var button = ensureCopyButton();
    if (copyTarget !== pre && !copyFeedback) {
      setAttribute.call(button, 'data-label', COPY_LABEL);
    }

    copyTarget = pre;
    var rect = getRect.call(pre);
    var top = rect.top + window.scrollY + COPY_INSET_PX;
    var right = rect.right + window.scrollX - COPY_INSET_PX;
    setAttribute.call(button, 'style', 'top:' + top + 'px;left:' + right + 'px');
    setAttribute.call(button, 'data-visible', '');
  }

  function hideCopyButton() {
    copyTarget = null;
    if (copyButton) {
      removeAttribute.call(copyButton, 'data-visible');
    }
  }

  function onCopyHover(event) {
    var target = event.target;
    if (copyButton && target === copyButton) {
      return;
    }

    var pre = codeBlockAt(target);
    if (pre) {
      showCopyButton(pre);
    } else if (copyTarget) {
      hideCopyButton();
    }
  }

  // 클립보드 API가 안 되면(포커스·권한) 숨긴 입력란을 골라 복사 명령으로 한 번 더 한다
  async function copyText(text) {
    try {
      await navigator.clipboard.writeText(text);
      return true;
    } catch (error) {
      var area = createElement.call(doc, 'textarea');
      setValue.call(area, text);
      setAttribute.call(area, 'style', 'position:fixed;left:-9999px;top:0;opacity:0');
      appendChild.call(rootElement, area);
      try {
        selectText.call(area);
        return execCommand.call(doc, 'copy') === true;
      } catch (fallbackError) {
        return false;
      } finally {
        removeElement.call(area);
      }
    }
  }

  // 보이는 글자(innerText)를 복사한다 — 문서가 CSS로 숨긴 글자가 클립보드에 몰래 섞이지 않게. 끝 줄바꿈 하나는 뺀다
  async function onCopyClick(event) {
    if (!copyButton || event.target !== copyButton || !copyTarget) {
      return;
    }

    event.preventDefault();
    var code = querySelectorAll.call(copyTarget, ':scope > code');
    var text = innerTextOf.call(code.length > 0 ? code[0] : copyTarget);
    if (text.length > 0 && text.charAt(text.length - 1) === '\n') {
      text = text.substring(0, text.length - 1);
    }

    var copied = await copyText(text);
    setAttribute.call(copyButton, 'data-label', copied ? COPY_DONE_LABEL : COPY_FAILED_LABEL);
    setAttribute.call(copyButton, 'data-state', copied ? 'done' : 'failed');
    clearTimeout(copyFeedback);
    copyFeedback = setTimeout(function () {
      copyFeedback = 0;
      setAttribute.call(copyButton, 'data-label', COPY_LABEL);
      removeAttribute.call(copyButton, 'data-state');
    }, COPY_FEEDBACK_MS);
  }

  function ensureImageZoom() {
    if (zoomOverlay) {
      return zoomOverlay;
    }

    zoomOverlay = createElement.call(doc, 'div');
    setClassName.call(zoomOverlay, ZOOM_CLASS);
    zoomImage = createElement.call(doc, 'img');
    setAttribute.call(zoomImage, 'draggable', 'false');
    appendChild.call(zoomOverlay, zoomImage);
    appendChild.call(bodyOf.call(doc), zoomOverlay);
    listen.call(zoomOverlay, 'wheel', onZoomWheel, { passive: false });
    listen.call(zoomImage, 'pointerdown', onZoomPointerDown);
    listen.call(zoomImage, 'pointermove', onZoomPointerMove);
    listen.call(zoomImage, 'pointerup', onZoomPointerEnd);
    listen.call(zoomImage, 'pointercancel', onZoomPointerEnd);
    listen.call(zoomImage, 'dblclick', onZoomDoubleClick);
    return zoomOverlay;
  }

  function isZoomVisible() {
    return zoomOverlay !== null && getAttribute.call(zoomOverlay, 'data-visible') !== null;
  }

  function hideImageZoom() {
    if (zoomOverlay) {
      removeAttribute.call(zoomOverlay, 'data-visible');
      removeAttribute.call(zoomOverlay, 'data-dragging');
      zoomDrag = null;

      // 빈 주소를 넣으면 문서 위치를 읽으러 간다 — 속성을 지운다
      removeAttribute.call(zoomImage, 'src');
    }
  }

  function drawZoom() {
    setAttribute.call(zoomImage, 'style', 'width:' + zoomWidth + 'px;height:' + zoomHeight + 'px;transform:translate('
      + zoomX + 'px,' + zoomY + 'px) scale(' + zoomScale + ')');
  }

  function fitScale() {
    var width = Math.max(1, window.innerWidth - 2 * ZOOM_PADDING_PX);
    var height = Math.max(1, window.innerHeight - 2 * ZOOM_PADDING_PX);
    return Math.min(width / zoomWidth, height / zoomHeight);
  }

  // 그 배율로 화면 가운데에 둔다
  function centerZoom(scale) {
    zoomScale = scale;
    zoomX = (window.innerWidth - zoomWidth * scale) / 2;
    zoomY = (window.innerHeight - zoomHeight * scale) / 2;
    drawZoom();
  }

  // 화면의 점(pointX, pointY)이 그림의 같은 곳에 머물게 배율을 바꾼다
  function zoomAt(scale, pointX, pointY) {
    var fit = fitScale();
    var bounded = Math.min(Math.max(scale, fit * ZOOM_MIN_OF_FIT), Math.max(fit, 1) * ZOOM_MAX_OF_LARGER);
    zoomX = pointX - (pointX - zoomX) * (bounded / zoomScale);
    zoomY = pointY - (pointY - zoomY) * (bounded / zoomScale);
    zoomScale = bounded;
    drawZoom();
  }

  // 휠: 포인터 자리를 중심으로 한 칸에 ZOOM_STEP배. 뒤 문서는 스크롤되지 않게 막는다
  function onZoomWheel(event) {
    // Ctrl+휠은 앱 줌(01 F-06)이다 — 크게 보기 확대로 가로채지 않는다
    if (event.ctrlKey) {
      return;
    }

    event.preventDefault();
    if (event.deltaY !== 0) {
      // 줄·쪽 단위로 오는 휠은 한 칸으로 본다
      var notches = event.deltaMode === 0 ? event.deltaY / WHEEL_NOTCH : Math.sign(event.deltaY);
      zoomAt(zoomScale * Math.pow(ZOOM_STEP, -notches), event.clientX, event.clientY);
    }
  }

  function onZoomPointerDown(event) {
    if (event.button !== 0) {
      return;
    }

    event.preventDefault();
    zoomDragMoved = false;
    zoomDrag = { pointerId: event.pointerId, startX: event.clientX, startY: event.clientY, originX: zoomX, originY: zoomY };
    setPointerCapture.call(zoomImage, event.pointerId);
    setAttribute.call(zoomOverlay, 'data-dragging', '');
  }

  function onZoomPointerMove(event) {
    if (!zoomDrag || event.pointerId !== zoomDrag.pointerId) {
      return;
    }

    var deltaX = event.clientX - zoomDrag.startX;
    var deltaY = event.clientY - zoomDrag.startY;
    if (!zoomDragMoved && Math.abs(deltaX) <= ZOOM_DRAG_THRESHOLD_PX && Math.abs(deltaY) <= ZOOM_DRAG_THRESHOLD_PX) {
      return;
    }

    zoomDragMoved = true;
    zoomX = zoomDrag.originX + deltaX;
    zoomY = zoomDrag.originY + deltaY;
    drawZoom();
  }

  // 포인터 잡기는 버튼을 떼면 브라우저가 푼다
  function onZoomPointerEnd(event) {
    if (zoomDrag && event.pointerId === zoomDrag.pointerId) {
      zoomDrag = null;
      removeAttribute.call(zoomOverlay, 'data-dragging');

      // 취소된 끌기 뒤에는 클릭이 오지 않는다 — 다음 바탕 클릭이 닫기로 먹히게 끌기 표시를 지운다
      if (event.type === 'pointercancel') {
        zoomDragMoved = false;
      }
    }
  }

  // 더블클릭: 화면 맞춤이면 원래 크기(누른 자리 중심), 아니면 화면 맞춤
  function onZoomDoubleClick(event) {
    event.preventDefault();
    var fit = fitScale();
    if (Math.abs(zoomScale - fit) < 1e-6) {
      zoomAt(1, event.clientX, event.clientY);
    } else {
      centerZoom(fit);
    }
  }

  function onZoomResize() {
    if (isZoomVisible()) {
      centerZoom(fitScale());
    }
  }

  // 본문의 그림을 누르면 크게 보인다. 링크 안의 그림은 링크가 먼저다. 읽지 못한 그림(깨진 그림)은 열지 않는다.
  // 열려 있으면 바탕을 누를 때만 닫는다 — 그림 위 클릭과 끌기(끝난 자리가 바탕이어도)는 닫지 않는다 (2026-12-08 사용자 결정)
  function onImageClick(event) {
    if (isZoomVisible()) {
      // 크게 보기의 클릭이다 — 뒤에 있는 다른 처리기(복사 단추 등)가 같은 클릭을 받지 않게 한다
      event.preventDefault();
      event.stopImmediatePropagation();
      var wasDrag = zoomDragMoved;
      zoomDragMoved = false;
      if (!wasDrag && event.target === zoomOverlay) {
        hideImageZoom();
      }

      return;
    }

    var target = event.target;
    var content = getElementById.call(doc, CONTENT_ID);
    if (event.button !== 0 || event.ctrlKey || event.shiftKey || event.altKey || event.metaKey
      || !content || !(target instanceof HTMLImageElement) || !containsNode.call(content, target)
      || closest.call(target, 'a[href], button, summary') || !completeOf.call(target) || !(naturalWidthOf.call(target) > 0)) {
      return;
    }

    event.preventDefault();
    var overlay = ensureImageZoom();
    zoomWidth = naturalWidthOf.call(target);
    zoomHeight = Math.max(1, naturalHeightOf.call(target));
    zoomDragMoved = false;
    setImageSrc.call(zoomImage, currentSrcOf.call(target));
    setImageAlt.call(zoomImage, getImageAlt.call(target));
    centerZoom(fitScale());
    setAttribute.call(overlay, 'data-visible', '');
  }

  function onZoomKey(event) {
    if (event.key === 'Escape' && isZoomVisible()) {
      event.stopPropagation();
      hideImageZoom();
    }
  }

  // 원본의 line번 줄(1부터)이 든 블록을 화면 가운데쯤에 보여 준다 (01 F-35, 02 §17.25). 줄 번호가 line 이하인 블록 중 가장 큰 것이
  // 그 줄이 든 블록이다 — 문서 순서대로 커진다고 가정하지 않는다(각주는 정의가 어디 있든 문서 끝에 그려진다).
  // 그런 블록이 없으면 비율로 스크롤한다.
  // 본문의 원시 HTML이 data-line을 달고 있으면 엉뚱한 곳으로 갈 수 있다 — 스크롤 위치만 틀릴 뿐이다
  function scrollToLine(line, fallbackRatio) {
    cancelRestore();
    var content = getElementById.call(doc, CONTENT_ID);
    var entries = content ? lineIndexOf(content).all : [];
    var found = lastAtOrBefore(entries, line);
    if (found >= 0) {
      scrollIntoView.call(entries[found].element, { block: 'center' });
      return;
    }

    window.scrollTo(0, fallbackRatio * Math.max(0, rootElement.scrollHeight - window.innerHeight));
  }

  // 각주는 정의가 원본 어디에 있든 문서 끝에 그려진다 — 편집기를 따라갈 때 세면 그 줄에서 문서 끝으로 튄다
  var FOOTNOTES_SELECTOR = '.footnotes';

  // 줄 번호를 단 블록의 목록. 편집기 스크롤 동기화가 스크롤할 때마다 불리므로 블록을 매번 모아 훑지 않고, 본문이 바뀔 때만 다시 모은다(02 §17.26).
  // 본문이 바뀌는 길(본문 넣기, 다이어그램이 코드 블록을 바꿈 등)을 하나하나 챙기지 않게 DOM 변경 감시로 버린다
  var lineIndex = null;     // { content, all, flow } — 항목은 { line, element }, 줄 번호 순(같으면 문서 순)
  var lineIndexObserver = null;

  function invalidateLineIndex() {
    lineIndex = null;
  }

  function lineIndexOf(content) {
    if (lineIndex && lineIndex.content === content) {
      return lineIndex;
    }

    var index = buildLineIndex(content);
    if (typeof MutationObserverType !== 'function') {
      // 감시할 수 없으면 기억하지 않는다 — 낡은 목록으로 엉뚱한 곳에 가느니 매번 모은다
      return index;
    }

    if (!lineIndexObserver) {
      lineIndexObserver = new MutationObserverType(invalidateLineIndex);
    }

    lineIndexObserver.disconnect();
    lineIndexObserver.observe(content, { childList: true, subtree: true, attributes: true, attributeFilter: [LINE_ATTRIBUTE] });
    lineIndex = index;
    return index;
  }

  // all: 모든 블록(검색 결과로 가기). flow: 각주를 뺀 블록(편집기 따라가기).
  // 숫자가 아닌 값(본문의 원시 HTML이 단 것)·음수는 뺀다 — 예전에 블록마다 비교하던 때와 같은 결과다
  function buildLineIndex(content) {
    var all = [];
    var flow = [];
    var blocks = querySelectorAll.call(content, '[' + LINE_ATTRIBUTE + ']');
    for (var index = 0; index < blocks.length; index++) {
      var blockLine = parseInt(getAttribute.call(blocks[index], LINE_ATTRIBUTE), 10);
      if (!(blockLine >= 0)) {
        continue;
      }

      var entry = { line: blockLine, element: blocks[index] };
      all.push(entry);
      if (!closest.call(blocks[index], FOOTNOTES_SELECTOR)) {
        flow.push(entry);
      }
    }

    // 정렬은 안정적이라 줄이 같은 블록은 문서 순서를 지킨다
    all.sort(byLine);
    flow.sort(byLine);
    return { content: content, all: all, flow: flow };
  }

  function byLine(left, right) {
    return left.line - right.line;
  }

  // 줄 번호가 line 이하인 마지막 항목(줄이 같으면 문서에서 뒤의 것)의 자리. 없으면 -1
  function lastAtOrBefore(entries, line) {
    var low = 0;
    var high = entries.length - 1;
    var found = -1;
    while (low <= high) {
      var middle = (low + high) >> 1;
      if (entries[middle].line <= line) {
        found = middle;
        low = middle + 1;
      } else {
        high = middle - 1;
      }
    }

    return found;
  }

  // 편집기의 맨 위 줄(line, 1부터, 줄 안의 위치는 소수)이 미리보기의 맨 위에 오게 스크롤한다 (01 F-36, 02 §17.26).
  // 그 줄을 사이에 둔 두 블록의 위치를 줄 번호로 나눠 잡는다 — 여러 줄짜리 문단·코드 블록 안에서도 부드럽게 따라간다.
  // 편집기가 맨 위·맨 아래면(ratio 0·1) 미리보기도 끝까지 간다. 줄 번호를 단 블록이 없으면 비율로 스크롤한다
  function syncToLine(line, totalLines, ratio) {
    cancelRestore();
    var scrollable = Math.max(0, rootElement.scrollHeight - window.innerHeight);
    if (ratio <= 0 || ratio >= 1) {
      window.scrollTo(0, ratio >= 1 ? scrollable : 0);
      return;
    }

    // line 이하에서 가장 큰 줄(같으면 문서에서 뒤)과, line보다 큰 것 중 가장 작은 줄(같으면 문서에서 앞)의 블록
    var content = getElementById.call(doc, CONTENT_ID);
    var entries = content ? lineIndexOf(content).flow : [];
    var found = lastAtOrBefore(entries, line);
    var before = found >= 0 ? entries[found].element : null;
    var beforeLine = found >= 0 ? entries[found].line : 0;
    var after = found + 1 < entries.length ? entries[found + 1].element : null;
    var afterLine = after ? entries[found + 1].line : Infinity;

    if (!before && !after) {
      window.scrollTo(0, ratio * scrollable);
      return;
    }

    // 첫 블록보다 앞이면 문서 처음부터, 마지막 블록 안이면 문서 끝까지를 나눈다
    var scrollY = window.scrollY;
    var startLine = before ? beforeLine : 1;
    var startTop = before ? getRect.call(before).top + scrollY : 0;
    var endLine = after ? afterLine : Math.max(totalLines, line) + 1;
    var endTop = after ? getRect.call(after).top + scrollY : rootElement.scrollHeight;
    var progress = endLine > startLine ? (line - startLine) / (endLine - startLine) : 0;
    window.scrollTo(0, startTop + progress * (endTop - startTop));
  }

  // 탭을 오갈 때 보던 곳 (01 F-54, 02 §17.36). 픽셀 위치만 기억하면 그림·다이어그램이 늦게 그려질 때 어긋나므로
  // 화면 맨 위에 걸친 블록의 원본 줄과 그 블록 안으로 내려간 거리로 기억한다. 되돌린 뒤 그림이 그려져 밀리면 잠시 다시 맞춘다 —
  // 사용자가 그사이 스크롤했으면 그만둔다
  var RESTORE_FOLLOW_MS = 3000;
  var restoreTarget = null;  // { line, offset, ratio }
  var restoreUntil = 0;
  var restoredY = 0;

  // 답의 칸 나눔(ViewerScrollPosition과 같다)
  var POSITION_SEPARATOR = '\n';

  function formatScrollPosition(line, offset, ratio) {
    return [line, offset, ratio].join(POSITION_SEPARATOR);
  }

  // 숨긴 요소(display:none, 닫힌 details 안)는 크기가 0인 사각형을 준다 — 보던 곳으로 고르지 않는다(리뷰 2026-12-08)
  function isRendered(rect) {
    return rect.width > 0 || rect.height > 0;
  }

  // "줄", "블록 안 거리(px)", "비율"을 줄바꿈으로 이은 글. 맨 위면 줄 0·비율 0, 맨 아래면 비율 1.
  // 블록은 문서 순서라 위쪽 끝이 거의 커지는 차례다 — 모든 블록을 재지 않고 둘로 나눠 찾는다(큰 문서에서도 탭 옮기기가 느려지지 않게)
  function scrollPosition() {
    var scrollY = window.scrollY;
    var scrollable = Math.max(0, rootElement.scrollHeight - window.innerHeight);
    if (scrollY <= 0) {
      return formatScrollPosition(0, 0, 0);
    }

    if (scrollY >= scrollable - BOTTOM_TOLERANCE) {
      return formatScrollPosition(0, 0, 1);
    }

    var ratio = scrollable > 0 ? scrollY / scrollable : 0;
    var content = getElementById.call(doc, CONTENT_ID);
    var blocks = content ? querySelectorAll.call(content, '[' + LINE_ATTRIBUTE + ']') : [];
    var low = 0;
    var high = blocks.length - 1;
    var found = -1;
    while (low <= high) {
      var middle = (low + high) >> 1;
      if (getRect.call(blocks[middle]).top <= 0) {
        found = middle;
        low = middle + 1;
      } else {
        high = middle - 1;
      }
    }

    // 찾은 곳에서 앞으로 가며 보이는 블록, 숫자 줄 번호(본문의 원시 HTML이 단 값이 아닌 것)를 고른다
    for (var index = found; index >= 0; index--) {
      var rect = getRect.call(blocks[index]);
      var blockLine = parseInt(getAttribute.call(blocks[index], LINE_ATTRIBUTE), 10);
      if (blockLine > 0 && rect.top <= 0 && isRendered(rect)) {
        return formatScrollPosition(blockLine, Math.round(-rect.top), ratio);
      }
    }

    return formatScrollPosition(0, 0, ratio);
  }

  // 되돌릴 블록 — 한 번 찾으면 기억해 다시 맞출 때 문서를 훑지 않는다
  function restoreElement(target) {
    if (target.element && containsNode.call(rootElement, target.element)) {
      return target.element;
    }

    var content = getElementById.call(doc, CONTENT_ID);
    var blocks = content ? querySelectorAll.call(content, '[' + LINE_ATTRIBUTE + '="' + target.line + '"]') : [];
    for (var index = 0; index < blocks.length; index++) {
      if (isRendered(getRect.call(blocks[index]))) {
        target.element = blocks[index];
        return target.element;
      }
    }

    return null;
  }

  function applyRestore() {
    var target = restoreTarget;
    var scrollable = Math.max(0, rootElement.scrollHeight - window.innerHeight);
    var y = target.ratio * scrollable;
    var element = target.line > 0 && target.ratio < 1 ? restoreElement(target) : null;
    if (element) {
      y = getRect.call(element).top + window.scrollY + target.offset;
    }

    window.scrollTo(0, y);
    restoredY = window.scrollY;
  }

  // 본문이 바뀌었거나 다른 곳으로 스크롤하라는 요청이 왔다 — 앞서 되돌리던 자리를 더 따라가지 않는다
  function cancelRestore() {
    restoreTarget = null;
  }

  function restoreScrollPosition(line, offset, ratio) {
    restoreTarget = { line: line, offset: offset, ratio: ratio, element: null };
    restoreUntil = Date.now() + RESTORE_FOLLOW_MS;
    applyRestore();
  }

  // 그림을 읽었거나 다이어그램을 그려 높이가 바뀌었을 때 부른다. 그림이 한꺼번에 많이 읽혀도 한 화면에 한 번만 맞춘다
  var followScheduled = false;

  function followRestore() {
    if (!restoreTarget || followScheduled) {
      return;
    }

    followScheduled = true;
    window.requestAnimationFrame(function () {
      followScheduled = false;
      if (!restoreTarget) {
        return;
      }

      if (Date.now() > restoreUntil || Math.abs(window.scrollY - restoredY) > 1) {
        restoreTarget = null;
        return;
      }

      applyRestore();
    });
  }

  // 화면 맨 위에서 이만큼(px) 안에 든 제목까지를 "지나온 제목"으로 본다 — 제목이 맨 위에 딱 닿기 전에도 그 절을 읽는 중이다
  var READING_OFFSET = 80;
  var HEADING_SELECTOR = 'h1[id],h2[id],h3[id],h4[id],h5[id],h6[id]';

  // 문서의 맨 아래로 본다는 허용 오차(px) — 배율에 따라 스크롤 위치가 소수로 나온다
  var BOTTOM_TOLERANCE = 2;

  // 지금 읽는 곳: "스크롤 위치\n제목 id" (01 F-37, 02 §17.27). 앱이 주기적으로 물어 목차에 표시한다 — 웹 메시지는 꺼져 있다.
  // 지나온 제목 중 마지막이 읽는 절이다. 첫 제목보다 위면 id가 비어 있다.
  // 맨 아래까지 내리면 마지막 제목으로 본다 — 끝의 짧은 절은 제목이 맨 위까지 올라오지 못한다
  function readingPosition() {
    var content = getElementById.call(doc, CONTENT_ID);
    var scrollY = window.scrollY;
    var id = '';
    var headings = content ? querySelectorAll.call(content, HEADING_SELECTOR) : [];
    if (headings.length > 0 && scrollY > 0 && scrollY + window.innerHeight >= rootElement.scrollHeight - BOTTOM_TOLERANCE) {
      id = getAttribute.call(headings[headings.length - 1], 'id');
    } else {
      for (var index = 0; index < headings.length && getRect.call(headings[index]).top <= READING_OFFSET; index++) {
        id = getAttribute.call(headings[index], 'id');
      }
    }

    return Math.round(scrollY) + '\n' + id;
  }

  // 본문에서 term이 나오는 곳을 모두 칠한다. DOM을 바꾸지 않는 방식(CSS Custom Highlight)이라 스크롤·선택·그림을 건드리지 않는다.
  // 글자 조각(텍스트 노드) 하나 안에서만 찾는다 — 굵게 등으로 나뉜 말은 칠하지 못한다
  function highlightText(term, matchCase) {
    if (!window.CSS || !CSS.highlights || typeof Highlight !== 'function') {
      return;
    }

    CSS.highlights.delete(FIND_HIGHLIGHT);
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content || typeof term !== 'string' || term.length === 0) {
      return;
    }

    var needle = matchCase ? term : term.toLowerCase();
    var walker = createTreeWalker.call(doc, content, NodeFilter.SHOW_TEXT);
    var highlight = new Highlight();
    var count = 0;
    for (var node = walker.nextNode(); node && count < FIND_HIGHLIGHT_LIMIT; node = walker.nextNode()) {
      var text = matchCase ? node.data : node.data.toLowerCase();

      // 소문자로 바꾸면 길이가 달라지는 글자가 있다 — 위치가 어긋나므로 그런 조각은 건너뛴다
      if (text.length !== node.data.length) {
        continue;
      }

      for (var at = text.indexOf(needle); at >= 0 && count < FIND_HIGHLIGHT_LIMIT; at = text.indexOf(needle, at + needle.length)) {
        var range = new Range();
        range.setStart(node, at);
        range.setEnd(node, at + needle.length);
        highlight.add(range);
        count++;
      }
    }

    if (count > 0) {
      CSS.highlights.set(FIND_HIGHLIGHT, highlight);
    }
  }

  // 편집 미리보기: 본문을 통째로 바꾸지 않고 바뀐 블록만 바꾼다 (01 F-09, 02 §17.26). 입력할 때마다 모든 블록을 다시 만들면 큰 문서에서
  // 레이아웃·그림 디코딩·다이어그램 다시 넣기를 모두 다시 해 느렸다. 본문 바로 아래의 노드를 앞·뒤에서부터 견주어 같은 것은 그대로 두고 가운데만 바꾼다.
  // 위에서 줄을 더하면 뒤 블록의 줄 번호(data-line)가 모두 바뀌므로, 줄 번호는 빼고 견준 뒤 남긴 블록의 줄 번호만 고친다.
  // 결과 DOM은 새 본문을 통째로 넣은 것과 같다(다이어그램처럼 이 파일이 바꿔 둔 블록은 그대로 둔다)
  var LINE_ATTRIBUTE_PATTERN = / data-line="[^"]*"/g;
  var blockKeys = new WeakMap(); // 본문 바로 아래 노드 → 넣을 때의 HTML에서 줄 번호를 뺀 것

  function keyOf(node) {
    if (nodeTypeOf.call(node) !== Node.ELEMENT_NODE) {
      return '#' + nodeTypeOf.call(node) + ':' + textContentOf.call(node);
    }

    return getOuterHtml.call(node).replace(LINE_ATTRIBUTE_PATTERN, '');
  }

  // 통째로 넣은 본문(문서 열기)의 노드는 열쇠가 없다 — 지금 모양으로 만든다. 이 파일이 바꿔 둔 블록은 새 본문과 달라 한 번 바뀐다
  function storedKeyOf(node) {
    var key = blockKeys.get(node);
    if (typeof key !== 'string') {
      key = keyOf(node);
      blockKeys.set(node, key);
    }

    return key;
  }

  function lineCarriersOf(node) {
    if (nodeTypeOf.call(node) !== Node.ELEMENT_NODE) {
      return [];
    }

    var carriers = Array.prototype.slice.call(querySelectorAll.call(node, '[' + LINE_ATTRIBUTE + ']'));
    if (getAttribute.call(node, LINE_ATTRIBUTE) !== null) {
      carriers.unshift(node);
    }

    return carriers;
  }

  // 남길 블록의 줄 번호를 새 것으로 맞춘다. 모양이 달라 맞출 수 없으면(이 파일이 안을 바꾼 블록) false — 그 블록은 새 것으로 바꾼다.
  // 줄 번호를 단 곳이 하나도 없으면(다이어그램으로 바꾼 코드 블록) 그대로 둔다 — 그림을 다시 넣지 않게
  function syncLines(kept, fresh) {
    var olds = lineCarriersOf(kept);
    if (olds.length === 0) {
      return true;
    }

    var news = lineCarriersOf(fresh);
    if (olds.length !== news.length) {
      return false;
    }

    for (var index = 0; index < olds.length; index++) {
      var line = getAttribute.call(news[index], LINE_ATTRIBUTE);
      if (getAttribute.call(olds[index], LINE_ATTRIBUTE) !== line) {
        setAttribute.call(olds[index], LINE_ATTRIBUTE, line);
      }
    }

    return true;
  }

  // 본문에 남은 노드(남긴 것 또는 바꿔 넣은 것)를 돌려준다
  function keepOrReplace(content, kept, fresh, key) {
    if (syncLines(kept, fresh)) {
      return kept;
    }

    replaceChild.call(content, fresh, kept);
    blockKeys.set(fresh, key);
    return fresh;
  }

  function updateBody(html) {
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content) {
      return;
    }

    // template 안은 그림을 읽거나 스크립트를 돌리지 않는다 — 실제로 넣는 블록만 읽힌다
    var template = createElement.call(doc, 'template');
    setInnerHtml.call(template, html);
    var olds = Array.prototype.slice.call(childNodesOf.call(content));
    var news = Array.prototype.slice.call(childNodesOf.call(templateContentOf.call(template)));
    var newKeys = news.map(keyOf);

    var head = 0;
    var limit = Math.min(olds.length, news.length);
    while (head < limit && storedKeyOf(olds[head]) === newKeys[head]) {
      keepOrReplace(content, olds[head], news[head], newKeys[head]);
      head++;
    }

    // 가운데의 새 블록은 뒤쪽에서 남긴 블록 중 맨 앞의 것 앞에 넣는다(없으면 끝에)
    var tail = 0;
    var anchor = null;
    while (tail < limit - head && storedKeyOf(olds[olds.length - 1 - tail]) === newKeys[news.length - 1 - tail]) {
      anchor = keepOrReplace(content, olds[olds.length - 1 - tail], news[news.length - 1 - tail], newKeys[news.length - 1 - tail]);
      tail++;
    }

    // 가운데: 옛 것을 지우고 새 것을 그 자리에 넣는다
    for (var oldIndex = head; oldIndex < olds.length - tail; oldIndex++) {
      removeChild.call(content, olds[oldIndex]);
    }

    for (var newIndex = head; newIndex < news.length - tail; newIndex++) {
      insertBefore.call(content, news[newIndex], anchor);
      blockKeys.set(news[newIndex], newKeys[newIndex]);
    }
  }

  function renderDiagrams() {
    var mine = ++generation;

    // 본문을 넣은 직후 같은 스크립트 안에서 불린다 — 감시 알림(마이크로태스크)을 기다리지 않고 줄 목록을 버린다
    invalidateLineIndex();
    var content = getElementById.call(doc, CONTENT_ID);
    if (!content) {
      return;
    }

    // 본문이나 테마가 바뀌었다 — 단추가 붙어 있던 블록은 없어졌거나 자리가 바뀌었다. 크게 보던 그림도, 되돌리던 자리도 다른 문서의 것이다.
    // 탭으로 돌아올 때는 앱이 본문을 넣은(여기) 뒤에 되돌리기를 부르므로 그쪽은 지워지지 않는다
    hideCopyButton();
    hideImageZoom();
    cancelRestore();

    var theme = currentTheme();
    var targets = collectTargets(content, theme);
    var pending = [];

    // 이미 그려 본 그림은 이 호출 안에서 바로 바꾼다 — 화면이 한 번 그려지기 전이라 코드 블록이 잠깐 보였다 사라지지 않는다
    for (var index = 0; index < targets.length; index++) {
      var cached = cache.get(theme + '\n' + targets[index].source);
      if (typeof cached === 'string') {
        show(targets[index].element, targets[index].source, cached, theme);
      } else {
        pending.push(targets[index]);
      }
    }

    if (pending.length > 0) {
      // 불러오기 실패는 여기서 끝낸다 — 코드 블록이 원문 그대로 남는다
      enqueue(function () {
        return renderPending(pending, theme, mine).catch(function () { });
      }).then(followRestore);
    }
  }

  // 마우스의 뒤로·앞으로 버튼 (01 F-32, 02 §17.22). 문서 영역은 앱 창과 다른 프로세스의 창이라 앱이 이 버튼을 받지 못한다.
  // 웹 메시지는 꺼져 있으므로 링크와 같은 길로 알린다 — 앱이 이 주소로 가는 탐색을 가로채 뒤로·앞으로를 실행한다(주소는 AppConstants와 같아야 한다).
  var HISTORY_URLS = { 3: 'https://appassets.example/history/back', 4: 'https://appassets.example/history/forward' };
  var listen = EventTarget.prototype.addEventListener;

  function onHistoryButton(event) {
    var url = HISTORY_URLS[event.button];
    if (!url) {
      return;
    }

    // 브라우저가 스스로 뒤로·앞으로 가지 않게 막는다
    event.preventDefault();
    if (event.type === 'mouseup') {
      window.location.assign(url);
    }
  }

  listen.call(window, 'mousedown', onHistoryButton, true);
  listen.call(window, 'mouseup', onHistoryButton, true);
  listen.call(window, 'click', onCopyClick, true);
  listen.call(window, 'click', onImageClick, true);
  listen.call(window, 'keydown', onZoomKey, true);
  listen.call(window, 'resize', onZoomResize, { passive: true });

  // 그림 읽기(load)는 거품이 오르지 않는다 — 캡처로 받는다 (01 F-54)
  listen.call(window, 'load', followRestore, true);
  listen.call(window, 'mouseover', onCopyHover, { capture: true, passive: true });
  listen.call(window, 'resize', hideCopyButton, { passive: true });

  // 마우스가 문서 영역 밖으로 나가면 숨긴다(나갈 때는 mouseover가 오지 않는다)
  listen.call(rootElement, 'mouseleave', hideCopyButton, { passive: true });

  // 본문의 이름 있는 요소(<img name="mdfv">)가 덮지 못하게 바꿀 수 없는 속성으로 둔다
  Object.defineProperty(window, 'mdfv', {
    value: Object.freeze({ renderDiagrams: renderDiagrams, updateBody: updateBody, prepareOutput: prepareOutput, isOutputReady: isOutputReady, exportHtml: exportHtml, scrollToLine: scrollToLine, syncToLine: syncToLine, readingPosition: readingPosition, scrollPosition: scrollPosition, restoreScrollPosition: restoreScrollPosition, highlightText: highlightText }),
    writable: false,
    configurable: false,
    enumerable: false
  });
})();
