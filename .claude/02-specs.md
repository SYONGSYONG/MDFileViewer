# 02. 기술 명세 — 어떻게 만드는가

## 1. 기술 스택

| 구분 | 선택 | 비고 |
|------|------|------|
| 런타임 | .NET 10 (LTS) | 로컬 SDK 10.0.403 확인 (2026-11-17) |
| UI | WPF (`net10.0-windows`, `UseWPF`) | |
| 문서 표시 | WebView2 (`Microsoft.Web.WebView2`) | 로컬 WebView2 Runtime 157.0.4341.46 확인 (2026-11-17) |
| Markdown → HTML | Markdig | |
| 편집기 | AvalonEdit | |
| 설정 직렬화 | `System.Text.Json` | BCL, 추가 패키지 없음 |
| MVVM 기반 | 직접 구현 (`ObservableObject`, `RelayCommand`, `AsyncRelayCommand`) | 추가 패키지 없음 |
| 테스트 | xUnit (단위·통합), FlaUI (E2E) | 승인 (2026-11-17, §2) |

## 2. 의존성

새 패키지는 승인을 받은 뒤에만 추가한다. 버전은 2026-11-17 설치 시점의 최신 안정판으로 고정했다(Phase 1-3).

| 패키지 | 버전 | 사용 프로젝트 | 용도 | 상태 |
|--------|------|---------------|------|------|
| `Markdig` | 1.6.0 | Core | Markdown → HTML | ✅ 승인 (2026-11-17) |
| `TextMateSharp` | 2.0.5 | Core | 코드 블록 구문 색상 — TextMate 문법 토큰화 (§17.13) | ✅ 승인 (2026-11-22) |
| `TextMateSharp.Grammars` | 2.0.5 | Core | 위 토큰화에 쓰는 문법 64개 (VS Code와 같은 문법) | ✅ 승인 (2026-11-22) |
| `Microsoft.Web.WebView2` | 1.0.4314.35 | App | 문서 표시 | ✅ 승인 (2026-11-17) |
| `AvalonEdit` | 6.3.1.120 | App | 편집기, 구문 강조, 찾기 패널 | ✅ 승인 (2026-11-17) |
| `xunit` | 2.9.3 | Core.Tests, E2ETests | 단위·통합·E2E 테스트 | ✅ 승인 (2026-11-17) |
| `xunit.runner.visualstudio` | 4.0.1 | Core.Tests, E2ETests | `dotnet test`용 실행기 | ✅ 승인 (2026-11-17) |
| `Microsoft.NET.Test.Sdk` | 18.12.0 | Core.Tests, E2ETests | `dotnet test` 실행 | ✅ 승인 (2026-11-17) |
| `coverlet.collector` | 10.1.1 | Core.Tests | 커버리지 수집 (80% 확인) | ✅ 승인 (2026-11-17) |
| `FlaUI.UIA3` | 5.0.0 | E2ETests | UI 자동화 E2E | ✅ 승인 (2026-11-17) |

**내장 스크립트 라이브러리 (NuGet이 아니라 파일로 넣는다)**

| 라이브러리 | 버전 | 넣는 곳 | 용도 | 상태 |
|------------|------|---------|------|------|
| `mermaid` | 11.17.2 | Core `Resources/mermaid.min.js` (npm 패키지의 `dist/mermaid.min.js` 그대로, 3,572,661바이트) | 문서의 Mermaid 다이어그램 그리기 (§17.16) | ✅ 승인 (2026-11-22) |

- 12.x를 쓰지 않는 이유: 12.3.0의 단일 파일에는 `elkjs`(EPL-2.0 OR GPL-3.0)가 묶여 있다. 11.17.2의 단일 파일에는 ELK가 없고,
  묶인 구성 요소는 MIT·ISC·BSD-3-Clause·Apache-2.0(DOMPurify, MPL-2.0과 택일)뿐이다(§11 PoC-9, §15.2).
- 버전을 올릴 때는 `AppConstants.DiagramLibraryVersion`, 이 표, §15.2 표, `THIRD-PARTY-NOTICES.txt`를 함께 고치고, 묶인 구성 요소의
  라이선스를 다시 확인한다. 파일이 선언한 버전과 고지 파일의 표기는 `ViewerTemplateTests`가 맞춰 본다.
- 줄 끝: `.gitattributes`의 `*.min.js -text`로 받은 그대로(LF) 둔다 — 줄 끝 변환이 3.6MB 파일을 통째로 바꾸지 않게 한다.

- `xunit` 2.9.3은 `xunit` 패키지(v2 계열)의 최신판이다. xUnit v3는 별도 패키지(`xunit.v3`)라 승인 범위 밖이므로 쓰지 않는다.
- E2E의 화면 캡처(`FlaUI.Core.Capturing.Capture`)는 FlaUI가 의존하는 `System.Drawing.Common`의 `Bitmap`을 돌려준다. 패키지를 새로 추가하지
  않고 FlaUI가 가져오는 것을 그대로 쓴다(2026-11-17, Phase 4).

**빌드 도구 (배포본에 들어가지 않음)**

| 도구 | 버전 | 용도 | 상태 |
|------|------|------|------|
| Inno Setup | 6 | 설치 파일(`setup.exe`) 만들기 — `publish-setup.bat`이 `ISCC.exe`를 부른다 (§15.1) | ✅ 사용자 결정 (2026-11-17, System3SWTools와 같은 방식). 빌드 PC에 이미 설치돼 있었다 |

**도입하지 않는 것**

- 검증 라이브러리(FluentAssertions 등): xUnit 기본 `Assert`로 충분하다. FluentAssertions는 v8부터 라이선스 조건이
  바뀌었으므로, 나중에 쓰려면 라이선스를 먼저 확인한다.
- 모킹 라이브러리(Moq, NSubstitute): 인터페이스가 작아서 테스트용 가짜 구현을 직접 만든다.
- MVVM 라이브러리(CommunityToolkit.Mvvm), DI 컨테이너: 규모가 작아서 직접 구현과 수동 생성자 주입으로 충분하다.
- KaTeX(수식): P2. 도입할 때 따로 승인을 받는다. Mermaid는 2026-11-22에 도입했다(위 표). (구문 색상은 2026-11-22 `TextMateSharp`로 도입 — §17.13. highlight.js는 뷰어 스크립트가 필요해 쓰지 않는다.)
- `TextMateSharp`가 끌어오는 `Onigwrap` 1.0.11(네이티브 정규식 엔진 Oniguruma 포함)은 직접 참조하지 않고 전이 의존성으로 받는다(2026-11-22 함께 승인).

## 3. 솔루션 구성

| 프로젝트 | 대상 프레임워크 | 역할 | 참조 |
|----------|-----------------|------|------|
| `src/MDFileViewer` | `net10.0-windows` (WPF) | 실행 파일 `MDFileViewer.exe`. View, WebView2 호스트, 테마 적용, 대화상자 | Core, WebView2, AvalonEdit |
| `src/MDFileViewer.Core` | `net10.0-windows` (WPF 없음) | ViewModel, 서비스, 모델, 리소스(HTML 템플릿·CSS·도움말 — 출력 폴더로 복사) | Markdig |
| `tests/MDFileViewer.Core.Tests` | `net10.0-windows` | Core 단위·통합 테스트 | Core, xUnit |
| `tests/MDFileViewer.E2ETests` | `net10.0-windows` | UI 자동화 E2E (실제 exe를 띄워 조작) | FlaUI, xUnit |

- ViewModel을 Core에 두는 이유: `ICommand`, `INotifyPropertyChanged`, `ObservableCollection`은 BCL에 있으므로
  WPF 없이 ViewModel을 테스트할 수 있다.
- Core가 `net10.0-windows`인 이유: 셸 통합이 레지스트리(Windows 전용 API)를 쓴다.

## 4. 아키텍처

MVVM 구조를 쓴다. View는 ViewModel에 바인딩만 하고, 파일·레지스트리·렌더링은 서비스가 맡는다.
UI에 묶인 기능(대화상자, 셸 실행, WebView2)은 Core의 인터페이스 뒤에 두고 App이 구현한다.

```
┌─ MDFileViewer (App, WPF) ───────────────────────────────────────────────┐
│ Views      MainWindow, MessageDialog, HelpWindow(P10), EditorView(P7)    │
│ Controls   MarkdownView(WebView2 래퍼), TreeViewNavigator, 값 변환기       │
│ 구현체      DialogService, ShellLauncher, WebViewHost, ThemeService(P6)   │
│ 창 배치     WindowFitter(시작 창을 모니터 작업 영역에 맞춤), app.manifest   │
│ Themes     Light.xaml(색 토큰), Controls.xaml(공통 스타일), IconGlyphs     │
│ 구성 루트   App.xaml.cs — 인수 해석, 서비스 생성(수동 주입), 전역 예외 처리   │
│            AppPaths — 로그·WebView2 데이터·Resources 폴더 위치             │
└───────────────────────────────▲─────────────────────────────────────────┘
                                │ 참조
┌─ MDFileViewer.Core ───────────┴─────────────────────────────────────────┐
│ ViewModels   MainViewModel, FolderTreeViewModel(TreeNodeViewModel),       │
│              DocumentViewModel, ZoomViewModel, FindViewModel,             │
│              OutlineViewModel                                             │
│ Services     FolderTreeService, TextFileCodec, MarkdownPath,              │
│              MarkdownRenderer, DocumentUrlMapper, ViewerScriptBuilder,    │
│              LinkClassifier, FileMetadataReader,                          │
│              JsonSettingsStore, ShellIntegrationService,                  │
│              CommandLineParser, FileAppLogger, WindowPlacement            │
│ Mvvm         ObservableObject, RelayCommand(<T>), AsyncRelayCommand,      │
│              BulkObservableCollection                                     │
│ 문구·표시     UiText(화면 문구 상수), DisplayFormat(크기·시각·인코딩 표기)    │
│ Models       StartupRequest, TreeEntry, FolderListing, TextFileFormat,    │
│              LinkTarget, EffectiveTheme, AppSettings, ThemeMode,          │
│              ShellRegistrationStatus, PixelRect, PixelSize                │
│ 인터페이스    IFolderTreeService, ITextFileCodec,                          │
│              IDialogService, IShellLauncher, IViewerHost,                 │
│              IRegistryAccess, ISettingsStore, IAppLogger                  │
│ Resources    viewer.html, viewer.css, help.md (출력 폴더로 복사)          │
└─────────────────────────────────────────────────────────────────────────┘
```

### 4.1 주요 인터페이스

Phase 4까지 만든 인터페이스는 `src/MDFileViewer.Core/Abstractions/`가 기준이다. 아래는 그 요약과, 뒤 Phase에서 더할 멤버다.

```csharp
public interface IViewerHost            // App의 WebViewHost가 구현 (Phase 4)
{
    event EventHandler<LinkActivatedEventArgs>? LinkActivated;                  // 사용자가 누른 링크만
    Task ShowDocumentAsync(string bodyHtml, string documentPath, CancellationToken cancellationToken);
    Task UpdateBodyAsync(string bodyHtml, CancellationToken cancellationToken);   // 스크롤 유지
    Task ScrollToAnchorAsync(string anchorId, CancellationToken cancellationToken);
    // 뒤 Phase에서 더함: ZoomFactor·ZoomFactorChanged(P5), ApplyTheme(P6), ScrollToRatioAsync(P7)
}

public interface IDialogService         // App의 DialogService가 구현 (Phase 4). UI 스레드에서 부른다
{
    bool Confirm(string title, string message, string confirmButtonText);    // 보조 버튼은 "취소"
    void ShowError(string title, string message);
    string? PickFolder(string? initialFolder);                                // 취소하면 null
    // 뒤 Phase에서 더함: UnsavedChangesChoice AskSaveChanges(string fileName) — 저장 / 저장 안 함 / 취소 (P7)
}

public interface IShellLauncher         // App의 ShellLauncher가 구현 (Phase 4)
{
    void OpenExternal(Uri uri);                 // http, https, mailto만 허용, 그 밖은 ArgumentException
    void RevealInExplorer(string path);         // %WINDIR%\explorer.exe /select,"경로" (완전한 경로만)
}

public interface IRegistryAccess             // HKCU 기준, 루트 경로를 생성자에서 받는다 (Phase 9 초안)
{
    void SetValue(string subKeyPath, string? valueName, string value);
    string? GetValue(string subKeyPath, string? valueName);
    void DeleteSubKeyTree(string subKeyPath);
}
```

- Phase 2에서 `IFolderTreeService`, `ITextFileCodec`, `IAppLogger`를, Phase 4에서 `IViewerHost`,
  `IDialogService`, `IShellLauncher`를 만들었다. 나머지는 해당 Phase에서 위 초안을 다듬어 만든다.
  Phase 2의 `IMarkdownFileFinder`(목록 창의 직속·재귀 검색)는 2026-11-17 트리 통합으로 목록 창과 함께 지웠다(§7.2).
- `IFolderTreeService`(Phase 4 트리 통합 뒤): `GetDrivesAsync`, `GetChildrenAsync(folder)` — 하위 폴더와 md 파일을 `FolderListing`(`TreeEntry` 목록 +
  `FolderAccess`)으로, `HasChildrenAsync(folder)` — 펼침 화살표용으로 보이는 하위 폴더나 md 파일이 있는지.
- ViewModel이 보여 주는 문구는 `UiText` 상수로 두고 테스트도 같은 상수로 비교한다. App의 XAML도 `x:Static`으로 참조한다.
- Core 테스트 프로젝트는 `InternalsVisibleTo`로 ViewModel의 내부 대기 지점(`PendingWork`, `ExpanderCheckCompleted` 등)을 쓴다.
- 서비스는 실패를 예외 대신 결과 값으로 알린다: 폴더 읽기는 `FolderAccess`(`Ok`·`NotFound`·`AccessDenied`·`Unavailable`),
  파일 읽기는 `TextFileContent.HasDecodingErrors`. 예외로 나가는 것은 취소(`OperationCanceledException`)와 저장 실패뿐이다.

### 4.2 창 배치와 DPI (2026-11-17)

- **모니터별 DPI:** `src/MDFileViewer/app.manifest`에 `dpiAwareness` `PerMonitorV2, PerMonitor`(OS가 아는 첫 값을 쓴다)와 구형 OS용
  `dpiAware` `true/pm`을 둔다(01 §7). 매니페스트를 직접 넣으면 SDK 기본 매니페스트를 대신하므로 실행 수준 `asInvoker`도 함께 적는다 —
  실행 수준이 없으면 Windows가 파일·레지스트리 가상화를 켠다. 지원 OS(Windows 10·11 `supportedOS`)도 적는다 — 없으면 Windows 8 호환으로 본다.
  매니페스트가 없을 때 앱은 시스템 DPI 모드(`GetProcessDpiAwareness` = 1)였고,
  배율이 다른 모니터에서는 창을 비트맵으로 늘려 흐리게 그렸다.
- **시작 창 맞춤:** WPF `CenterScreen`은 마우스 커서가 있는 모니터 가운데에 창을 둔다. 배율이 큰 모니터에서는 기본 크기(1440×900 DIP)가
  작업 영역을 넘는다. 측정(2026-11-17, 2560×1600·200% 모니터, 작업 영역 2560×1504):
  - 매니페스트 없음 → 물리 2880×1800, 위쪽이 화면 밖(-148).
  - Per-Monitor V2만 → 물리 2880×1620, 가운데가 아니고 오른쪽·아래로 넘침. 높이 1620은 Windows가 창 최대 크기를 가상 화면 높이(1600)에
    테두리를 더한 값으로 막은 것으로 보인다.
  그래서 `App`이 `Window.SourceInitialized`에서(창 핸들이 생기고 WPF가 시작 위치를 잡은 뒤, 창이 보이기 전) `WindowFitter.FitToWorkArea`를
  부른다. 이 순서는 측정으로 확인했다 — 맞춘 크기·위치가 창을 띄운 뒤에도 그대로였다.
  - `WindowFitter`(App)는 Win32로 창 사각형(`GetWindowRect`), 창이 놓인 모니터의 작업 영역(`MonitorFromWindow` + `GetMonitorInfo`),
    창 DPI(`GetDpiForWindow`)를 읽고, 계산 결과가 다르면 `SetWindowPos`(Z 순서·활성 창 유지)로 옮긴다. 앱이 Per-Monitor V2라 이 값은 모두
    물리 픽셀이다. WPF의 `Left`·`Width`는 DIP라 배율이 다른 모니터에 걸칠 때 어느 배율로 바뀌는지 따져야 하므로 쓰지 않는다.
  - 계산은 Core `WindowPlacement.FitToWorkArea(창, 최소 크기, 작업 영역)`(물리 픽셀): 창이 작업 영역 안에 다 있으면 그대로. 아니면 넘치는
    쪽(너비·높이 각각)을 작업 영역 × `WorkAreaFillRatio`(0.9)로 줄이고(최소 크기 아래로는 줄이지 않되 작업 영역보다 크게는 두지 않음),
    작업 영역 가운데에 둔다. 최소 크기(900×560 DIP)는 창 DPI로 물리 픽셀로 바꿔 넘긴다.
  - Win32 호출이 실패하면 창을 그대로 두고 로그에 경고만 남긴다(창은 쓸 수 있다).
  - 결과(같은 날 측정): 200% 모니터에서 2048,75 / 2304×1353(작업 영역 안), 100% 모니터에서는 240,126 / 1440×900 그대로.
- 저장한 창 위치·크기 복원(F-14, Phase 10)도 같은 `WindowPlacement`로 모니터 밖 위치를 보정한다.
- 사용자가 창을 배율이 다른 모니터로 끌어 옮기면 Windows가 DIP 크기를 유지해 물리 크기가 바뀐다(100% → 200%에서 2880×1620).
  시작 맞춤은 시작할 때만 한다 — 시스템 DPI 모드였을 때도 같았다.

## 5. 주요 흐름

1. **시작:** `App.OnStartup` → 로그(`FileAppLogger` + 오래된 로그 정리) → 전역 예외 처리기 등록
   → `CommandLineParser.Parse`(UI 스레드 밖) → (`--register`/`--unregister`면 처리 후 종료) → WebView2 Runtime 확인
   → `SettingsStore.Load`(P8) → 테마 적용(P6) → `MainWindow` 표시 → `WebViewHost.InitializeAsync`와 `MainViewModel.InitializeAsync(request)`를
   함께 진행 → 폴더 인수: `FolderTreeViewModel.RevealAsync(folder)`(그 폴더까지 펼쳐 선택하고 그 폴더도 펼침) / 파일 인수:
   `FolderTreeViewModel.ExpandToFileAsync(file)`(파일이 있는 폴더까지 펼쳐 파일 노드를 찾음) → 파일 노드 선택 → `DocumentViewModel.OpenAsync`
   (뷰어 준비가 끝날 때까지 기다린다).
   - Phase 4 시점: `--register`/`--unregister`는 Phase 9 전까지 아무것도 바꾸지 않고 로그를 남긴 뒤 종료 코드 1로 끝낸다.
   - 창은 `App.xaml`의 `StartupUri` 없이 구성 루트가 만든다. 메인 창을 띄우기 전에는 `ShutdownMode.OnExplicitShutdown`이라
     오류 대화상자를 닫아도 앱이 끝나지 않고, 창을 띄운 뒤 `OnMainWindowClose`로 바꾼다.
2. **파일 열기:** 트리에서 md 파일 노드 선택 → 미저장 확인(F-10) → `TextFileCodec.ReadAsync` → `MarkdownRenderer.RenderBody`
   → `IViewerHost.ShowDocumentAsync(bodyHtml, documentPath)`. 시작 인수·주소 표시줄·링크처럼 앱이 파일을 열 때는 `MainViewModel`이
   파일 노드를 "열지 않고 선택"한 뒤 앵커와 함께 직접 연다 — 선택 변경 처리기가 한 번 더 열지 않게 한다.
3. **편집 미리보기:** 편집기 텍스트 변경 → 300ms 디바운스(이전 요청 취소) → `RenderBody` → `IViewerHost.UpdateBodyAsync`.
4. **링크 클릭:** WebView2 `NavigationStarting`/`NewWindowRequested` → 탐색 취소 → `LinkClassifier.Classify`
   → `MainViewModel.HandleLinkAsync(LinkTarget)` (01 F-05 표대로 처리).
5. **저장:** `DocumentViewModel.SaveAsync` → `TextFileCodec.WriteAsync(path, text, 원래 TextFileFormat)` → 변경 표시 해제.

## 6. 렌더링과 WebView2

### 6.1 Markdig 파이프라인

- `UseAutoIdentifiers(AutoIdentifierOptions.GitHub)` → `UseAdvancedExtensions()` → `UseYamlFrontMatter()` 순서로 만든다(`MarkdownRenderer`).
  - `UseAdvancedExtensions()` — 표, 작업 목록, 각주, 자동 링크, 제목 id, 강조 확장 등.
  - 제목 id는 GitHub 방식(`# 설치 방법` → `설치-방법`, 같은 제목은 `-1`을 붙임). 기본 옵션은 한글을 지워 id가 `section`이 된다.
    자동 id 확장은 이미 있으면 다시 넣지 않으므로 `UseAdvancedExtensions()`보다 **먼저** 넣어야 한다(뒤에 넣으면 무시됨, 2026-11-17 확인).
  - `UseYamlFrontMatter()` — front matter를 파싱하고 HTML로 출력하지 않는다.
- 원시 HTML(`<script>` 포함)은 렌더러가 걸러 내지 않는다. 스크립트·프레임·폼은 표시 단계(§6.3 설정, §6.5 CSP)가 막는다.
  **예외 — `<meta>`:** 출력 HTML의 날것 `<meta`(대소문자 무시)를 `&lt;meta`로 바꿔 글자로 보이게 한다(Phase 4). meta refresh는 클릭 없이
  탐색을 일으키는데 WebView2가 이를 사용자 탐색으로 알려 표시 단계에서 막을 수 없기 때문이다(§6.4). 글자·코드의 `<`는 Markdig가
  이미 `&lt;`로 바꾸므로 날것 `<meta`는 원시 HTML에서 온 것뿐이다. 지우지 않고 `<`만 바꾸므로 `<<meta>meta …>`처럼 지운 뒤 조각이
  이어져 새 태그가 생기는 일이 없다.
- 작업 목록은 `<ul class="contains-task-list">`·`<li class="task-list-item">` + 비활성 체크박스로 나온다. `viewer.css`가 이 클래스 이름을 쓴다.
- 파이프라인은 한 번 만들어 재사용한다(스레드 안전하게 읽기 전용으로 쓴다).
- **표 칸 하이픈 단어(2026-11-18):** `Markdown.Parse` 뒤 HTML로 내기 전에, 표(`Table`) 안 `LiteralInline`에서 공백 없이 하이픈이 든 20자 이하
  단어를 `<span class="nobr">…</span>`(`HtmlInline` 두 개 사이의 `LiteralInline`)로 감싼다 — 글자는 평소처럼 이스케이프된다. 코드 스팬·표 밖 글은 건드리지 않는다.

### 6.2 표시 방식 (안 A — PoC-1·2·5·6으로 확정, 2026-11-17)

`NavigateToString`은 HTML 크기가 2MB로 제한되므로 문서 본문 전달에 쓰지 않는다.

1. 앱 리소스 폴더를 가상 호스트 `https://appassets.example/`에 매핑하고(`SetVirtualHostNameToFolderMapping`),
   템플릿 `viewer.html`(CSS 포함)을 로드한다. 템플릿은 **문서 루트가 바뀔 때만** 다시 로드한다(아래 2).
2. 문서가 있는 드라이브(또는 UNC 공유) 루트를 가상 호스트 `https://docroot.example/`에 매핑하고,
   `<base href>`를 **문서 파일 URL**(예: `https://docroot.example/Docs/guide.md`)로 바꾼다.
   → `../images/a.png` 같은 상대 경로가 풀리고, `#앵커`는 `<문서 URL>#앵커`로 해석되어 현재 문서의 앵커인지 판별하기 쉽다(§6.4).
   `<base href>`는 템플릿을 다시 로드하지 않고 `ExecuteScriptAsync`로 바꿀 수 있다. 한글·공백이 든 경로와
   `\\localhost\C$\…` 같은 UNC 루트 매핑도 동작한다 (PoC-2).
   - **매핑은 이미 열린 페이지에 적용되지 않을 수 있다**(SDK 문서 "a reload of the page is needed to apply the new mapping").
     템플릿을 먼저 로드하고 나중에 루트를 매핑했더니 상대 이미지가 보이지 않았고, 매핑 뒤 로드하면 보였다(2026-11-17 재현).
     그래서 `WebViewHost`는 첫 문서를 보여 줄 때, 그리고 루트가 바뀔 때(다른 드라이브·UNC 공유)마다 매핑을 바꾼 뒤 템플릿을 다시 로드한다.
     같은 루트 안에서 문서를 바꿀 때는 다시 로드하지 않는다. 루트를 바꿀 때 매핑만 바꾸고 다시 로드하지 않으면 새 루트의 그림이 보이지 않았다
     (2026-11-17, Runtime 157, E2E `RelativeImage_IsDrawnBeforeAndAfterSwitchingDocumentRoot`를 코드를 일부러 깨서 돌려 확인).
   - **첫 문서 준비(2026-11-26):** 켠 뒤 첫 문서만 0.28~0.37초로 01 §7의 0.3초를 넘었다(그다음은 0.07~0.13초). 첫 문서에서만 드는 일 가운데
     변환기 첫 실행(81~87ms, 그다음 15~25ms)과 템플릿 로드(39~88ms)를 미리 한다 — 창이 뜨고 초기화가 끝난 뒤 `App.PrepareFirstDocumentAsync`가
     `MarkdownRenderer.WarmUp`(견본 한 번 변환, 스레드 풀)과 `WebViewHost.PreloadTemplateAsync`(트리에 열린 폴더의 루트)를 부르고 기다리지 않는다.
     템플릿이 이미 있으면(문서를 보여 줬으면) 미리 불러오지 않는다 — 다른 루트로 다시 로드하면 보이던 문서가 지워진다. 열린 폴더가 없으면
     루트를 몰라 템플릿은 건너뛴다. 첫 문서가 다른 루트에 있으면 전처럼 그때 다시 로드한다. 실패는 로그만 남긴다(첫 문서는 전처럼 열린다).
     고친 뒤 첫 문서 0.18~0.23초(Release 발행본, 98KB 문서, 05 11-4).
   - 문서 표시·본문 교체·앵커 스크롤은 잠금 하나(`SemaphoreSlim`)로 한 번에 하나씩 한다. 템플릿을 다시 로드하는 중에 다른 스크립트가 끼어들면
     빈 페이지에서 실행되고, 두 요청이 동시에 템플릿을 로드하면 앞 탐색이 취소되며 그 완료 이벤트(실패)를 뒤 요청이 받을 수 있어서다.
     WebView2 준비는 잠금 안에서 기다린다(기다리는 사이 복구가 컨트롤을 바꿨으면 새 컨트롤을 기다려야 한다). 잠금을 기다리는 사이
     새 요청에 밀린(취소된) 요청은 실행하지 않는다. 실행을 시작한 표시는 취소돼도 끝까지 한다 — 템플릿만 바꾸고 멈추면 화면(빈 템플릿)과
     마지막으로 보여 준 문서 기록이 어긋난다. 완료 이벤트는 앱이 시작한 템플릿 탐색의 `NavigationId`와 같은 것만 본다. 컨트롤을 새로 만들 때마다
     세대 번호를 올려, 죽은 컨트롤에서 늦게 끝난 템플릿 로드가 새 컨트롤을 "템플릿 로드됨"으로 표시하지 않게 한다.
   - 템플릿 로드와 `ExecuteScriptAsync`는 `ViewerResponseTimeout`(30초) 안에 끝나지 않으면 `TimeoutException`으로 끝낸다 — 응답 없는
     프로세스가 잠금을 영원히 쥐지 않게 한다. 템플릿 로드가 시간을 넘기면 다음 요청이 처음부터 다시 로드한다. 문서 쪽은 "표시하지 못함"으로 알린다.
   - 같은 드라이브의 관리 공유(`\\localhost\C$`)는 루트 아래 경로가 `C:\`와 같아, 매핑을 바꾸지 않아도 같은 파일로 풀려 차이가 보이지 않는다
     (2026-11-17 확인). 루트 전환 E2E는 다른 드라이브의 폴더를 쓴다.
   - 미확인: 같은 URL의 이미지 파일을 바꾼 뒤 `F5`로 다시 읽을 때 WebView2가 캐시한 옛 이미지를 쓰는지는 확인하지 않았다.
3. 본문은 `ExecuteScriptAsync`로 `#content` 요소의 내용을 바꿔 넣는다(HTML 문자열은 JSON으로 인코딩).
   편집 미리보기도 같은 방식이라 스크롤 위치가 유지된다.
4. 문서 안 스크립트는 CSP `script-src https://appassets.example`로 막는다 — 앱 폴더의 스크립트 파일만 실행되고, 인라인 `<script>`·
   이벤트 속성(`onerror` 등)·`javascript:` 주소·다른 호스트(문서 폴더 `docroot.example` 포함)의 스크립트는 실행되지 않는다(PoC-9, §6.5).
   `innerHTML`로 넣은 `<script>`는 CSP와 무관하게 실행되지 않는다(HTML 명세). `ExecuteScriptAsync`는 CSP의 영향을 받지 않는다.
   - **2026-11-22 변경 (Mermaid, §17.16):** 그전에는 `IsScriptEnabled = false`와 `script-src 'none'`이었다(PoC-1). 스크립트를 끈 페이지에서는
     타이머·프레임·`MutationObserver` 콜백이 돌지 않아 Mermaid를 쓸 수 없어서(PoC-9), 아래 "안 B"의 스크립트 허용 부분만 받아들였다.
     호스트와의 통로(웹 메시지·호스트 개체)는 여전히 닫아 둔다.

**Core 구성 (Phase 3):**

| 구성 요소 | 역할 |
|-----------|------|
| `Resources/viewer.html` | 템플릿. CSP 메타, `<base id="docbase" href="https://docroot.example/">`, `<main id="content">`, 절대 URL로 `viewer.css`·`viewer.js` 참조. 인라인 스크립트 없음 |
| `Resources/viewer.js` | 뷰어의 앱 스크립트 — Mermaid 블록을 그림으로 바꾼다(§17.16). `window.mdfv.renderDiagrams()` 하나만 내놓는다 |
| `Resources/mermaid.min.js` | 내장 Mermaid 11.17.2 (§2). `viewer.js`가 그림이 있을 때만 읽는다 |
| `Resources/viewer.css` | 문서 스타일, `data-theme`별 색 토큰(03 §4·§6) |
| `DocumentUrlMapper` | 매핑할 루트(`C:\` 또는 `\\server\share\`), 문서 경로 → 문서 URL(경로 조각마다 퍼센트 인코딩), 문서 URL → 로컬 경로(루트 밖·인코딩된 구분자·드라이브 문자 거부) |
| `ViewerScriptBuilder` | `ExecuteScriptAsync`용 스크립트: 문서 표시(`<base>` → 본문 → 맨 위로), 본문만 교체, 앵커 스크롤, 테마. 값은 JSON 문자열로 넣는다. `document.x` 대신 프로토타입 메서드를 `call`로 부른다(아래 DOM clobbering) |

- **DOM clobbering (2026-11-17 Chromium 확인):** 본문 원시 HTML의 `<img name="getElementById">`는 `document.getElementById`를,
  `<img name="documentElement">`는 `document.documentElement`를 그 요소로 덮어, 이후 스크립트가 모두 실패한다(다음 문서를 열 수 없음).
  폼 안 `<input name="scrollIntoView">`는 그 폼 요소의 메서드를 덮는다. 그래서 스크립트는 `Document.prototype.getElementById.call(document, …)`,
  `Element.prototype.scrollIntoView.call(…)`, `documentElement` 속성 getter를 쓴다. 전역 생성자(`Document`·`Element`·`Object`)와
  `window.scrollTo`는 같은 방법으로 덮이지 않았다. 템플릿의 `<base>`·`<main>`은 본문보다 문서 순서가 앞이라 본문에 같은 id가 있어도 템플릿 요소가 잡힌다.
- **본문 안 `<base>`는 무시된다:** 문서 순서상 첫 `<base>`(템플릿)가 쓰인다(2026-11-17 Chromium 확인).

- `Resources/` 파일은 Core 출력 폴더로 복사되고(`CopyToOutputDirectory`), 참조하는 앱·테스트 출력 폴더의 `Resources\`에도 같이 복사된다(2026-11-17 확인).
- 처음 설계의 `HtmlPageBuilder`는 안 A에서 HTML을 조립할 일이 없어(템플릿은 고정 파일) `DocumentUrlMapper`와 `ViewerScriptBuilder`로 나눴다.

**안 B (스크립트 허용 부분만 2026-11-22에 채택 — 위 4. 웹 메시지 통로는 쓰지 않는다):** `IsScriptEnabled = true`로 두고, CSP `script-src https://appassets.example`(인라인 금지)로
템플릿의 앱 스크립트만 허용한다. `innerHTML`로 넣은 `<script>`는 실행되지 않고, 인라인 이벤트 속성(`onerror` 등)은 CSP가 막는다.
호스트와는 `PostWebMessageAsString`/`WebMessageReceived`로 주고받는다.

**큰 문서 (PoC-5):** ASCII 3MB 본문은 154ms, 한글 150만 자(JSON 이스케이프 후 약 9MB 스크립트) 본문은 372ms에
`ExecuteScriptAsync`로 들어갔다. 크기 한계에 걸리지 않았으므로 `WebResourceRequested` + `Navigate` 대안은 쓰지 않는다.

**스크립트 문자열 (2026-12-09, 성능):** 본문·경로·찾는 말은 `JsonSerializer` + `JavaScriptEncoder.UnsafeRelaxedJsonEscaping`으로 JS 문자열 리터럴을 만든다.
스크립트는 HTML 안이 아니라 `ExecuteScriptAsync`로 바로 실행되므로 `<`·`'`·`&`·비ASCII는 그대로 둔다 — 기본 인코더는 한글을 `\uXXXX`로 바꿔
한글 문서의 스크립트가 약 4.5배 커졌다(한글 9천 자: 45,002 → 10,002자). 따옴표·역슬래시·제어 문자는 인코더가, U+2028·U+2029는 `ViewerScriptBuilder`가 직접 이스케이프한다.

### 6.3 WebView2 설정

| 설정 | 값 | 이유 |
|------|----|------|
| 사용자 데이터 폴더 | `%LOCALAPPDATA%\MDFileViewer\WebView2` | exe 폴더에 쓰기 권한이 없는 위치(예: Program Files)에서도 동작하게 한다 |
| `IsScriptEnabled` | `true` (2026-11-22, 그전에는 `false`) | 앱 스크립트 `viewer.js`와 Mermaid를 실행한다(§17.16). 문서 안 스크립트는 CSP가 막는다(§6.5) |
| `AreDefaultScriptDialogsEnabled` | `false` | `alert` 등 대화상자 차단 |
| `IsWebMessageEnabled` | `false` | 쓰지 않는 통로는 닫는다 (안 A 확정) |
| `AreBrowserAcceleratorKeysEnabled` | `false` | `F5`·`Ctrl+R` 새로고침으로 템플릿이 다시 로드되어 본문이 사라지는 것을 막는다. 인쇄 등 브라우저 기능도 끈다. 이 설정에서는 `Ctrl+=`·`Ctrl+-`·`Ctrl+0`도 WebView2가 처리하지 않으므로, 앱이 줌 단축키를 직접 처리해 01 F-06의 단계를 그대로 쓴다 (PoC-3) |
| `IsZoomControlEnabled` | `true` | `Ctrl+휠`은 WebView2가 처리하고(Chromium 단계, 예: 1.0 → 1.1) `ZoomFactorChanged`가 발생한다. 코드로 `ZoomFactor`를 바꿀 때는 이 이벤트가 발생하지 않는다 (PoC-3) |
| `IsStatusBarEnabled` | `false` | 링크에 마우스를 올릴 때 나오는 URL 풍선을 숨긴다 |
| 기본 컨텍스트 메뉴 | 켜고, `ContextMenuRequested`에서 이름이 `copy`·`selectAll`인 항목만 남긴다. 남는 항목이 없으면 `Handled = true`로 메뉴를 띄우지 않는다 | 뒤로·새로고침·검사 등 브라우저 메뉴 제거 |
| `AreDevToolsEnabled` | Debug 빌드만 `true` | |
| 자동 완성·비밀번호 저장 | `false` | 필요 없는 기능 |
| `AreHostObjectsAllowed` | `false` | 쓰지 않는 통로는 닫는다 |
| `AllowExternalDrop` | `true` | 꺼 두면 뷰어 위의 드롭이 창으로도 오지 않고 사라진다. 켜 두고, WebView2가 보내는 `file:` 새 창 요청을 막아 드롭으로 넘긴다 (§17.10, PoC-7) |

- **컨텍스트 메뉴 결과 (2026-11-17 실행 확인):** 항목 이름은 영어 레이블의 lower camel case다(SDK 문서 `CoreWebView2ContextMenuItem.Name`).
  글자를 선택하고 우클릭하면 "복사 Ctrl+C"만 나오고, 선택 없이 우클릭하면 메뉴가 뜨지 않는다. Chromium은 문서 글자 위에서
  "모두 선택"을 내놓지 않아(입력란에서만 나옴) 실제로는 "복사"만 보인다.
- **단축키 전달 (PoC-3):** 문서 영역에 포커스가 있을 때(`document.hasFocus()`가 `true`) `Ctrl+E`·`Ctrl+S`·`Ctrl+B`·`F1`·`F5`·
  `Ctrl+=`·`Ctrl+-`·`Ctrl+0`이 모두 창의 WPF `PreviewKeyDown`으로 전달되었다. 앱 단축키는 창의 `InputBindings`로 처리한다.
  `Ctrl+O`도 같은 경로로 전달되어 폴더 열기 대화상자가 열린다(2026-11-17 E2E `CtrlO_WithDocumentFocused_OpensFolderPicker`).
- WPF `WebView2.IsKeyboardFocusWithin`은 문서 영역에 포커스가 있어도 `false`였다. 문서 영역 포커스 판단에 쓰지 않는다.

### 6.4 탐색 가로채기

- `NavigationStarting`: 앱이 시작한 템플릿 로드(§6.2)를 뺀 모든 탐색을 취소(`Cancel = true`)한다. **사용자가 시작한 탐색(`IsUserInitiated == true`)만**
  URL을 `LinkClassifier`로 넘기고, 그 밖의 탐색은 URL 없이 로그만 남긴다.
- **meta refresh — `IsUserInitiated`로는 막을 수 없다 (2026-11-17 WebView2 확인):** 본문의 `<meta http-equiv="refresh" content="0;url=…">`는
  `innerHTML`로 넣어도 클릭 없이 탐색을 일으키고 CSP로 막을 수 없다. WebView2(Runtime 157)는 이 탐색을 **`IsUserInitiated == true`로 알렸고**,
  앱이 그대로 링크로 처리해 다른 md 문서가 열렸다(E2E로 재현). 그래서 렌더러가 원시 HTML의 `<meta>`를 글자로 바꿔 요소 자체가 생기지 않게 한다
  (§6.1, `MarkdownRenderer`). E2E `OpeningDocumentWithMetaRefresh_ShowsTagAsTextAndStaysOnDocument`가 이를 확인한다.
  `IsUserInitiated` 검사는 그 밖의 문서 주도 탐색을 위해 그대로 둔다.
- `NewWindowRequested`: `Handled = true`로 새 창을 막고 같은 처리를 한다(`target="_blank"` 링크).
- `<base href>`가 있으면 `#앵커`도 `<base href>` 기준 URL로 해석되어 `NavigationStarting`이 발생한다(PoC-6에서 확인 — 이때 본문은 그대로 남는다).
  `<base href>`를 문서 파일 URL로 두므로 `<현재 문서 URL>#앵커` 형태가 되고, `LinkClassifier`가 "현재 문서 + 앵커"로 판별해
  `ScrollToAnchorAsync`로 처리한다.
- `target="_blank"` 링크는 `NavigationStarting` 없이 `NewWindowRequested`만 발생한다. `javascript:` 링크는 어떤 이벤트도 발생하지 않는다 (PoC-6).
- `docroot.example` URL은 로컬 경로로 되돌려(URL 디코딩 포함) 파일 존재 여부와 확장자로 판별한다.

**`LinkClassifier` 분류 규칙 (Phase 3):**

| 순서 | 조건 | 결과 (`LinkTarget`) |
|------|------|---------------------|
| 1 | 절대 URL로 해석할 수 없음 | `Blocked` |
| 2 | 호스트가 `docroot.example`(끝 점 포함)인데 https 기본 포트가 아니거나, 로컬 경로로 되돌릴 수 없음(루트 밖, 인코딩된 `/`·`\`·`:`, 제어 문자, 점·공백만 있는 조각) | `Blocked` |
| 3 | 현재 문서와 같은 경로 | `CurrentDocumentAnchor` — 디코딩한 앵커, `#`만 있거나 없으면 빈 문자열(문서 처음으로) |
| 4 | 폴더가 있음 | `LocalFile` (탐색기에서 선택) |
| 5 | 파일이 없음 | `MissingFile` |
| 6 | `.md`·`.markdown` 파일 | `MarkdownDocument` — 디코딩한 앵커(없으면 null) |
| 7 | 그 밖의 파일 | `LocalFile` — 실행하지 않는다 |
| 8 | 호스트가 `appassets.example`(끝 점 포함) | `Blocked` |
| 9 | `http`·`https`·`mailto` | `External` |
| 10 | 그 밖의 스킴(`javascript:`, `file:`, `data:`, `ms-settings:` 등) | `Blocked` |

- `..`(퍼센트 인코딩 포함)는 `System.Uri`가 브라우저처럼 루트에서 멈춰 정리하므로 루트 밖으로 나가지 않는다(2026-11-17 확인).
  인코딩된 `/`·`\`·`:`가 디코딩 뒤 조각에 생기면 거부한다.
- 장치 이름(`CON`, `NUL.md`)은 .NET 10 `GetFullPath`가 그대로 두고 파일로 존재하지 않아 `MissingFile`이 된다. 끝의 점·공백은 Windows가 지운다
  (`a.md.` → `a.md`). 둘 다 루트를 벗어나지 않는다(2026-11-17 확인). `DocumentUrlMapper.TryGetLocalPath`는 예외를 내지 않는다.
- `mailto:` 링크의 매개변수(`subject`·`body`·`cc` 등)는 메일 앱이 그대로 받는다. 사용자가 링크를 누를 때만 열리므로 걸러 내지 않는다.

### 6.5 보안 (템플릿 CSP)

```
default-src 'none';
img-src https: data:;
style-src https://appassets.example 'unsafe-inline';
font-src https://appassets.example;
script-src https://appassets.example;
frame-src 'none'; object-src 'none'; form-action 'none';
base-uri https://docroot.example;
```

- 문서 안 인라인 스타일(`<span style>`)을 위해 `style-src`에 `'unsafe-inline'`을 둔다.
- `http://` 이미지는 페이지가 https라서 혼합 콘텐츠 정책에 따라 보이지 않을 수 있다.
- **`script-src https://appassets.example` (2026-11-22, 그전에는 `'none'`):** 앱 폴더의 스크립트 파일만 실행한다. `'unsafe-inline'`·`'unsafe-eval'`을
  두지 않으므로 문서의 인라인 `<script>`, 이벤트 속성, `javascript:` 주소가 막힌다. 문서 폴더(`docroot.example`)는 허용 목록에 없어
  문서 옆에 놓인 `.js` 파일도 실행되지 않는다. 이 정책은 `ViewerTemplateTests`가 글자 그대로 고정한다 — 바꾸면 테스트가 실패한다.
- **앱 폴더에 두는 스크립트는 `viewer.js`와 `mermaid.min.js` 둘뿐이다.** 이 폴더의 `.js`는 문서가 실행 대상으로 삼을 수 있다고 보고,
  새 스크립트를 넣을 때는 "문서가 이 파일을 불러 실행시키면 무슨 일이 생기는가"를 먼저 따진다.
- `ExecuteScriptAsync`는 CSP와 무관하게 동작한다 (PoC-1·PoC-9). 위 CSP로 실행해 확인했다(§17.16 확인 결과).
- `IShellLauncher.OpenExternal`은 `http`, `https`, `mailto` 스킴만 연다. 로컬 파일은 실행하지 않고 탐색기에서 선택만 한다.
  허용 규칙은 Core `ExternalLaunchPolicy` 한곳에 두고 `LinkClassifier`(분류)와 App `ShellLauncher`(실행 직전 마지막 방어선)가 같이 쓴다.
  탐색기 인수 `/select,"경로"`도 여기서 만들며, 상대 경로와 따옴표가 든 경로(인수를 끊고 다른 옵션을 끼워 넣을 수 있음)는 거부한다.

### 6.6 테마 전달

- 템플릿의 `<html data-theme="light|dark">` 속성을 바꾸고, `viewer.css`가 CSS 변수로 두 테마를 정의한다 (03 색상 토큰).
- WebView2 기본 배경색(`DefaultBackgroundColor`)도 테마 배경과 맞춰 전환할 때 흰 화면이 번쩍이지 않게 한다.

## 7. 파일 시스템과 텍스트 처리

### 7.1 트리

- 드라이브: `DriveInfo.GetDrives()`에서 `IsReady`인 것만. 드라이브마다 백그라운드에서 따로 확인하고, `DriveReadyTimeout`(3초)
  안에 답하지 않으면(끊긴 네트워크 드라이브 등) 목록에서 빼고 로그에 남긴다. 드라이브 하나의 확인이 어떤 예외로 실패해도
  그 드라이브만 빼고(로그 경고) 나머지는 보여 준다. 기다리기를 그만둔 확인 작업이 나중에 실패해도 관찰되지 않은 예외로 새지 않게 한다.
- 드라이브 확인 동작은 `DriveProbe`(함수 묶음)로 받아, 응답 지연·실패를 테스트에서 재현한다(`DriveInfo`는 sealed).
- 이름: 볼륨 레이블이 있으면 `레이블 (C:)`, 없으면 종류별 기본 이름(`로컬 디스크 (C:)`, `이동식 디스크 (E:)`, `네트워크 드라이브 (Z:)`).
- 자식 항목(트리 통합 뒤): `FileSystemEnumerable<TreeEntry>`로 폴더를 **한 번만** 훑어 하위 폴더와 md 파일(`MarkdownPath.HasMarkdownExtension`)을
  함께 거둔다. `EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = Hidden | System }`.
  비재귀라 `IgnoreInaccessible`은 읽으려는 폴더 자신에만 영향을 주므로, 꺼 두어야 그 폴더의 접근 거부를 예외로 받아 알릴 수 있다.
  `FileInfo`·`DirectoryInfo`를 만들지 않아 하위 항목이 많은 폴더(WinSxS 3만 개)에서도 할당이 적다.
- 실패 결과: 폴더 없음 → `NotFound`, 접근 거부 → `AccessDenied`, 장치 미준비·파일 경로·빈 경로 등 → `Unavailable`.
  펼침 화살표용 `HasChildrenAsync`는 읽을 수 없으면 `false`를 돌려주고, 원인은 펼칠 때 `GetChildrenAsync`가 알린다.
- 펼침 화살표: 자식 목록을 먼저 보여 준 뒤, 자식 폴더마다 "보이는 하위 폴더나 md 파일이 있는가"를 백그라운드에서 확인해 화살표를 갱신한다
  (처음 하나를 찾으면 멈춘다). md 파일 노드는 자식이 없어 확인하지 않는다.
- 다시 읽기(`F5`, Phase 4): 이름·경로·종류가 같고 **펼쳐 둔** 기존 폴더 노드, 그리고 같은 md 파일 노드는 그대로 다시 쓴다 — 새로 만들면 펼쳐 둔
  하위 트리가 접히고 선택한 파일 노드가 바뀐다. 접힌 폴더 노드는 새로 만든다: 다시 펼칠 때 하위 항목을 새로 읽고, 그사이 생긴 항목에 맞춰
  펼침 화살표도 다시 확인한다(접힌 노드까지 다시 쓰면 화살표가 지워진 노드가 화살표를 되찾지 못했다 — 2026-11-17 리뷰 지적). 대소문자만 바뀐 이름은
  새 노드로 만들어 바뀐 이름을 보여 준다. 노드마다 읽기 번호를 두어, 펼침과 `F5`가 겹쳐 늦게 끝난 이전 읽기의
  결과(성공·실패 모두)는 버리고, 이전 읽기의 화살표 확인도 멈춘다(하위 폴더 3만 개 폴더에서 같은 확인을 두 번 하지 않게).
- md 파일을 고른 채 `F5`: 그 파일이 있는 폴더의 자식을 다시 읽고, 같은 파일 노드를 다시 선택한다(없어졌으면 폴더를 선택한다).
  다시 고르는 일은 `MainViewModel`이 "열지 않고 선택"으로 한다 — 문서는 `DocumentViewModel.ReloadAsync`가 한 번만 다시 읽는다.
  자식 목록이 바뀌어 컬렉션을 통째로 바꾸면(Reset 알림) WPF가 그 폴더 안 항목의 선택을 풀기 때문에 다시 골라야 한다 — 다시 고르는 코드를 빼면
  E2E `F5_WithFileSelectedAfterNewFileAppears_KeepsThatFileSelected`가 실패함을 확인했다(2026-11-17). 자식 목록이 그대로면 컬렉션을 바꾸지 않는다.
  다시 읽는 사이 사용자가 다른 노드를 골랐으면 다시 고르지 않는다(`RefreshSelectedAsync`가 `null`). 선택이 원래 노드나 다시 읽은 폴더에 있으면
  화면 트리가 옮긴 것으로 보고 다시 고른다 — 사용자가 바로 그 폴더를 고른 경우와는 구별하지 못한다(2026-11-17 리뷰 지적).
- 다시 읽으면 목록(`GetChildrenAsync`)에 없는 노드는 빠진다 — 시작 경로·링크로 넣은 숨김 폴더·숨김 파일, "내 PC"를 다시 읽을 때 드라이브 목록에 없는
  UNC 공유. 열린 문서는 그대로 두고, 그 경로로 다시 가면 노드를 다시 넣는다(2026-11-17 리뷰 지적에 대한 결정 — 목록과 트리를 같게 둔다).
- 자동 스크롤(App, 03 §2.1): WPF는 트리 항목이 클릭·키보드로 포커스를 받으면 `RequestBringIntoView`로 항목 전체(긴 이름 끝까지)를 보이게
  가로로 민다 — E2E로 한 번 클릭에 가로 스크롤 0 → 약 72%를 재현했다(2026-11-17). 메인 창이 이 이벤트를 가로채 머리 행이 위·아래로 벗어났을 때만
  세로로 스크롤한다. 앱이 선택을 옮길 때는 `TreeViewNavigator`가 `ScrollViewer` 위치를 직접 바꾼다(라우트 이벤트를 막았으므로 `BringIntoView`를 쓰지 않는다).
  선택이 바뀌면 `Loaded` 우선순위에서 한 번 맞추고, **앱이 한가해질 때(`ApplicationIdle`) 같은 노드가 아직 선택돼 있으면 한 번 더 맞춘다**(이미 보이면 스크롤하지 않음).
  가상화 패널은 화면 밖 행의 높이를 짐작해 전체 높이를 세다가 행을 만든 뒤 늦게 다시 재며(`VirtualizingStackPanel.InitializeViewport`) 스크롤 위치를 옮긴다 —
  형제 1,400개 폴더에서 전체 높이가 2,340에서 50,474로 바뀌며 맨 아래로 밀려 고른 행이 화면 밖에 남았다(2026-12-05 진단 로그로 확인, 05 11-8).
- 정렬: 하위 폴더 먼저, 그다음 md 파일. 각각 `StringComparer.CurrentCultureIgnoreCase` (한글 파일 이름 고려). 자연 정렬은 P2.
- 목록에 없지만 실제로 있는 항목(숨김 폴더, 숨김 md 파일, 트리를 읽은 뒤 생긴 파일)을 시작 경로·링크로 열면 노드를 만들어 같은 정렬 자리에 넣는다.
  폴더·UNC 공유는 있는지 읽어 본 뒤 넣으므로, 읽는 사이 겹친 다른 이동(시작 인수와 링크 등)이 같은 노드를 먼저 넣었으면 그 노드를 쓴다(중복 방지).
  파일은 호출자(명령줄 해석·링크 분류)가 이미 있는지 확인했으므로 다시 확인하지 않는다.

### 7.2 md 목록 (삭제됨)

- 2026-11-17 사용자 결정으로 목록 창을 트리에 합치면서 `IMarkdownFileFinder`·`MarkdownFileFinder`(직속·재귀 검색, 제외 폴더, 최대 5,000개),
  `FileListViewModel`, 관련 모델·상수·테스트를 지웠다. 트리의 md 파일은 §7.1의 `GetChildrenAsync`가 함께 읽는다.
- 하위 폴더 전체 검색(후속 후보 "전체 검색", 01 §8)을 만들 때는 Phase 4 커밋 `f42e1df`의 `MarkdownFileFinder`(재분석 지점 건너뛰기, 판별 함수 안 취소
  확인, 선택 폴더 접근 사전 확인)에서 다시 가져온다.

### 7.3 텍스트 인코딩과 줄 끝

| 단계 | 규칙 |
|------|------|
| BOM 확인 | `EF BB BF` → UTF-8(BOM), `FF FE` → UTF-16 LE, `FE FF` → UTF-16 BE |
| BOM 없음 | 엄격한 UTF-8 디코더(`throwOnInvalidBytes: true`)로 시도 → 성공하면 UTF-8(BOM 없음) |
| UTF-8 실패 | CP949(코드 페이지 949)로 디코딩. `CodePagesEncodingProvider` 등록만으로 동작한다(PoC-4, 추가 패키지 없음) |
| 손상 바이트 | 모든 디코딩은 엄격 모드(잘못된 바이트에서 예외)로 먼저 시도한다. 고른 인코딩으로 풀 수 없는 바이트가 있으면 U+FFFD로 바꿔 읽고 `HasDecodingErrors = true` — 이 텍스트를 저장하면 원래 바이트를 잃으므로 저장을 막는다(01 F-10) |
| 줄 끝 판별 | CRLF와 단독 LF 개수를 세어 많은 쪽. 같거나 줄 바꿈이 없으면 CRLF |
| 저장 | 편집기 텍스트의 줄 끝을 판별한 방식으로 통일하고(단독 CR도 바꾼다), 원래 인코딩·BOM 유무로 인코딩한다. 원래 인코딩으로 나타낼 수 없는 문자가 있으면 `EncoderFallbackException`을 내고 파일은 건드리지 않는다 |
| 읽기 전용 | 저장 전에 읽기 전용 속성을 확인해 `UnauthorizedAccessException`을 낸다 |
| 안전 저장 | 같은 폴더에 임시 파일을 쓰고 디스크까지 내린(`Flush(true)`) 뒤 `File.Replace(임시, 원본, null)`로 교체한다. 실패하면 임시 파일을 지우고 원본은 그대로 둔다 |

- 판별 결과는 `TextFileFormat(Encoding, LineEnding)` 레코드로 문서와 함께 들고 다닌다. BOM 유무는 `TextEncodingKind`(`Utf8`/`Utf8Bom` 등)에 담는다.
- **확인한 플랫폼 동작 (2026-11-17):** `DecoderFallback.ReplacementFallback`의 기본 대체 문자는 `?`라서 진짜 물음표와 구별되지 않고 CP949로
  다시 인코딩되어 손상이 드러나지 않는다 → CP949도 U+FFFD로 바꾸도록 지정했다. CP949 단독 `0xFF`·`0xFEFE` 등은 .NET 표가 사용자 정의 영역
  문자(U+F8F7 등)로 오류 없이 바꾸고 저장 때 같은 바이트로 되돌리므로 손상으로 보지 않는다.
- UTF-32는 지원하지 않는다(UTF-32 LE BOM `FF FE 00 00`은 UTF-16 LE로 읽혀 글자가 깨진다).

## 8. 셸 통합 (탐색기 우클릭 메뉴)

### 8.1 레지스트리 구조

루트: `HKEY_CURRENT_USER\Software\Classes` (관리자 권한 불필요, `HKEY_CLASSES_ROOT`에 합쳐져 보인다).
`<exe>`는 등록할 때 실행 중인 `MDFileViewer.exe`의 전체 경로다.

| 대상 | 키 | 값 |
|------|----|----|
| 폴더 아이콘 | `Directory\shell\MDFileViewer` | (기본값) `MDFileViewer로 열기`, `Icon` `<exe>,0`, `MultiSelectModel` `Single` |
| | `Directory\shell\MDFileViewer\command` | (기본값) `"<exe>" "%1"` |
| 폴더 배경 | `Directory\Background\shell\MDFileViewer` | (기본값) `MDFileViewer로 열기`, `Icon` `<exe>,0` |
| | `Directory\Background\shell\MDFileViewer\command` | (기본값) `"<exe>" "%V"` — 배경은 `%1`이 아니라 `%V`를 쓴다 |
| `.md` 파일 | `SystemFileAssociations\.md\shell\MDFileViewer` | (기본값) `MDFileViewer로 열기`, `Icon` `<exe>,0`, `MultiSelectModel` `Single` |
| | `SystemFileAssociations\.md\shell\MDFileViewer\command` | (기본값) `"<exe>" "%1"` |
| `.markdown` 파일 | `SystemFileAssociations\.markdown\shell\MDFileViewer` (+ `\command`) | `.md`와 같음 |

- `SystemFileAssociations`를 쓰는 이유: `.md`를 어떤 앱에 연결해 두었든(ProgID와 상관없이) 메뉴가 붙는다. 기본 연결 앱은 바꾸지 않는다.
- `Icon` 값 형식은 구현할 때 탐색기에서 아이콘이 보이는지 확인한다.

### 8.2 등록 상태 확인

- `Directory\shell\MDFileViewer\command`의 기본값에서 exe 경로를 꺼내 지금 exe와 비교한다.
  → `NotRegistered` / `Registered` / `RegisteredElsewhere(path)`.

### 8.3 Windows 11 제약

- 위 방식(정적 verb)은 Windows 11 새 컨텍스트 메뉴의 최상단에 나오지 않고 "더 많은 옵션 표시" 안에 나온다.
- 최상단에 나오려면 `IExplorerCommand` COM 처리기와 패키지 ID(MSIX 또는 sparse package, 서명 필요)가 있어야 한다 → P2.

### 8.4 테스트 가능성

- `IRegistryAccess`의 루트 경로를 바꿀 수 있게 해, 통합 테스트는 `HKCU\Software\MDFileViewer.Tests\<GUID>\Classes`에
  실제로 쓰고 읽은 뒤 지운다. 실제 `Software\Classes`는 테스트에서 건드리지 않는다.

### 8.5 md 파일 연결 — 기본 프로그램 등록 (01 F-46, 2026-11-30)

md 파일을 두 번 눌렀을 때 이 앱으로 열리게 한다. §8.1(우클릭 메뉴)과 같은 루트(`HKEY_CURRENT_USER\Software\Classes`)에 쓰지만 키는 겹치지 않는다.
`<ProgID>`는 `MDFileViewer.Markdown`(`AppConstants.MarkdownProgId` — 배포한 뒤에는 바꾸지 않는다), `<exe>`는 등록할 때 실행 중인 exe의 전체 경로다.

| 키 | 값 | 뜻 |
|----|----|----|
| `<ProgID>` | (기본값) `Markdown 문서` | 파일 형식 설명(탐색기 "유형" 열) |
| `<ProgID>\DefaultIcon` | (기본값) `<exe>,0` | 파일 아이콘 |
| `<ProgID>\shell\open\command` | (기본값) `"<exe>" "%1"` | 여는 명령 — 앱은 md 파일 경로 인수로 시작한다(§9 `OpenFile`) |
| `<ProgID>\PreviousDefaults` | 값 이름 `.md`·`.markdown`, 데이터는 등록 전의 기본값 | 해제할 때 되돌릴 값. 등록 전에 기본값이 없었으면 값도 없다 |
| `.md`, `.markdown` | (기본값) `<ProgID>` | 이 확장자의 기본 ProgID |
| `.md\OpenWithProgids`, `.markdown\OpenWithProgids` | 값 이름 `<ProgID>`, 데이터 빈 문자열(REG_SZ) | "연결 프로그램" 목록에 넣는다 |

- **근거 (2026-11-30 Microsoft Learn·Inno Setup 문서에서 확인):** 확장자 키의 기본값을 ProgID로 둔다("Set the default value of the extension
  subkey to the ProgID", File Types). 현재 사용자에게만 보이게 하려면 `HKCU\Software\Classes` 아래에 만든다(Default Programs).
  기본값을 가져가는 앱은 `OpenWithProgids`에도 넣는다(File Types). `OpenWithProgids`의 값은 이름이 ProgID이고 형식은 REG_NONE이나 REG_SZ,
  데이터는 빈 문자열이다("How to Include an Application in the Open With Dialog Box"). `IRegistryAccess`는 문자열만 쓰므로 REG_SZ를 쓴다.
- **서비스:** `FileAssociationService(IRegistryAccess)`(Core) — `Register(exePath)`, `Unregister()`.
  - `Register`: ProgID 키 → 확장자마다 (이전 기본값 적기 → `OpenWithProgids` → 기본값) 순서로 쓴다. 확장자의 기본값이 다른 앱이면
    `PreviousDefaults`에 적고, 이미 이 앱이면 건드리지 않는다(덮어 설치가 다시 불러도 처음 적은 값을 지킨다). 기본값이 비어 있으면 예전에
    적어 둔 값을 지운다 — 남겨 두면 그사이 사용자가 지운 연결을 해제가 되살린다.
  - **실패 처리:** 처음 등록하다 실패하면 `Unregister`로 되돌리고 원래 예외를 다시 던진다. 되돌리기까지 실패하면 두 예외를 `AggregateException`으로
    묶어 `IOException`으로 던진다(원래 실패가 가려지지 않게). 이미 등록된 연결 위에 다시 등록하다 실패하면 되돌리지 않는다 — 잘 되던 연결까지
    지우지 않으려는 것이다(등록 여부는 `<ProgID>\shell\open\command`가 있는지로 본다).
  - `Unregister`: 확장자의 기본값이 이 앱의 ProgID일 때만 바꾼다 — `PreviousDefaults`에 값이 있으면 그 값으로, 없으면 기본값을 지운다.
    다른 앱이 기본값이면 그대로 둔다. `OpenWithProgids`에서는 이 앱의 값만 지우고, 끝으로 `<ProgID>` 키를 통째로 지운다.
    확장자 키와 `OpenWithProgids` 키 자체는 다른 앱이 쓰므로 지우지 않는다(비어 있어도 남는다 — Inno Setup의 파일 연결 예제도 값만 지운다).
  - `HKCU`만 읽고 쓴다. 전체 사용자(`HKLM`)의 기본값은 건드리지 않으므로, 현재 사용자의 기본값을 지우면 그 값이 다시 보인다.
- **`IRegistryAccess.DeleteValue(keyPath, name)`** 를 더했다 — 값 하나만 지운다(키와 다른 값은 남는다). 키나 값이 없으면 아무것도 하지 않는다.
- **셸에 알리기:** 바꾼 뒤 `SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, NULL, NULL)`을 부른다(App `ShellChangeNotifier`). 부르지 않으면
  다시 시작할 때까지 바뀐 것이 반영되지 않을 수 있다(File Types). 앱이 직접 알리므로 설치 스크립트에 `ChangesAssociations`는 두지 않는다.
- **앱 쪽 처리:** `App.RunRegistrationRequest` → `ChangeFileAssociation(isRegister, isSilent)`. 탐색기 메뉴(`ChangeShellMenu`)와 같은
  예외(권한·보안·입출력·`InvalidOperationException`)를 `TryChangeRegistry`가 잡아 로그에 남기고 종료 코드 1로 끝낸다.
- **Windows의 기본 앱 선택 (제약):** Microsoft 문서는 "The choice of default should be user driven"이라고만 하고, 사용자가 이미 고른 앱이
  있을 때 확장자 기본값이 어떻게 되는지는 읽은 문서에 없었다. 그런 PC에서의 동작은 **확인하지 않았다**(05 22-2). 2026-11-30 이 PC의 `.md`는
  사용자가 고른 앱(`…\Explorer\FileExts\.md\UserChoice`)도, `HKCU`·`HKLM`의 기본값도 없고 `OpenWithProgids`에 다른 편집기 하나만 있었다.
- **알려진 한계:** ① 설치 폴더를 바꿔 다시 설치하면서 체크를 끄면 여는 명령이 옛 exe를 가리킨 채 남는다(우클릭 메뉴의 "다시 등록할까요?"에
  해당하는 확인이 없다 — 01 F-46 범위 밖). ② ProgID가 하나라, 포터블 exe로 등록한 연결도 설치본을 제거하면 함께 지워진다.
  ③ 되돌리는 이전 기본값의 앱이 그사이 제거됐어도 그 값을 그대로 되돌린다. ④ 전체 사용자(관리자 권한) 설치를 제거할 때의 `--unassociate`는
  제거 프로그램을 돌린 계정의 `HKCU`에 한다(`--unregister`와 같다, §15.1).
- **테스트:** `FileAssociationServiceTests` — §8.4와 같은 테스트 전용 루트에 실제로 쓰고 지운다. 실제 `Software\Classes`는 건드리지 않는다.

## 9. 명령줄 인수

```
MDFileViewer.exe [<폴더 또는 md 파일 경로>]
MDFileViewer.exe --new-window [--at=<X>,<Y>] <md 파일 경로>
MDFileViewer.exe --register
MDFileViewer.exe --unregister
MDFileViewer.exe --associate
MDFileViewer.exe --unassociate
```

- 해석 결과는 `StartupRequest`: `None` / `OpenFolder(path)` / `OpenFile(path)` / `Register` / `Unregister` / `Associate` / `Unassociate` / `InvalidPath(raw)`.
- `--associate`/`--unassociate`(§8.5)도 `--register`/`--unregister`처럼 메인 창 없이 처리하고 종료 코드(0 성공, 1 실패)로 끝낸다. `--silent`도 같다.
- 보정 규칙: 앞뒤 따옴표 제거 → `X:"` 형태는 `X:\`로 바꿈 → `Path.GetFullPath`로 절대 경로화.
- `--new-window`·`--at=X,Y`(01 F-52)는 요청 종류를 바꾸지 않는 꼬리표다 — `CommandLineParseResult.IsNewWindow`·`WindowPosition`. `--at`의 값이 정수 두 개가 아니면 버린다(`IgnoredArguments`). §17.35.
- 알 수 없는 옵션(`--`로 시작)과 두 번째 이후 경로는 쓰지 않고 `IgnoredArguments`로 돌려준다(호출자가 로그에 남긴다).
- md가 아닌 파일 경로를 받으면 실패로 끝내지 않고 그 파일이 있는 폴더를 연다(`OpenFolder`). 탐색기 메뉴는 md 파일에만 붙으므로 손으로 넘긴 경우뿐이다.
- 해석은 경로 존재 확인(`Directory.Exists`·`File.Exists`)을 하므로, 끊긴 UNC 경로에서는 오래 걸릴 수 있다. 앱은 UI 스레드 밖에서 해석한다(Phase 4).
- `--register`/`--unregister`는 메인 창 없이 처리하고, 결과를 메시지 상자로 보여 준 뒤 종료 코드(0 성공, 1 실패)로 끝낸다.
- 이미 열린 창이 있고 설정이 "창 하나로 열기"면, 받은 인수를 그대로 그 창에 넘기고 종료 코드 0으로 끝낸다(§17.14). 넘겨받은 쪽이 같은
  해석기로 푼다 — 상대 경로는 넘긴 쪽의 작업 폴더가 기준이다.

## 10. 설정 파일

위치: `%APPDATA%\MDFileViewer\settings.json`. 쓸 때도 임시 파일 → 교체 방식을 쓴다.

```json
{
  "version": 1,
  "window": { "left": 120, "top": 80, "width": 1440, "height": 900, "isMaximized": false },
  "layout": { "treePanelWidth": 320, "editorSplitRatio": 0.5, "isOutlineVisible": false },
  "theme": "System",
  "lastFolder": "D:\\Docs",
  "editor": { "showLineNumbers": true, "wordWrap": true, "fontSize": 14 },
  "favorites": ["D:\\Docs", "C:\\Notes"],
  "tabs": { "files": [{ "path": "D:\\Docs\\a.md", "isPreview": false }], "activeIndex": 0 },
  "declinedShellReregistrationExe": null,
  "openInSingleWindow": true
}
```

- `theme`: `System` | `Light` | `Dark`.
- `declinedShellReregistrationExe`: 탐색기 메뉴 재등록 제안을 `[나중에]`로 거절한 exe 경로. 이 exe로 시작하면 다시 묻지 않는다(01 F-13, 2026-11-18).
- `openInSingleWindow`: 이미 열린 창에서 열지(기본 `true`), 실행할 때마다 새 창을 열지(01 F-23, 2026-11-22). 메뉴에서 바꿀 때 바로 쓰고,
  창을 닫을 때는 이 항목만 파일의 값을 다시 읽어 그대로 쓴다 — 다른 창이 바꾼 값을 시작할 때 읽은 값으로 되돌리지 않게. 이때는
  `ISettingsStore.TryLoad()`로 읽는다: 손상된 파일을 옮기지 않고, 읽지 못하면 `null`을 돌려주어 그 창이 가진 값을 그대로 쓴다
  (`Load()`는 읽지 못하면 기본값을 돌려주므로, 사용자가 끈 값을 기본값 `true`로 덮어쓸 수 있었다 — 리뷰 2026-11-22).
- 알 수 없는 필드는 무시하고, 없는 필드는 기본값을 쓴다. `version`은 형식이 바뀔 때 이전 형식을 옮기는 데 쓴다.
- 항목 하나의 형식이 틀리면(모르는 테마 이름, 객체 자리에 문자열 등) 그 항목만 기본값을 쓴다(2026-11-18).
- 파일 자체가 JSON 객체가 아니면 → 기본값으로 시작하고 원본을 `settings.json.bak`으로 옮긴다.
- 쓰기: 같은 폴더의 `settings.json.<GUID>.tmp`에 쓰고 디스크까지 내려 쓴 뒤(`Flush(true)`) 바꿔 끼운다 — 창 여러 개가 함께 써도 임시 파일이 겹치지 않는다.

## 11. PoC 확인 항목 (Phase 1)

구현 방식이 문서·경험만으로 확정되지 않는 항목이다. 결과를 이 표에 적고 관련 절을 고친다.

- **실행:** 2026-11-17. 저장소 밖 임시 폴더에 만든 시험 앱(WPF + WebView2 SDK 1.0.4314.35, Runtime 157.0.4341.46)이 각 항목을
  자동으로 실행하고 결과를 JSON으로 남겼다. 입력 시험은 시험 창이 맨 앞일 때만 보냈다. PoC-4는 Core.Tests의 테스트로 확인했다.

| ID | 확인할 것 | 실패 시 대안 | 결과 |
|----|-----------|--------------|------|
| PoC-1 | `IsScriptEnabled=false`에서 `ExecuteScriptAsync`로 본문 교체·스크롤 제어가 되는가, CSP와 충돌하지 않는가 | 안 B (§6.2) | ✅ 통과 — 본문 교체·읽기·`scrollIntoView`·`scrollTo` 동작. CSP `script-src 'none'`과 함께 써도 된다. 템플릿·본문의 `<script>`, `onerror`는 실행되지 않음 → **안 A 확정** |
| PoC-2 | 가상 호스트 + `<base href>`로 `../` 상대 이미지와 UNC 경로 문서의 이미지가 보이는가 | `WebResourceRequested`로 로컬 파일 응답 | ✅ 통과 — `../img/pic.png`, `../한글 폴더/pic2.png`(자동 퍼센트 인코딩), `\\localhost\C$\…` UNC 매핑 모두 표시. `<base href>`를 스크립트로 바꿔도 반영됨 |
| PoC-3 | WebView2에 포커스가 있을 때 앱 단축키(`Ctrl+E/S/B/O`, `F1`, `F5`)가 WPF로 전달되는가 / `Ctrl+휠`·`Ctrl+=`·`Ctrl+-` 줌과 `ZoomFactorChanged` 동기화 / `AreBrowserAcceleratorKeysEnabled=false`의 영향 | `AcceleratorKeyPressed` 처리, 템플릿 쪽 키 처리(안 B) | ✅ 통과 — 문서 포커스 상태에서 8개 키 모두 WPF `PreviewKeyDown`으로 전달, `F5` 새로고침·`Ctrl+=/-/0` 줌은 WebView2가 하지 않음(앱이 처리). `Ctrl+휠`은 1.0→1.1 줌 + `ZoomFactorChanged` 발생, 코드로 바꾼 `ZoomFactor`는 이벤트 없음. `Ctrl+O`는 미시험(Phase 4 E2E에서 확인) |
| PoC-4 | .NET 10에서 CP949 디코딩에 추가 패키지가 필요한가 | 필요하면 승인 요청, 거절되면 CP949 미지원 + 안내 | ✅ 통과 — 추가 패키지 없이 `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)`만으로 동작. 엄격한 UTF-8 디코더는 CP949 바이트에서 `DecoderFallbackException`을 낸다 (`TextEncodingPlatformTests` → Phase 2에서 `TextFileCodecTests`로 흡수) |
| PoC-5 | 2MB 넘는 문서를 `ExecuteScriptAsync`로 넣을 수 있는가 | `WebResourceRequested` + `Navigate` (§6.2) | ✅ 통과 — ASCII 3MB 154ms, 한글 150만 자 372ms. 대안 불필요 |
| PoC-6 | `<base>`가 있을 때 `#앵커` 클릭이 `NavigationStarting`으로 들어오는가 | 안 B에서 템플릿 스크립트로 앵커 처리 | ✅ 통과 — `#far`가 `<base href>#far`로 `NavigationStarting`에 들어오고, 취소하면 본문이 유지됨. `<base href>`를 문서 파일 URL로 두기로 결정(§6.2·§6.4). `_blank`는 `NewWindowRequested`만, `javascript:`는 이벤트 없음 |
| PoC-7 (2026-11-18) | `AllowExternalDrop=false`일 때 뷰어 위에 놓은 파일이 창의 WPF `PreviewDrop`으로 오는가 | `NavigationStarting`의 `file:` 이동을 드롭으로 넘김 (§17.10) | ❌ 오지 않는다 → 대안 채택 (2026-11-22, 시험 앱이 창 안에서 OLE 끌기를 시작하고 마우스를 WebView2 위로 옮겨 놓음, Runtime 157.0.4341.60). `AllowExternalDrop=false`: 끌기 결과가 `None`이고 창의 `PreviewDrop`도, WebView2 이벤트도 없다(사용자가 본 "뷰어 위에서는 안 열림"과 같다). `AllowExternalDrop=true`: 놓은 항목마다 `NewWindowRequested`가 `file:///…` 주소로 놓은 순서대로 온다(`IsUserInitiated=true`, 약 1ms 간격) — md 파일 1개, 2개, 폴더, `.txt`, 섞은 3개 모두. 공백은 `%20`으로 온다. `NavigationStarting`은 오지 않았다. 처음 대안에 적은 `NavigationStarting`이 아니라 `NewWindowRequested`를 드롭으로 넘긴다(§17.10) |
| PoC-8 (2026-11-22) | `CoreWebView2.Find`가 지금 설정(`IsScriptEnabled=false`, `AreBrowserAcceleratorKeysEnabled=false`, CSP `script-src 'none'`)에서 동작하는가, 기본 찾기 창 없이(`SuppressDefaultFindDialog`) 개수·위치를 받을 수 있는가 | 본문에 `<mark>`를 넣는 방식(렌더 결과 가공) | ✅ 통과 (시험 앱, SDK 1.0.4314.35, Runtime 157.0.4341.60) — `StartAsync` 뒤 `MatchCount`·`ActiveMatchIndex`(1부터)와 두 변경 이벤트가 온다. `FindNext`·`FindPrevious`는 끝에서 돌고 그곳으로 스크롤한다. 모든 곳 강조(노랑)·현재 위치(주황)·스크롤바 표시가 밝게·어둡게 바탕 모두에서 보인다(캡처 확인). 한글 찾기, 대소문자 구분 옵션 동작. 접힌 `<details>` 안도 센다. 포커스는 WPF 입력란에 그대로 남는다. 120만 자·2만 곳 문서에서 `StartAsync` 1.6초. **주의할 동작 4가지:** (1) 빈 찾을 글자로 `StartAsync`를 부르면(`SuppressDefaultFindDialog=true`) 끝나지 않는다(80초 넘게 대기 — 시간 제한으로 끊김) → 빈 글자는 부르지 않고 `Stop`한다. (2) 찾는 중에 본문(`innerHTML`)을 바꿔도 개수가 옛 값으로 남고 이벤트가 없다(다음 `FindNext`에서야 바뀜) → 본문을 바꾼 뒤 다시 시작한다. (3) `Stop` 뒤에도 `MatchCount`·`ActiveMatchIndex`는 마지막 값을 그대로 돌려주고 이벤트가 없다 → 앱이 자기 상태를 지운다. (4) `Stop` 뒤(세션 없음) `FindNext`는 SDK 문서("조용히 실패")와 달리 `InvalidOperationException`을 던졌다 → 세션이 있을 때만 부르고 예외를 잡는다. 찾은 곳이 없으면 개수 0·위치 0. |
| PoC-9 (2026-11-22) | 뷰어에서 Mermaid로 ```` ```mermaid ```` 블록을 그릴 수 있는가 — ① 지금 설정(`IsScriptEnabled=false`, CSP `script-src 'none'`)을 둔 채 앱이 `ExecuteScriptAsync`로 라이브러리를 넣는 방식, ② 스크립트를 켜고 CSP로 앱 폴더(`appassets.example`)의 스크립트만 허용하는 방식 | 숨긴 별도 WebView에서 SVG로 바꿔 넣기 | ①❌ ②✅ → **②로 채택, `mermaid` 11.17.2 (§17.16, 2026-11-22 사용자 승인).** 시험 앱, Runtime 157.0.4341.60, 실제 `viewer.html`·`viewer.css` 사용. **① 안 된다:** 라이브러리는 들어가지만(0.26초, `typeof mermaid`가 `object`) 그리지 못한다. 스크립트를 끈 페이지에서는 앱이 넣은 스크립트가 예약한 콜백 가운데 프라미스(마이크로태스크)만 실행되고 `setTimeout`·`requestAnimationFrame`·`MutationObserver` 콜백은 실행되지 않는다(직접 확인). Mermaid는 먼저 DOMPurify의 Trusted Types 콜백에서 "callback is no longer runnable"로 실패했고, `trustedTypes`를 가리니 끝나지 않고 멈췄다. **② 된다:** 상태 다이어그램(중첩 상태 포함)·순서도(한글)·시퀀스 다이어그램이 밝게·어둡게(`theme: 'dark'`) 모두 그려졌다(화면 확인). 문서 본문의 `<script>`·`onerror`, 다이어그램 글자에 넣은 `<img onerror>`·`<script>`·`click … "javascript:"`는 실행되지 않았다(`securityLevel: 'strict'`). 문법이 틀린 블록은 예외로 알 수 있어 원문을 그대로 둘 수 있다 — 다만 Mermaid가 `body` 끝에 남기는 오류용 요소는 지워야 한다. 인라인 `<script>`는 템플릿에 써도 CSP가 막으므로 앱 스크립트는 파일로만 둔다. **버전·라이선스:** 처음 시험한 12.3.0(단일 파일 5.5MB)은 `elkjs`(EPL-2.0 OR GPL-3.0)가 묶여 있었다. 모듈 빌드에서 ELK 조각만 빼면 상태 다이어그램·순서도가 "Failed to fetch dynamically imported module"로 실패했다(12.x는 기본 배치에 ELK 조각을 읽는다). 11.17.2(단일 파일 3.6MB)에는 ELK가 없고 같은 그림이 모두 그려져 이 판으로 정했다. **시간(11.17.2, 실제 `viewer.js`):** 그림 3개 + 틀린 블록 1개 문서가 라이브러리 읽기를 포함해 0.26초, 같은 본문을 다시 넣으면 기억한 그림으로 같은 호출 안에서(5ms). 12.3.0으로 잰 값: 첫 그림 0.28초, 뒤의 그림 0.02~0.12초, 상태 다이어그램 20개 문서 1.4초. **확인하지 않은 것:** 찾기·줌과의 관계(실제 앱), 대안(숨긴 WebView)의 구현 (05 12-7) |

## 12. 상수

매직 넘버를 쓰지 않고 `AppConstants`(Core)에 이름 있는 상수로 둔다.

| 이름 | 값 | 의미 |
|------|----|------|
| `ZoomSteps` | 0.5, 0.67, 0.75, 0.8, 0.9, 1.0, 1.1, 1.25, 1.5, 1.75, 2.0, 2.5, 3.0 | 줌 단계 (F-06) |
| `DefaultZoomFactor` | 1.0 | 시작 배율 |
| `PreviewDebounceMilliseconds` | 300 | 미리보기 갱신 대기 (F-09) |
| `DriveReadyTimeout` | 3초 | 드라이브 준비 확인 최대 대기 (§7.1) |
| `LargeFileWarningBytes` | 5 × 1024 × 1024 | 큰 파일 경고 기준 (F-04) |
| `StatusMessageDuration` | 3초 (`TimeSpan`) | 상태 표시줄 일시 메시지 표시 시간 |
| `ReadingCharactersPerMinute` | 500 | 읽는 시간 어림 — 1분에 읽는 글자 수(공백 제외) (F-49) |
| `RecoveryBackupDelay` | 2초 (`TimeSpan`) | 마지막 입력 뒤 편집 내용 백업까지 대기 (F-50) |
| `RecoveryListLimit` | 5 | 되살리기 대화상자에 이름을 적는 파일 수 (F-50) |
| `RecoveryShutdownWait` | 3초 (`TimeSpan`) | 창을 닫을 때 백업 정리를 기다리는 상한 (F-50) |
| `MarkdownExtensions` | `.md`, `.markdown` | 대상 확장자 |
| `EditorTabSize` | 4 | 탭 키 공백 수 |
| `DefaultEditorSplitRatio` | 0.5 | 편집기:미리보기 기본 비율 |
| `AppAssetsHostName` | `appassets.example` | 앱 리소스 가상 호스트 |
| `DocumentRootHostName` | `docroot.example` | 문서 루트 가상 호스트 |
| `ResourcesFolderName` | `Resources` | 출력 폴더 안 리소스 폴더 (§6.2) |
| `ViewerTemplateFileName` | `viewer.html` | 문서 표시 템플릿 |
| `ViewerStylesheetFileName` | `viewer.css` | 문서 스타일 |
| `ShellVerbKeyName` | `MDFileViewer` | 레지스트리 verb 키 이름 |
| `ShellMenuText` | `MDFileViewer로 열기` | 우클릭 메뉴 문구 |
| `MarkdownProgId` | `MDFileViewer.Markdown` | md 파일 연결의 ProgID — 레지스트리 키 이름 (§8.5). 배포 뒤에는 바꾸지 않는다 |
| `MarkdownTypeName` | `Markdown 문서` | md 파일 형식 설명 (§8.5) |
| `LogRetentionDays` | 7 | 로그 파일 보관 일수 |
| `WorkAreaFillRatio` | 0.9 | 시작 창이 모니터 작업 영역에 들어가지 않을 때 줄이는 비율 (§4.2, 03 §2.1) |
| `ZoomStepTolerance` | 0.001 | 줌 단계 비교 허용 오차 (§17.2) |
| `AutoRefreshDelay` | 0.5초 | 폴더·문서 변경 알림을 모았다가 다시 읽기까지 기다리는 시간 (§17.6) |
| `MinTreePanelWidth` / `DefaultTreePanelWidth` | 160 / 320 | 트리 패널 너비 (03 §2.1) |
| `MinEditorSplitRatio` / `MaxEditorSplitRatio` | 0.2 / 0.8 | 편집기:미리보기 비율 범위 — 밖이면 기본값 (§17.8) |
| `SettingsFileName` | `settings.json` | 설정 파일 (§10) |
| `HelpFileName` | `help.md` | 도움말 문서 (§17.4) |
| `ReleaseNotesFileName` | `release-notes.md` | 릴리즈 노트 문서 (§17.15) |
| `MaxEmbeddedImageBytes` | 10MB | HTML로 내보낼 때 파일 안에 넣는 그림 하나의 최대 크기. 넘으면 원래 주소로 남긴다 (§17.17) |
| `MaxHeadingLevel` | 6 | Markdown 제목의 가장 깊은 단계 — 서식 단축키와 제목 단계 드롭다운 (§17.19) |
| `EditorFontSizes` | 10, 11, 12, 13, 14, 16, 18, 20, 24, 28, 32 | 편집기 글꼴 크기 단계(DIP) (§17.30) |
| `DefaultEditorFontSize` | 14 | 편집기 글꼴의 기본 크기 — `Ctrl+0`, 설정값이 범위 밖일 때 (§17.30) |
| `RegexSearchTimeout` | 500ms | 편집기의 정규식·단어 단위 찾기 한 번에 주는 시간 (§17.31) |
| `CodeLanguageChoices` | 20개 | 언어 메뉴에 보이는 이름 (§17.29) |
| `DiagramLanguageName` | `mermaid` | 다이어그램 코드 블록의 언어 이름 (§17.16·§17.29) |
| `MaxFileNameLength` | 255 | 새 문서·이름 바꾸기에서 받는 파일 이름(확장자 포함)의 최대 길이 — NTFS의 한 구성 요소 한계 (§17.18) |
| `InstanceMutexName` | `MDFileViewer.Instance.<AppId>` | 앱이 켜져 있음을 설치·제거 프로그램에 알리는 뮤텍스 이름 (§15.1) |
| `PrimaryInstanceMutexName` | `MDFileViewer.Primary.<AppId>` | 열기 요청을 받는 창(먼저 뜬 앱)이 쥐는 뮤텍스 이름 (§17.14) |
| `OpenRequestPipeName` | `MDFileViewer.Open.<AppId>` | 열기 요청 파이프 이름의 앞부분. 뒤에 `.<Windows 세션 번호>`를 붙인다 (§17.14) |
| `OpenRequestTimeout` | 5초 | 열기 요청을 넘기고 답을 받기까지 기다리는 시간. 넘으면 자기 창을 연다 (§17.14) |
| `MaxOpenRequestBytes` | 128KB | 열기 요청 한 줄의 최대 크기. Windows 명령줄 길이(약 3만 2천 자)를 UTF-8로 담고 남는다 (§17.14) |
| `MaxDroppedFiles` | 20 | 한 번에 끌어다 놓아 여는 md 파일 수 (§17.10, 01 F-19) |
| `DefaultOutlinePanelWidth` / `MinOutlinePanelWidth` | 260 / 160 | 목차 패널 너비 (§17.12, 03 §2.6) |
| `FindDebounce` | 0.2초 | 찾기 입력이 멈춘 뒤 찾기까지 기다리는 시간 (§17.11, 01 F-20) |
| `MaxHighlightedBlockLength` | 50,000 | 구문 색상을 입히는 코드 블록의 최대 글자 수 — 넘으면 색 없이 표시 (§17.13, 01 F-22) |
| `HighlightLineTimeout` | 0.2초 | 코드 한 줄 토큰화 시간 제한 (§17.13) |
| `ViewerScriptFileName` | `viewer.js` | 뷰어 템플릿이 읽는 앱 스크립트 파일 (§17.16) |
| `DiagramLibraryFileName` / `DiagramLibraryVersion` | `mermaid.min.js` / `11.17.2` | 내장 Mermaid 파일과 그 버전 — 고지 파일·파일 내용과 맞는지 테스트가 본다 (§2, §17.16) |
| `HighlightCacheMaxLength` | 2,000,000 | 색 입힌 블록을 기억해 두는 코드 글자 수 합의 상한 — 넘으면 비운다 (§17.13) |

뷰어 스크립트에만 쓰는 값은 `viewer.js` 머리에 이름 있는 상수로 둔다 — `CACHE_LIMIT`(200, 기억해 두는 그림 수. 넘으면 전부 비운다),
`BLOCK_SELECTOR`(`pre > code.language-mermaid`), `DIAGRAM_CLASS`(`diagram`), `FAILED_ATTRIBUTE`(`data-diagram-failed`), `COPY_FEEDBACK_MS`(1500, 복사 단추의 "복사됨" 표시 시간, F-48).

WebView2에만 쓰는 값은 App의 `WebViewHost` 안에 이름 있는 상수로 둔다.

| 이름 | 값 | 의미 |
|------|----|------|
| `ViewerResponseTimeout` | 30초 | 템플릿 로드·스크립트 실행 최대 대기 (§6.2). 확인을 받은 큰 파일의 본문 전달도 넉넉히 끝나는 길이 |
| `MaxRecoveriesWithoutNewDocument` | 3 | 사용자가 새 문서를 열기 전까지 연달아 WebView2를 되살리는 횟수 (§13) |

## 13. 오류 처리

| 상황 | 처리 |
|------|------|
| 접근 거부, 파일 없음, 파일 잠김 | 사용자 문구로 알리고 계속 쓸 수 있게 한다. 로그에 경로와 예외 종류를 남긴다. |
| WebView2 Runtime 없음 | 시작할 때 `CoreWebView2Environment.GetAvailableBrowserVersionString()`으로 확인한다(빈 값이거나 `WebView2RuntimeNotFoundException`). 없으면 03 §10.2 대화상자("다운로드 페이지 열기"/"닫기")를 보여 주고 종료 코드 1로 끝낸다. 다운로드 페이지는 `https://developer.microsoft.com/microsoft-edge/webview2/`(2026-11-17 응답 확인). 이 경로는 Runtime이 설치된 PC에서 재현할 수 없어 Phase 11-6(깨끗한 PC)에서 확인한다. |
| WebView2 프로세스 실패 | `CoreWebView2.ProcessFailed`에서 `BrowserProcessExited`·`RenderProcessExited`면 `MarkdownView`의 WebView2 컨트롤을 새로 만들고(환경도 새로 만든다) 마지막 문서를 다시 표시한다. 다시 보여 줄 문서는 §6.2의 잠금 안에서 고르므로, 되살리는 사이 사용자가 연 새 문서가 먼저 표시됐으면 그 문서를 보여 준다(옛 문서가 새 문서를 덮지 않음). 되살리는 중에 새 컨트롤도 끝나면 지금 복구를 마친 뒤 한 번 더 되살린다. 렌더러를 죽이는 문서처럼 다시 보여 줄 때마다 끝나는 경우를 막으려고, 사용자가 새 문서를 열기 전까지 `MaxRecoveriesWithoutNewDocument`(3)번까지만 되살리고, 넘으면 오류 로그를 남기고 이후 표시 요청을 바로 "표시하지 못함"으로 끝낸다(앱을 다시 시작해야 한다). `RenderProcessUnresponsive`(몇 초마다 다시 옴)와 그 밖의 보조 프로세스 실패는 로그만 남긴다(SDK 문서: 스스로 복구됨). 브라우저 프로세스 강제 종료 → 복구·재표시를 E2E로 자동 확인한다(§14.3). |
| 새 요청에 밀린 요청의 늦은 실패 | 문서 열기·새로고침·트리 읽기는 새 요청이 오면 이전 요청을 취소하지만, 응답 없는 네트워크 드라이브처럼 취소에 반응하지 않는 읽기는 나중에 실패로 끝날 수 있다. 이런 실패는 화면(새 요청의 결과)을 바꾸지 않는다. 로그는 입출력·권한 예외면 정보로, 그 밖의 예외(결함일 수 있음)는 예외째 경고로 남긴다. 반대로 화면 표시까지 끝난 뒤 밀린 문서는 화면에 남아 있으므로 경로·상태 표시줄 값을 그 문서로 맞추되, 새 요청이 아직 읽는 중이면 "읽는 중" 상태는 그대로 둔다(앵커 이동은 하지 않음). 큰 파일 확인에서 "취소"하면 화면에 실제로 남아 있는 문서의 상태로 돌아간다(읽는 중이던 요청을 밀어낸 뒤라도 "읽는 중"에 머물지 않음). |
| 예상하지 못한 예외 | UI 스레드(`DispatcherUnhandledException`): 로그 → `Handled = true` → 오류 대화상자, 앱은 계속 쓴다. 작업(`TaskScheduler.UnobservedTaskException`): 로그 → `SetObserved` → UI 스레드에서 대화상자. 프로세스(`AppDomain.UnhandledException`): 로그 → 시스템 메시지 상자(프로세스는 끝난다). 대화상자는 한 번에 하나만 띄운다. **끝나는 중에 난 예외(2026-11-23):** 세션 종료를 받아들였거나(`OnSessionEnding`) 메인 창이 닫혔거나 앱이 끝나는 중(`OnExit`)이면 `ShutdownMonitor`가 "끝나는 중"으로 기억하고, 그 뒤의 UI 스레드 예외는 로그만 남기고 `Environment.Exit(1)`로 프로세스를 끝낸다(작업·프로세스 예외는 대화상자·메시지 상자를 띄우지 않는다). 예외를 처리됨으로만 두면 중단된 종료가 이어지지 않아 창 없는 프로세스가 남는다 — 설치 프로그램이 앱을 닫으려고 보낸 종료 요청(`WM_QUERYENDSESSION`)을 WPF가 처리하다 `System.Diagnostics.Tracing`을 읽지 못해 예외가 났고(앱을 켠 채 제거해 설치 폴더의 파일이 지워진 상태), 살아남은 프로세스 때문에 다음 설치가 멈췄다(사용자 보고, 앱 로그로 확인). 실제 종료 요청으로 다시 확인하지는 못했다(단위 테스트는 판단만 본다 — `ShutdownMonitorTests`). 주의: `Dispatcher.InvokeAsync`로 넘긴 작업의 예외는 `DispatcherUnhandledException`이 아니라 그 작업에 담긴다(2026-11-17 확인) — 전역 처리기로 보내야 하면 `BeginInvoke`를 쓴다. |
| 창을 닫은 뒤 프로세스가 남음 (2026-11-25) | **증상:** 창이 닫히고 앱의 종료 처리(`OnExit`)까지 끝났는데 프로세스가 남는다. 창이 없어 작업 표시줄에는 보이지 않고, 설치 프로그램은 뮤텍스(§15.1)로 앱이 켜져 있다고 본다(사용자 보고 — 세 개가 남아 설치가 막힘). **재현:** Debug 빌드를 파일 인수로 켜고 창이 뜬 지 0.2~0.5초 뒤(뷰어를 준비하는 도중) 닫기를 되풀이하면 72회 가운데 2회 남았다. 남은 프로세스는 스레드가 주 스레드 하나뿐이고 기다리는 상태였으며 WebView2 프로세스가 딸려 있었다 — 프로세스가 내려가며 불러온 DLL의 정리 코드를 도는 단계에서 멈춘 것이다(어느 DLL인지는 가리지 않았다). 사용자가 겪은 세 건은 뷰어 준비가 끝난 뒤 닫은 것이라 같은 원인인지는 확인하지 못했다. **처리:** ① `OnExit` 끝에서 `ProcessTerminator.Terminate`(`TerminateProcess`)로 그 단계를 거치지 않고 끝낸다 — 종료 코드는 그대로 넘긴다(`--register`의 0/1, 넘기고 끝난 실행의 0). 설정은 창을 닫을 때, 로그는 줄마다 이미 썼으므로 잃는 것이 없다. 종료자와 DLL 정리는 돌지 않는다. ② `ShutdownWatchdog`: 메인 창이 닫혔거나 `OnExit`에 들어온 뒤(세션 종료를 받아들인 것만으로는 시작하지 않는다 — 저장하지 않은 변경을 묻는 창에 답하는 동안 끝내면 그 변경을 잃는다, 리뷰 2026-11-25) `ShutdownGracePeriod`(10초)가 지나도 프로세스가 살아 있으면 경고 로그를 남기고 같은 방법으로 끝낸다 — `OnExit`까지 가지 못하고 멈춘 경우의 대비다(①의 멈춤은 다른 스레드가 이미 없는 단계라 이 감시로는 깨울 수 없었다 — 처음에 이것만 넣었을 때 재현에서 작동하지 않음을 확인). 끝나는 중에 난 예외(위 행)도 `Environment.Exit` 대신 같은 방법으로 끝낸다. ③ 가려내기용 로그: 시작 줄에 버전·빌드 종류·프로세스 번호, "메인 창이 닫혔습니다.", "종료 (코드 N)", "Windows의 종료 요청을 받아들였습니다." |
| 로그 | `%LOCALAPPDATA%\MDFileViewer\logs\yyyyMMdd.log`. 시작할 때 "오늘 − 7일"보다 이전 날짜 파일을 지운다(오늘 포함 8일치 보관). 잠긴 파일은 건너뛰고 다음 시작 때 다시 시도한다. 여러 창이 같은 파일에 쓰므로 공유 쓰기로 연다. 기록 실패는 앱을 멈추지 않는다. 문서 내용은 로그에 쓰지 않는다. |

## 14. 테스트 전략

- **원칙:** 작업과 테스트는 같은 변경에 넣는다. 테스트를 먼저 쓴다(RED → GREEN → 정리).
- **커버리지 목표:** Core 줄 커버리지 80% 이상 (`dotnet test --collect:"XPlat Code Coverage"`).

### 14.1 단위 테스트 (Core)

| 대상 | 주요 검증 |
|------|-----------|
| `CommandLineParser` | 인수 없음/폴더/파일/없는 경로/상대 경로/`C:"` 보정/`--register`/알 수 없는 옵션 |
| `ZoomViewModel` (+ `ZoomSteps`) | 다음·이전 단계, 단계 사이 값에서 이동, 범위 끝에서 버튼 비활성, 100% 리셋 |
| `MarkdownRenderer` | 표·작업 목록·각주·제목 id(한글, 중복) 출력, front matter 미출력, 빈 문서, 원시 HTML 유지, 원시 `<meta>`를 글자로(대소문자·탭·인라인·지운 뒤 재조립 시도), 코드의 `<meta>`는 그대로 |
| `DocumentUrlMapper` | 루트(드라이브·UNC), 문서 URL 인코딩(공백·한글·`#`·`%` 포함 경로), 왕복 변환, 루트 밖·다른 호스트 거부 |
| `ViewerScriptBuilder` | 값의 JSON 인코딩(따옴표·`</script>`·비ASCII·U+2028), 문서 표시 순서(`<base>` → 본문 → 맨 위로), 본문 교체·앵커·테마, 덮일 수 있는 `document.x` 미사용 |
| viewer 템플릿 (`ViewerTemplateTests`) | CSP 메타, `data-theme`, 스크립트가 쓰는 요소 id, CSS 절대 URL, 스크립트 없음, 색 토큰이 03 §4와 같음 |
| `LinkClassifier` | 외부/현재 문서 앵커/다른 md(앵커 포함)/로컬 파일·폴더/없는 파일/차단 스킴·내부 호스트/URL 디코딩 |
| `TextFileCodec` | BOM 판별, UTF-8 엄격 디코딩 실패 → CP949, 손상 바이트 → U+FFFD + `HasDecodingErrors`, 나타낼 수 없는 문자 → 예외, 줄 끝 판별(혼합 포함), 저장 시 형식 보존 |
| `DocumentViewModel` | (Phase 4) 열기·상태 표시줄 값, 앵커, 큰 파일 확인/취소(읽는 중 요청을 밀어낸 뒤 취소해도 "읽는 중"에 머물지 않음), 읽기 실패 종류별 문구, 표시 실패, 새 요청이 이전 요청 취소, 밀려난 요청의 늦은 실패가 새 문서를 덮지 않음(열기·새로고침, 결함성 예외는 경고 로그), 표시 뒤 밀린 문서를 기록하되 새 요청의 "읽는 중" 유지, 손상 안내, 새로고침은 본문만 교체. (Phase 7) 변경 표시, 저장 성공/실패, 미저장 확인의 저장/저장 안 함/취소 분기, 읽기 전용 |
| `FolderTreeService` | 드라이브 이름·시간 제한·실패 격리, 자식 항목(하위 폴더 먼저·md 파일 다음, 각각 이름순, 숨김·시스템·md 아닌 파일 제외), 실패 종류, 펼침 화살표 확인(하위 폴더나 md 파일) |
| `FolderTreeViewModel` | "내 PC"·드라이브, 지연 로딩·자리 표시, 폴더·md 파일 자식, 화살표 정리(md 파일만 있는 폴더는 화살표 유지), md 파일 노드는 펼치지 않음, 접근 거부, 시작 폴더 펼침(대상 폴더도 펼침, 숨김 폴더·UNC 공유 추가), 파일까지 펼치기(목록에 없는 파일 추가, 선택하지 않음), 선택, 보이는 행 번호, 새로고침(펼친 노드·파일 노드 유지, 접힌 노드는 새로 만들어 화살표 재확인, 대소문자만 바뀐 이름, 늦게 끝난 이전 읽기 무시, 밀려난 화살표 확인 중단, 파일을 고른 채 새로고침하면 그 폴더를 다시 읽고 같은 파일·없으면 폴더를 돌려줌, 다시 읽는 사이 사용자가 고른 선택 유지·화면 트리가 폴더로 옮긴 선택은 다시 고름), 겹친 이동이 목록에 없는 폴더·UNC 공유를 두 번 넣지 않음, 자식 교체는 컬렉션 변경 알림 한 번 |
| `MainViewModel` | 시작 인수(없음·폴더·파일·없는 경로), 트리 선택 흐름(md 파일은 열고, 폴더는 주소·제목만 바꾸고 문서 유지), 링크 종류별 처리(외부·앵커·다른 md — 트리 선택 이동·한 번만 열기, 로컬 파일·없는 파일·차단), 상태 메시지 시간, 폴더 열기, 새로고침(파일 선택 유지, 문서 한 번만 다시 읽기), 주소 이동(폴더·파일) |
| `WindowPlacement` | 작업 영역 안이면 그대로, 둘 다 넘치면 90%로 줄여 가운데(측정한 200% 모니터 값), 한쪽만 넘침, 90%가 최소 크기보다 작으면 최소 크기, 작업 영역이 최소 크기보다 작으면 작업 영역, 크기는 맞지만 밖으로 나감, 음수 좌표 모니터 |
| `ExternalLaunchPolicy` | 허용 스킴(`http`·`https`·`mailto`)과 거부 스킴(`file`·UNC·`javascript`·`ms-settings` 등), 상대 URI 거부, 탐색기 인수(공백·UNC 경로), 상대 경로·드라이브 상대 경로·따옴표 경로 거부 |
| `DisplayFormat` | 크기(B·KB·MB, 반올림 후 단위 결정 — 1,048,575 B는 `1 MB`), 시간대 변환, 인코딩·줄 끝 표기 |
| Mvvm (`BulkObservableCollection`, `RelayCommand<T>`) | 한 번의 Reset 알림, 재진입 방지, 매개변수 형 변환·실행 가능 여부 |
| `ShellIntegrationService` | 키 경로와 명령 문자열 생성, 상태 판별(가짜 `IRegistryAccess`) |
| `FileAssociationService` | ProgID·확장자 값, 다른 앱의 값 보존, 이전 기본값 되돌리기, 다시 등록, 중간 실패 시 되돌리기·되돌리기 실패 알림 (§8.5) |
| `JsonSettingsStore` | 왕복 저장, 누락 필드 기본값, 손상 파일 → `.bak` + 기본값 |

- **테마 사전 (2026-11-22):** `ThemeDictionaryTests`가 앱 프로젝트의 `Themes/Light.xaml`·`Dark.xaml`을 레포에서 직접 읽어(`RepositoryPaths.Root`) 03 §4 토큰과 비교한다 —
  기대값은 `ViewerTemplateTests.ColorTokens` 한 표를 viewer.css 테스트와 함께 쓴다. 앱 프로젝트를 참조하지 않고 파일만 읽는다.

### 14.2 통합 테스트 (Core, 실제 자원)

- 파일 시스템: 임시 폴더에 폴더·md·md 아닌 파일·숨김·시스템 폴더와 파일을 만들어 `FolderTreeService`를 확인한다.
- 접근 거부: 현재 사용자에게 폴더 목록 읽기를 거부하는 ACL을 잠시 걸어 재현한다(`FolderAccessDenial`). Git Bash에서 띄운 프로세스는
  관리자 토큰의 `SeBackupPrivilege`가 켜진 채 실행되어 ACL 검사를 건너뛰므로(2026-11-17 확인, PowerShell에서는 꺼져 있음), 테스트가
  먼저 자기 프로세스의 백업·복원 권한을 끈다(`ProcessPrivileges`). 탐색기에서 실행한 앱은 이 권한이 꺼져 있다.
- 정션 정리: .NET 10의 `Directory.Delete(recursive: true)`는 정션에서 `IOException`("매개 변수가 틀립니다")을 낸다(2026-11-17 재현).
  테스트 임시 폴더는 정션을 비재귀로 먼저 지운 뒤 재귀 삭제한다. 정리 실패는 삼키지 않고 테스트 실패로 드러낸다.
- 텍스트 저장: 실제 파일에 쓰고 바이트를 비교한다(BOM, 줄 끝, 안전 저장 중 실패 시 원본 유지).
- 레지스트리: §8.4의 테스트 전용 루트에 등록·상태 확인·해제를 하고 흔적이 남지 않는지 확인한다.
- **Phase 2 결과 (2026-11-17):** Core 테스트 124개 통과(Git Bash·PowerShell 양쪽), Core 줄 커버리지 94.4%·분기 93.2%.
  남은 `%TEMP%\MDFileViewer.Tests` 폴더 없음.
- **Phase 4 결과 (2026-11-17):** Core 테스트 382개 통과, Core 줄 커버리지 94.4%·분기 90.2%. E2E 14개 통과. 빌드 경고 0개.
- 늦게 끝나는 요청은 가짜의 `HeldCall<T>`로 재현한다 — 테스트가 끝내 줄 때까지 붙잡고, 취소에 반응할지(보통의 읽기) 반응하지 않을지
  (응답 없는 네트워크 드라이브, 시작한 화면 표시)를 고른다.
  호출이 실제로 시작될 때까지(`WaitUntilStartedAsync`) 기다린 뒤 다음 요청을 보내야 한다. 앞 단계(`Task.Run`)가 새 요청에 밀려 그 호출에
  닿지 않으면 테스트가 엉뚱한 이유로 통과한다(2026-11-17 한 번 겪음).

### 14.3 E2E

- 05의 E2E 시나리오를 FlaUI(UIA3)로 자동화한다. 빌드한 `MDFileViewer.exe`를 인수와 함께 실행하고 창을 조작한다.
- E2E는 실제 데스크톱 세션이 필요하므로 단위·통합 테스트와 따로 실행한다(`dotnet test tests/MDFileViewer.E2ETests`).
- 테스트할 exe 경로는 E2E csproj가 빌드할 때 어셈블리 메타데이터(`AppExePath`)로 넣는다. 앱 프로젝트는 빌드 순서만 참조한다(`ReferenceOutputAssembly="false"`).
- 설정 파일이 없는 세션은 `AppSession.DeclineShellReregistration`이 "탐색기 메뉴 다시 등록"을 거절한 설정(`declinedShellReregistrationExe` = 테스트 exe)을
  미리 만든다(2026-11-26). 설치본이 메뉴를 등록해 둔 PC에서는 테스트 exe를 띄울 때마다 확인 창이 뜨고, 기본 버튼이 "다시 등록"이라
  테스트가 보낸 `Enter`가 실제 레지스트리를 바꿀 수 있다. 호출자가 준 설정 파일이 이미 있으면 건드리지 않는다.
- 키보드·마우스 입력을 보내는 E2E는 앱 창이 맨 앞이어야 한다. Windows의 포커스 가로채기 방지 때문에 테스트가 띄운 창이 맨 앞으로
  오지 않을 수 있다(PoC-3에서 `Activate()`만으로는 실패). Phase 4에서 `AppSession.BringToForeground`(`AttachThreadInput` +
  `SetForegroundWindow` + `BringWindowToTop`)를 넣었다. 이 방식은 다른 창에 입력을 보내지 않는다. 맨 앞이 아니면 입력을 보내지 않고 테스트를 실패로 처리한다.
- 입력 안전 규칙(Phase 4): 클릭 직전에 다시 맨 앞인지, 누를 점이 앱 창 안인지, 그 점에 실제로 보이는 창이 앱 창인지(`WindowFromPoint`)
  확인한다 — 스크롤로 화면 밖에 나간 요소도 좌표를 돌려주고, 항상 위 창이 덮고 있으면 맨 앞이어도 클릭이 그 창으로 간다.
  입력을 보내는 E2E(클릭·`Ctrl+O`·`Enter`)는 실행 중에 사람이 PC를 쓰면 포커스를 빼앗겨 실패한다(2026-11-17, 같은 코드에서 실패 지점이
  바뀌며 실패하다 손대지 않을 때 14/14 통과). 이 실패는 안전 장치가 입력을 막은 것이다 — PC를 쓰지 않을 때 다시 돌린다.
  입력 없이 할 수 있는 조작은 UIA 패턴(`SelectionItem.Select`, `Toggle`, `Invoke`, `Value.SetValue`)으로 한다.
- 요소 찾기(Phase 4): 대화상자는 메인 창의 직속 자식 창(`OwnedWindows`)에서 찾는다 — FlaUI `ModalWindows`는 자손 전체를 뒤져 문서(WebView2)
  접근성 트리까지 내려가다 시간 초과가 났다. 문서 안 링크는 `Hyperlink` 형식과 이름으로 찾는다 — 이름만으로 찾으면 같은 글자의 목록 항목(`<li>`, 문서 폭 전체)이 잡힌다.
- 좌표와 배율(2026-11-18): 앱이 Per-Monitor V2라(§4.2) UIA 좌표는 물리 픽셀이다. `testhost.exe`는 매니페스트에 DPI 설정이 없어 DPI를 모르는
  프로세스로 뜨므로, `AppSession`이 첫 세션 전에 테스트 프로세스를 Per-Monitor V2로 바꾼다(실패하면 입력을 보내지 않고 멈춤). DIP로 정한 거리
  (트리 행 아이콘까지 28)는 `AppSession.DpiScale`을 곱한다 — 200% 모니터에서 그대로 쓰면 md 파일 행의 빈 화살표 칸을 눌러 선택되지 않았다
  (배율을 빼면 다시 실패함을 확인). 창이 작업 영역에 맞춰 작아지면 행이 트리 아래 끝에서 가로 스크롤 막대에 덮일 수 있어, 행을 누르기 전에
  UIA `ScrollItem.ScrollIntoView`로 화면 안에 들인다(앱이 세로로만 처리하므로 가로 스크롤 확인에 영향이 없다). 맨 앞을 빼앗기면 실패 메시지에
  맨 앞 창의 프로세스를 남긴다 — 메신저 알림(카카오톡)이 창을 가져가 실패한 적이 있다.
- 트리 가로 스크롤 E2E(2026-11-17)는 샘플에 이름이 아주 긴 폴더 두 단계와 md 파일 40개를 만들어 가로·세로 스크롤이 생기게 한다. 시작할 때 앱이
  선택한 행을 보이게 스크롤하므로, 그 문서가 열리고 선택된 뒤 잠깐 기다렸다가 가로 스크롤을 0으로 놓고 시작한다.
- 전역 예외 처리는 Debug 빌드에서만 환경 변수 `MDFILEVIEWER_E2E_FAULT`(`dispatcher`·`task`)로 강제로 일으켜 확인한다. Release 빌드에는 이 코드가 없다.
- 그림 표시는 화면을 찍어 그림 가운데 색을 본다(`Capture.Element`, FlaUI가 이미 쓰는 `System.Drawing.Common`). 디스플레이 색 관리로 `#2F6FDE`가
  (67,111,214)로 찍혀(2026-11-17) 채널마다 ±40을 허용한다 — 흰 배경·깨진 그림 아이콘과는 확실히 구분된다. 루트 전환은 두 번째 샘플을 임시 폴더
  (레포와 다른 드라이브)에 만들어 주소 표시줄로 열어 확인하고, 같은 드라이브면 실패로 알린다. 이전 화면의 그림을 잘못 보지 않도록 그림 없는 문서를 거친다.
- E2E 샘플 폴더는 레포의 `tests\.e2e-samples\MDFileViewer.E2E\<guid>\문서 폴더`(git 무시)에 만든다(2026-11-22). 트리 뿌리가 "내 PC"라
  샘플의 조상 폴더가 모두 펼쳐지는데, `%TEMP%` 아래에 두었을 때는 `%TEMP%`(바로 아래 항목 1,000개 이상)가 통째로 펼쳐져 고른 행이 화면 밖에
  남는 실패가 실행마다 다른 테스트에서 났다. 조상 폴더의 항목이 적은 위치에 둔다. 요소를 찾지 못하면 그 순간의 창 화면을
  `%TEMP%\MDFileViewer.E2E\failures\`에 남긴다(`AppSession.WaitForOrCapture`).
- WebView2 복구 E2E는 앱 프로세스가 직접 띄운 `msedgewebview2` 프로세스(부모 번호가 앱이고 앱보다 늦게 시작한 것, `ProcessTree`)만 끝낸다.
  사용자가 쓰는 다른 프로그램의 WebView2는 건드리지 않는다.
- 환경에 기대지 않기(2026-11-21): E2E는 Windows 앱 모드(밝게/어둡게)와 사용자가 켜 둔 다른 MDFileViewer 창에 기대지 않는다. 테마 E2E는
  밝게를 먼저 고른 뒤 어둡게를 고르거나, 레지스트리 `AppsUseLightTheme`를 읽어 기대값으로 쓴다(복원 확인은 앱 모드와 반대 테마를 고른다 — 같은 쪽이면
  "시스템 설정 따르기"로도 같은 색이다). WebView2 데이터 폴더는 E2E 전용으로 준다(§17.9).
- 문서 영역의 위치(2026-11-21): 뷰어 컨트롤(`MarkdownView`)은 UIA에서 AutomationId `DocumentViewer`로 찾을 수 없었다. 문서 배경색·`Ctrl+휠` 위치는
  문서 안 요소(첫 제목)의 사각형을 기준으로 잡는다 — 제목 왼쪽 20 DIP는 본문 여백이라 배경색이다. 마우스 입력 전 확인은 `SafeInput.EnsureCanSendAt`으로 모았다.
- 탐색기 우클릭 메뉴 3종은 탐색기 자체를 조작해야 하므로 실제 탐색기에서 수동으로 확인한다. 메뉴가 넘기는 인수 형태(`"%1"`, `"%V"`)로 exe를 실행하는 경우는 E2E로 자동화한다.

### 14.4 테스트로 다루지 않는 부분

- WPF View 배치, WebView2 래퍼, 테마 적용(DWM 제목 표시줄) — E2E와 수동 확인으로 검증한다.

## 15. 빌드·실행 명령

```powershell
dotnet build                                                                # 저장소 루트 (MDFileViewer.slnx)
dotnet test tests/MDFileViewer.Core.Tests                                   # 단위·통합 테스트
dotnet test tests/MDFileViewer.Core.Tests --collect:"XPlat Code Coverage"   # 커버리지
dotnet test tests/MDFileViewer.E2ETests                                     # E2E (데스크톱 세션 필요, 앱 창이 뜬다)
dotnet run --project src/MDFileViewer -- "D:\Docs"
.\publish-portable.bat                                                      # 포터블 exe → ReleasePortable\
.\publish-setup.bat                                                         # 설치 파일 → ReleaseSetup\ (Inno Setup 6 필요)
```

### 15.1 배포 (2026-11-17 사용자 결정 — System3SWTools와 같은 방식)

- 두 배포본 모두 자체 포함(`SelfContained`, `win-x64`)이라 대상 PC에 .NET을 설치하지 않는다. WebView2 Runtime은 필요하다(없으면 앱이 안내, §13).
- **버전:** `Directory.Build.props`의 `<Version>` 한 곳만 고친다. 배치 파일이 `dotnet msbuild -getProperty:Version`으로 읽어 파일 이름과
  설치 파일 버전(`ISCC /DMyAppVersion=`)에 넣는다. `setup.iss`를 직접 컴파일하면 버전이 `0.0-dev`로 보여 실수를 알 수 있다.
- **포터블:** `publish-portable.bat` → 발행 프로필 `win-x64-singlefile`(`PublishSingleFile`, 네이티브 라이브러리·콘텐츠까지 exe에 넣음)
  → `ReleasePortable\MDFileViewer-Portable-<버전>.exe` 하나.
- **설치 파일:** `publish-setup.bat` → 발행 프로필 `win-x64-folder`(폴더에 펼침, 첫 실행 추출 없음) → Inno Setup(`installer\setup.iss`)
  → `ReleaseSetup\MDFileViewer-Setup-<버전>.exe`.
  - 사용자 단위 설치(`PrivilegesRequired=lowest`, 기본 `%LOCALAPPDATA%\Programs\MDFileViewer`, UAC 없음). 설치 화면에서 전체 사용자 설치도 고를 수 있다.
  - 한국어 설치 화면, 시작 메뉴 바로 가기, 바탕 화면 바로 가기(선택), 설치 뒤 실행(선택), 제거 지원.
  - **탐색기 메뉴 등록 (2026-11-24, 01 F-13, 05 14-1):** `[Tasks]`의 `shellmenu` — `unchecked` 플래그가 없어 기본으로 켜져 있다.
    켜져 있으면 `[Run]`에서 `MDFileViewer.exe --register --silent`를 부른다(`runhidden waituntilterminated runasoriginaluser; Tasks: shellmenu`).
    설치 스크립트가 레지스트리를 직접 쓰지 않는다 — 키 목록은 앱(§8) 한 곳에만 둔다. `runasoriginaluser`는 전체 사용자(관리자 권한) 설치에서도
    설치하는 사람의 `HKCU`에 등록되게 한다. 덮어 설치는 지난번 선택에서 시작한다(Inno Setup 기본 `UsePreviousTasks=yes`). 체크를 꺼도 이미 있는
    등록을 지우지 않는다. 등록이 실패해도(종료 코드 1) 설치는 계속된다 — 앱의 `⋯` 메뉴로 다시 등록할 수 있다.
  - **md 파일 기본 프로그램 등록 (2026-11-30, 01 F-46, §8.5, 05 22-1):** `[Tasks]`의 `mdassoc` — `Flags: unchecked`라 처음에는 꺼져 있다
    (탐색기 메뉴와 반대 — md 파일을 여는 앱을 바꾸는 일이라 고른 사람에게만 한다). 켜져 있으면 `[Run]`에서
    `MDFileViewer.exe --associate --silent`를 부른다(플래그는 `--register` 줄과 같다, `Tasks: mdassoc`). `[UninstallRun]`은 작업 조건 없이
    `--unassociate --silent`를 부른다(`RunOnceId: "UnassociateMarkdown"`) — 등록한 적이 없으면 아무것도 바꾸지 않는다.
    탐색기 메뉴와 같은 이유로 `[Registry]` 항목을 쓰지 않고(키 목록은 앱 한 곳), 셸에 알리는 일도 앱이 하므로 `ChangesAssociations`를 두지 않는다
    (Inno Setup FAQ의 파일 연결 예제는 `[Registry]` 5줄 + `ChangesAssociations=yes`다 — 같은 일을 앱이 한다).
    2026-11-30 이 PC의 Inno Setup 6으로 임시 폴더에 컴파일해 성공을 확인했다(설치 화면을 띄워 보지는 않았다).
  - **스크립트의 한글 문구:** `setup.iss`는 ASCII만 쓴다(04 §4). 스크립트가 더하는 한글 문구는 `installer\Korean.custom.isl`(UTF-8 BOM,
    `[CustomMessages]`)에 두고 `MessagesFile: "compiler:Languages\Korean.isl,Korean.custom.isl"`로 읽어 `{cm:ShellMenuTask}`처럼 쓴다.
    `InstallerScriptTests`가 스크립트가 ASCII인지, 메시지 파일에 BOM과 문구(`ShellMenuTask`·`ShellMenuGroup`·`AssociateTask`)가 있는지, 작업·실행·제거 줄의 모양을 확인한다.
    2026-11-24 이 PC의 Inno Setup 6으로 임시 폴더에 컴파일해 성공을 확인했다(설치 화면을 띄워 보지는 않았다).
  - `AppId`는 업그레이드 식별자라 바꾸지 않는다.
  - **실행 중 확인 (2026-11-22, 05 9-7):** `AppMutex=MDFileViewer.Instance.<AppId>` — 이 이름의 뮤텍스가 있으면 설치·제거 프로그램이 "앱을 모두 닫고 확인을 누르라"고 안내하고, 취소하면 끝낸다(Inno Setup 도움말 `AppMutex`). 앱은 메인 창을 띄우는 실행에서만 시작할 때 이 뮤텍스를 만들어 끝날 때까지 쥔다(`App._instanceMutex`, 이름은 `AppConstants.InstanceMutexName`). `--register`·`--unregister` 실행은 만들지 않는다 — 제거 프로그램이 부르는 `--unregister --silent`와 겹치지 않게. 권한이 다른 실행이 먼저 만든 뮤텍스라 열지 못하면(`NamedMutex.TryOpen`이 `null`) 뮤텍스 없이 창을 띄운다 — 먼저 켜진 창이 뮤텍스를 쥐고 있어 설치 프로그램의 확인은 그대로 걸리고, 그 창만 닫히면 남은 창은 확인에 잡히지 않는다(알려진 한계, 2026-11-23). 이름이 같은지는 `InstallerScriptTests`가 확인한다. 이 확인이 없을 때는 앱을 켠 채 제거하면 잠긴 파일을 지우지 못해 "일부를 삭제할 수 없었다" 경고와 함께 설치 폴더가 남았다(사용자 보고). 포터블 exe나 개발 빌드가 켜져 있어도 같은 안내가 나온다(같은 뮤텍스). 조용한 제거(`/VERYSILENT`)에서 어떻게 되는지는 도움말에 없어 확인하지 않았다.
  - 제거해도 사용자 데이터(`%LOCALAPPDATA%\MDFileViewer` — 로그·WebView2 데이터)는 남긴다.
  - 탐색기 우클릭 메뉴 해제(`--unregister`)를 제거 단계에 넣는 것은 Phase 9(메뉴 등록 구현)에서 한다.
- 측정(2026-11-17, 버전 0.1.0):
  - 포터블 exe 158MB. 이름을 바꿔 다른 폴더에서 실행해도 문서가 표시되고(viewer.css 적용), 200% 모니터에서 시작 창 맞춤도 같았다.
    첫 실행은 `%TEMP%\.net\<exe 이름>\`에 약 142MB를 풀어 문서 표시까지 약 12초 걸렸다. `AppContext.BaseDirectory`가 그 폴더를 가리켜 `Resources`를 찾는다.
  - 설치 파일 52MB, 설치 폴더 파일 280개. 조용한 설치(`/VERYSILENT /CURRENTUSER /DIR=…`) → 실행(문서 제목 확인) → 제거에서 설치 폴더·제거 정보
    (`HKCU\…\Uninstall\{AppId}_is1`)·시작 메뉴 바로 가기가 모두 지워졌다.
- 배치 파일 안전장치: 버전 값은 숫자와 점만 받는다(msbuild 오류 줄이 버전으로 들어가지 않게). 이전 발행 폴더를 지우지 못하면(그 폴더의 exe가 실행 중)
  멈춘다 — `rmdir`은 잠긴 파일이 있어도 실패 코드를 주지 않아 폴더가 남았는지 다시 확인한다(파일을 잠가 재현). 경로를 출력하는 줄은 괄호 블록 밖에 둔다
  (경로의 `)`가 블록을 일찍 닫는다).
- 산출물 폴더 `ReleasePortable\`·`ReleaseSetup\`은 커밋하지 않는다(`.gitignore`). 발행 프로필(`*.pubxml`)은 커밋한다.
- 배치 파일은 더블클릭으로 실행해도 결과를 볼 수 있게 끝(성공·실패 모두)에 `pause`가 있다.
- 두 배치 파일 모두 산출물 폴더에 사용법 매뉴얼 `docs/manual.md`를 `manual_<버전>.md`로 함께 복사한다(배포본과 매뉴얼을 한 묶음으로 넘기기 위해,
  System3SWTools와 같은 방식). 복사하지 못하면 경고만 하고 배포본은 그대로 둔다. 설치 파일 안에는 넣지 않는다(2026-11-18 사용자 결정).

### 15.2 라이선스와 제3자 고지 (2026-11-18 사용자 결정)

- **이 앱:** MIT 라이선스, 저작권자 `SYONG`(사용자 닉네임). 원문은 레포 루트 `LICENSE`(`Copyright (c) 2026 SYONG`).
- **배포본에 들어가는 제3자 구성 요소와 라이선스** (NuGet 패키지 nuspec·동봉 파일로 확인, 2026-11-18):

  | 구성 요소 | 버전 | 라이선스 | 저작권 표기 (출처) |
  |-----------|------|----------|---------------------|
  | Markdig | 1.6.0 | BSD-2-Clause | Alexandre Mutel (nuspec `copyright`) |
  | AvalonEdit | 6.3.1.120 | MIT | 2000-2025 AlphaSierraPapa for the SharpDevelop Team (nuspec) |
  | TextMateSharp · TextMateSharp.Grammars | 2.0.5 | MIT | 2021 Daniel Peñalba (저장소 `LICENSE.md`, nuspec `authors`) |
  | Onigwrap (TextMateSharp의 전이 의존성) | 1.0.11 | MIT + 패키지 `THIRD-PARTY-NOTICES.TXT`(Oniguruma BSD-2-Clause 등) | 2024 Aikawa Yataro (nuspec) / Oniguruma 2002-2021 K.Kosako |
  | mermaid (내장 `mermaid.min.js`) | 11.17.2 | MIT | 2014-2022 Knut Sveidqvist (패키지 `LICENSE`) |
  | mermaid에 묶인 구성 요소 | (파일에 묶인 판) | MIT 18개(cytoscape, dagre-d3-es, dayjs, katex, marked, roughjs, stylis, uuid 등) · ISC(d3) · BSD-3-Clause(d3-sankey) · Apache-2.0(DOMPurify — MPL-2.0과 택일이라 Apache-2.0을 고름) | 구성 요소별 저작권 줄은 고지 파일에 적음 (각 npm 패키지의 `LICENSE`·`package.json`) |
  | Microsoft.Web.WebView2 (SDK) | 1.0.4314.35 | Microsoft BSD 계열 (패키지 `LICENSE.txt`) + 패키지 `NOTICE.txt` | Microsoft Corporation |
  | .NET 런타임 (`Microsoft.NETCore.App`) | 10.0.x | MIT (런타임 팩 `LICENSE.TXT`) + 자체 `THIRD-PARTY-NOTICES.TXT` | .NET Foundation and Contributors |
  | Windows Desktop 런타임 (WPF) | 10.0.x | MIT (런타임 팩 `LICENSE`) | .NET Foundation and Contributors |

  self-contained 배포라 .NET·WPF 런타임이 배포본에 들어간다. 테스트 전용 패키지(xUnit, FlaUI, coverlet 등)는 배포본에 들어가지 않아 넣지 않는다.
  WebView2 Runtime은 배포본에 넣지 않고 사용자 PC의 것을 쓴다(§13).
- **mermaid 고지의 범위 (2026-11-22):** `mermaid.min.js`는 여러 라이브러리를 한 파일로 묶은 배포본이다. mermaid가 직접 쓰는 구성 요소는 이름·저장소·
  저작권 줄과 라이선스 원문을 고지 파일에 적었다. 그 구성 요소들이 다시 쓰는 것(`d3-*` 모듈 등)은 원문을 옮기지 않고 저장소를 가리킨다 —
  전부를 하나씩 확인하지는 않았다(알려진 한계). `fastdom`은 패키지에 라이선스 파일이 없어 `package.json`의 MIT 표기를 따랐다.
- **고지 파일:** 레포 루트 `THIRD-PARTY-NOTICES.txt`에 위 구성 요소의 라이선스 원문을 모은다. .NET 런타임 자체의 제3자 고지(1,400여 줄)는 원문을 옮기지 않고
  출처(런타임 팩의 `THIRD-PARTY-NOTICES.TXT`, dotnet/runtime 저장소)를 적는다. 패키지 버전을 올리면 이 표와 고지 파일을 함께 확인한다.
- **배포본에 넣는 방법:** 앱 프로젝트가 두 파일을 `LICENSE.txt`·`THIRD-PARTY-NOTICES.txt`로 출력·발행 폴더에 복사한다
  (`ExcludeFromSingleFile` — 단일 exe 안에 묻히면 사용자가 볼 수 없다).
  - 설치 파일: 발행 폴더 전체를 설치하므로 설치 폴더에 두 파일이 들어간다. 설치 마법사에 라이선스 화면(`LicenseFile`)을 보인다.
    `AppPublisher`·`AppCopyright`는 `SYONG`.
  - 포터블: `publish-portable.bat`이 exe와 함께 두 파일을 `ReleasePortable\`에 복사한다(실패하면 멈춤 — 고지 없는 배포를 막는다).
- **exe 속성:** `Directory.Build.props`의 `Authors`·`Company`=`SYONG`, `Copyright`=`Copyright (c) 2026 SYONG` — 탐색기 파일 속성 "저작권"에 보인다.
- **"정보" 창:** 저작권 한 줄과 라이선스 파일 위치를 보인다(03 §10.2).

### 15.3 CI와 자동 배포 (2026-12-04 사용자 결정)

`.github/workflows/ci.yml` (GitHub Actions, 호스트 러너 `windows-2025`).

| 계기 | 하는 일 |
|------|---------|
| PR(모든 브랜치)·main push·수동 실행 | `build-test`: .NET 10 SDK(`actions/setup-dotnet`)로 앱 빌드(Release) + Core 단위 테스트. E2E(FlaUI)는 데스크톱 화면이 필요해 돌리지 않는다 |
| main push(PR 머지 포함) | `release`(`build-test` 통과 뒤): `<Version>`의 태그 `v<버전>`이 원격에 **없을 때만** 발행(`win-x64-folder`) → Inno Setup(`/DMyAppVersion`) → `gh release create`. 이미 있으면 "배포하지 않음"을 알리고 끝낸다 |

- **배포 신호는 버전을 올린 커밋이다.** 같은 버전으로 다시 배포하지 않는다(같은 번호의 다른 설치 파일을 막는다). 배포하려면 `Directory.Build.props`의 `<Version>`과
  `release-notes.md`의 `## <버전>` 절을 함께 올린다 — 절이 없거나 비면 배포 단계가 실패한다.
- **올리는 파일:** `MDFileViewer-Setup-<버전>.exe`, `manual_<버전>.md`(`publish-setup.bat`과 같은 구성). Release 제목 `MDFileViewer <버전>`, 본문은 릴리즈 노트의 그 버전 절, 태그는 머지된 커밋.
- **러너 도구(2026-12-04 `actions/runner-images` 문서로 확인):** InnoSetup 6.7.1(Chocolatey 설치 — 경로는 문서에 없어 `publish-setup.bat`과 같은 순서로 찾는다), .NET SDK 10.0.x, GitHub CLI, PowerShell 7.
- **권한:** 기본 `contents: read`, `release` 작업만 `contents: write`(태그·Release 생성). 토큰은 Actions가 주는 `GITHUB_TOKEN`만 쓴다 — 레포에 저장한 시크릿은 없다.
- **같은 시각의 머지:** `concurrency: release`로 차례로 돈다.
- **알려진 한계:** 코드 서명을 하지 않는다(인증서 없음) — 내려받은 설치 파일은 Windows SmartScreen 경고가 날 수 있다(로컬 배치 파일로 만든 것과 같다). 포터블 exe는 올리지 않는다(사용자 선택).

## 16. 환경 변수와 시크릿

- 이 앱은 API 키·토큰 같은 시크릿을 쓰지 않는다. 필요한 환경 변수도 없다.

## 17. Phase 5~10 설계 (2026-11-18)

### 17.1 문서 탭과 편집 (01 F-07~F-10, F-17)

- **뷰어는 하나다.** WebView2 컨트롤 하나(`WebViewHost`)가 활성 탭의 문서를 보여 준다. 편집 모드에서는 같은 컨트롤이 오른쪽 미리보기 칸으로
  옮겨 간다 — 메인 창 문서 영역은 `[편집기 열][구분선][뷰어 열]` 격자이고, 보기 모드에서는 편집기 열과 구분선을 접는다. WebView2를 둘 두지 않아
  메모리·복구 경로가 하나다.
- **Core 구성:**
  - `DocumentTabViewModel` — 탭 하나: `FilePath`, `FileName`, `IsPreview`(미리보기 탭), `IsEditing`, `Buffer`(`ITextBuffer?`, 편집을 시작하면 생김),
    `IsDirty`(= `Buffer.IsModified`), `IsActive`.
  - `DocumentTabsViewModel` — 탭 목록·활성 탭·미리보기 탭 규칙(01 F-17), 다음/이전 탭, 복원용 스냅숏(`TabsSettings`).
  - `DocumentViewModel` — 지금까지처럼 활성 탭의 문서를 읽고 렌더링해 뷰어에 보낸다. 더한 것: 편집 미리보기(`OnBufferChanged` → 300ms 디바운스 →
    `UpdateBodyAsync`), 저장(`SaveAsync`), 읽기 전용 판단(`FileMetadata.IsReadOnly`), 바깥 변경 재적용.
  - `MainViewModel` — 트리 선택·링크·주소·시작 인수를 탭 열기로 바꾸고(`OpenInTabAsync(path, anchor, isPreview)`), 탭 전환·닫기·모드 전환·
    창 닫기의 F-10 확인을 조정한다.
- **`ITextBuffer`(Core 인터페이스, App이 AvalonEdit `TextDocument`로 구현):** `GetText()`, `IsModified`(실행 취소 기록이 저장 시점과 다른지 —
  AvalonEdit `UndoStack.IsOriginalFile`의 반대), `MarkSaved()`, `ReplaceText(text)`(바깥 변경 재적용, 실행 취소 기록 초기화), `Changed` 이벤트.
  탭마다 `TextDocument`를 따로 두므로 탭을 옮겨도 편집 내용과 실행 취소 기록이 남는다. 키마다 전체 텍스트를 꺼내지 않는다 — 변경 알림만 받고,
  디바운스가 끝날 때와 저장할 때 한 번 꺼낸다. `ITextBufferFactory.Create(text)`로 만든다(테스트는 가짜 버퍼).
- **변경이 있는 탭은 늘 편집 모드다.** 보기 모드로 돌아가려면 F-10 확인(저장/저장 안 함/취소)을 거치므로, 보기 모드 탭은 언제나 디스크 내용을 보여 준다.
  탭을 전환하면 보기 모드 탭은 파일을 다시 읽고(바깥 변경이 자동으로 보임), 편집 모드 탭은 버퍼 텍스트를 렌더링한다.
- **저장:** `TextFileCodec.WriteAsync(path, text, 원래 형식)` → `EncoderFallbackException`이면 UTF-8 제안 대화상자(01 F-10) → 승인하면
  `TextFileFormat(Utf8, 원래 줄 끝)`으로 다시 쓴다. 성공하면 `Buffer.MarkSaved()`, 메타데이터를 다시 읽고 "저장됨"을 보여 준다.
  저장 실패 문구는 예외 종류별(읽기 전용·권한 → "파일에 쓸 권한이 없습니다", 잠김 → "다른 프로그램이 파일을 사용 중입니다", 그 밖 → "파일을 저장하지 못했습니다").
- **`IDialogService.AskSaveChanges(fileName)` → `UnsavedChangesChoice`(`Save`·`Discard`·`Cancel`)**, **`ConfirmConvertToUtf8()`**를 더한다.
  `MessageDialog`는 세 번째 버튼을 받는다.
- **창 닫기:** `MainWindow.Closing`에서 `MainViewModel.ConfirmCloseAll()`(변경 있는 탭마다 묻고, 저장은 동기로 기다리지 않도록 먼저 닫기를 취소한 뒤
  비동기로 저장하고 끝나면 다시 닫는다). 하나라도 `[취소]`면 닫지 않는다.
- **편집기 설정:** 줄 번호·자동 줄 바꿈(설정 저장), 탭 키 공백 4칸(`ConvertTabsToSpaces`, `IndentationSize = EditorTabSize`), 찾기
  (`SearchPanel.Install`), 구문 강조는 `Highlighting/Markdown-Light.xshd`·`Markdown-Dark.xshd`(03 §7)를 테마에 따라 바꾼다.
- **스크롤 동기화:** 편집기 `ScrollOffsetChanged` → 맨 위 줄과 세로 비율 → `IViewerHost.SyncScrollAsync(line, totalLines, ratio)` (§17.26).
  1.4.0 전에는 비율만 썼다(`ScrollToRatioAsync`, `window.scrollTo(0, ratio × (scrollHeight − innerHeight))`) — 지금은 줄 번호가 없는 문서의 대비책이다.

- **변경 여부를 알리는 시점(2026-11-26):** `AvalonTextBuffer.IsModified`는 `UndoStack.IsOriginalFile`로 본다. AvalonEdit는 `TextChanged`를
  실행 취소 묶음이 닫히기 전에 보내므로 그때의 값은 이번 편집을 아직 모른다 — `TextChanged`에서만 `Changed`를 알리면 변경 표시가 편집 한 번씩
  늦고, 한 번만 고친 문서는 저장되지 않는다. `UndoStack.PropertyChanged(IsOriginalFile)`에서도 `Changed`를 알린다(되돌려 원본과 같아질 때 포함).
  E2E `BoldButton_…`·`FormatShortcuts_…`·`ReplaceBar_…`가 편집 한 번 뒤의 변경 표시와 저장을 본다.

### 17.2 줌 (01 F-06)

- `ZoomViewModel`(Core): `Factor`, `PercentText`, `ZoomIn`·`ZoomOut`·`Reset` 명령(끝 단계에서 비활성), `OnViewerZoomChanged(factor)`(`Ctrl+휠`이 바꾼 값을
  받아 50%~300% 밖이면 끝 값으로 되돌림). 다음 단계는 `ZoomSteps`에서 현재보다 큰(작은) 가장 가까운 값이다. 비교에는 `ZoomStepTolerance`(0.001)를 둔다
  — WebView2가 돌려주는 값이 1.1 대신 1.1000000238처럼 올 수 있다.
- `IViewerHost`에 `ZoomFactor`(설정)와 `ZoomFactorChanged`를 더한다. WebView2를 다시 만들면(복구) 마지막 배율을 다시 넣는다. 도움말 창의 뷰어도 같은
  `ZoomViewModel`을 따른다.

### 17.3 테마 (01 F-11)

- `ThemeViewModel`(Core): `Mode`(`ThemeMode.System`·`Light`·`Dark`), `Effective`(`EffectiveTheme`), 시스템 테마는 `ISystemThemeSource`(App:
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme`, 메인 창 `WM_SETTINGCHANGE`의 `ImmersiveColorSet`)로 받는다.
- `ThemeService`(App): `Effective`가 바뀌면 앱 리소스의 `Themes/Light.xaml`↔`Dark.xaml`을 바꿔 끼우고(같은 키, `DynamicResource`), 열린 창마다 DWM
  `DWMWA_USE_IMMERSIVE_DARK_MODE`(20)를 켜고/끄고, 모든 뷰어에 `ApplyThemeAsync`(스크립트 `SetTheme` + `DefaultBackgroundColor`)를 보내고, 편집기 xshd를 바꾼다.
- `WebViewHost`는 마지막 테마를 기억해 템플릿을 다시 불러온 뒤(루트 전환·복구) 문서 스크립트 앞에 테마 스크립트를 먼저 보낸다.

### 17.4 도움말 (01 F-12)

- `Resources/help.md`(15개 문법 + 단축키 표 + `{{version}}` 자리). `HelpDocument`(Core)가 버전을 채우고 `## ` 제목을 목차(`HelpSection(제목, 앵커 id)`)로 뽑는다
  — 앵커 id는 렌더러와 같은 GitHub 규칙이어야 하므로 렌더 결과의 `<h2 id="…">`에서 읽는다.
- `HelpWindow`(App): 왼쪽 WPF `ListBox` 목차, 오른쪽 자기 `MarkdownView` + `WebViewHost`. 문서 경로는 출력 폴더의 `Resources\help.md`라 그 드라이브가 문서 루트다.
  링크는 `LinkClassifier`로 나눠 앵커만 스크롤하고, 외부 링크는 `IShellLauncher`로 연다. 창은 하나만 두고 이미 있으면 앞으로 가져온다.

### 17.5 즐겨찾기 (01 F-16)

- `TreeNodeKind.Favorites`(뿌리 노드)를 더한다. `FolderTreeViewModel.Roots`는 `[즐겨찾기, 내 PC]`. 즐겨찾기 항목은 `Kind = Folder`(드라이브면 드라이브 종류)인
  일반 노드라 펼치기·`F5`·자동 새로고침을 그대로 쓴다. 노드에 `IsFavoriteEntry`(즐겨찾기 바로 아래 항목)를 둔다.
- `FavoritesList`(Core): 경로 목록(대소문자 무시 중복 금지), 추가·제거·위/아래 이동. 바뀌면 `Changed` → 트리가 즐겨찾기 노드의 자식을 다시 만들고, `MainViewModel`이
  설정에 바로 저장한다(`ISettingsStore.Save`).
- `RevealAsync`·`ExpandToFileAsync`는 지금처럼 "내 PC" 쪽에서 찾는다.

### 17.6 자동 새로고침 (01 F-18)

- `IFolderWatcher.Watch(path, filter, onChanged)` → `IDisposable`(Core 인터페이스, Core `FolderWatcher`가 `FileSystemWatcher`로 구현 —
  `IncludeSubdirectories = false`, `NotifyFilter = FileName | DirectoryName | LastWrite | Size`). 시작하지 못하면(`ArgumentException`·`IOException` 등) `null`과 로그.
  `Error` 이벤트(버퍼 넘침 등)도 변경으로 본다 — 다시 읽으면 맞춰진다.
- 트리: 노드를 펼치고 자식을 읽으면 그 폴더를 감시하고, 접거나 부모가 다시 만들면 멈춘다. 변경 알림은 감시 스레드에서 오므로 `FolderTreeViewModel`이 만들어질 때의
  `SynchronizationContext`(WPF 디스패처)로 넘기고, `AutoRefreshDelay`(0.5초) 디바운스 뒤 `ReloadChildrenAsync`를 한다. md 아닌 파일만 바뀐 경우에도 다시 읽지만,
  목록이 같으면 컬렉션을 바꾸지 않으므로(§7.1) 화면은 그대로다. 앱이 선택을 옮긴 노드가 다시 읽기로 Reset 되면 `MainViewModel`이 다시 고른다(`F5`와 같은 이유).
  다시 고를지는 `F5`와 같은 기준으로 정한다(2026-11-22 수정): 다시 읽은 뒤 선택이 원래 노드에 있거나 **다시 읽은 폴더에 가 있으면** 다시 고른다. 원래 노드일 때만 고르던 때는 실제 화면에서 WPF가 선택을 그 폴더로 옮긴 뒤라 늘 건너뛰었고, 고른 파일 대신 폴더가 선택되며 트리가 그 폴더 행으로 튀었다 — 형제 1,400개인 폴더 안쪽 파일에서 형제 폴더 하나가 생기자 재현됐다(E2E `CrowdedFolderTests`). 단위 테스트는 화면 트리의 선택 이동을 흉내 내 확인한다(`AutoRefresh_WhenViewMovesSelectionToReloadedFolder_RequestsReselectingFile`).
- 접었다 다시 펼치기(2026-12-04): 접으면 `TreeNodeViewModel.MarkNeedsReloadOnExpand`가 그 폴더와 아래로 자식을 읽은 폴더들에 "다시 펼칠 때 다시 읽기"를
  표시한다(감시가 멈춘 동안의 변경을 놓치므로). `OnNodeExpanded`는 표시가 있는 폴더(그 폴더와 펼쳐 둔 채인 하위 폴더)를 `AutoRefreshAsync`로 다시 읽고 — 선택 유지도
  자동 새로고침과 같다 — 표시가 없으면 전처럼 `EnsureChildrenLoadedAsync`(이미 읽었으면 다시 읽지 않음). 앱이 펼치는 경로(`ExpandAsync` — 시작 폴더·주소 표시줄·링크)도
  표시가 있으면 다시 읽은 뒤 다음 단계를 찾는다. 부모가 다시 읽으며 접힌 노드를 다시 쓰면(`PrepareForReuse`) 자식 읽기가 처음으로 돌아가므로 표시도 지운다.
  하위 폴더들의 다시 읽기는 부모를 기다리지 않고 함께 시작한다 — 부모 다시 읽기로 트리에서 빠진 노드의 읽기는 버려질 뿐이고, 그 노드로는 선택을 되돌리지 않는다
  (`AutoRefreshAsync`의 `IsAttached` 확인 — 복원은 부모 몫).
  "즐겨찾기"·"내 PC"는 감시하지 않아 자신은 표시하지 않지만, 접으면 그 아래 펼쳐 둔 폴더에는 표시한다(리뷰 HIGH 반영). 어떤 경로로든 다시 읽으면(`ReloadChildrenAsync` — `F5`·자동 새로고침) 표시를 지운다.
  **알고 둔 것(리뷰 2026-12-04):** ① 접었다 펼 때마다 그 폴더를 다시 읽고, 다시 쓰는 접힌 하위 폴더마다 펼침 화살표 확인(`HasChildrenAsync`)도 다시 한다 —
  하위 폴더가 수만 개인 폴더·느린 네트워크 공유에서는 펼치기가 전보다 무겁다(목록은 전에 읽은 것을 먼저 보여 주므로 멈추지는 않는다). 정확함을 택했고, 느리다는
  보고가 있으면 최소 간격이나 폴더 수정 시각 비교를 넣는다. ② 접어 둔 폴더 안에 선택이 있고 그 폴더가 바뀌었으면 펼치는 순간 선택을 되돌린다 — 자동 새로고침과 같은 동작이다.
  ③ 처음 읽는 중에 접었다 펴면 한 번 더 읽는다(앞 읽기는 `IsCurrentLoad`로 버려져 결과는 맞다). ④ 빠르게 접고 펴기·다시 읽는 중 `F5`가 겹치는 경합은 `BeginLoad`/`IsCurrentLoad`에 기대며 따로 테스트하지 않았다.
- 새로고침 버튼(2026-12-04): 탐색 패널 머리 오른쪽 끝, `MainViewModel.RefreshCommand`(`F5`)에 묶는다. 검색 화면에서는 숨긴다(`IsSearchViewActive`).
- 열린 문서: 활성 탭 파일만 감시한다(다른 탭은 전환할 때 다시 읽는다). 알림이 오면 메타데이터(크기·수정 시각)를 읽어 마지막으로 읽거나 저장한 값과 같으면
  무시한다 — 앱이 직접 저장한 변경과 같은 내용의 중복 알림을 거른다.

### 17.7 셸 통합 (01 F-13)

- `RegistryAccess(rootPath)`(Core, `Microsoft.Win32.Registry` — `net10.0-windows` BCL), `ShellIntegrationService(IRegistryAccess)`: `Register(exePath)`, `Unregister()`,
  `GetStatus(exePath)` → `ShellRegistrationStatus`(`NotRegistered`·`Registered`·`RegisteredElsewhere(path)`). 키·값은 §8.1 표 그대로.
- `--register`/`--unregister`는 결과를 메시지 상자로 알리고 0/1로 끝낸다. `--silent`(01 F-01)를 함께 주면 메시지 상자 없이 끝낸다 — 설치 파일 제거 단계가
  `{app}\MDFileViewer.exe --unregister --silent`를 부른다(`[UninstallRun]`).
- 시작할 때 `RegisteredElsewhere`면 03 §10.2 "메뉴 재등록"을 묻는다. 등록되지 않았으면 묻지 않는다.

### 17.8 설정 (01 F-14)

- `AppSettings` record(§10 형식), `ISettingsStore`(`Load()`·`Save(AppSettings)`), `JsonSettingsStore(path, logger)` — 읽기 실패 시 `.bak`으로 옮기고 기본값, 쓰기는
  임시 파일 → `File.Replace`(없으면 `File.Move`). 값 검사: 너비·비율은 범위 밖이면 기본값, 경로 목록은 빈 값을 버린다.
- App이 시작할 때 읽어 창 위치(DIP, 최대화면 `WindowState`)·트리 너비·분할 비율·테마·편집기 옵션을 넣고, 닫을 때 모아 저장한다. 창 위치가 모니터 밖이면
  `WindowFitter`(§4.2)가 작업 영역 안으로 옮긴다.

### 17.9 구현 반영 (2026-11-18)

- **`MainViewModel` 생성:** `(FolderTreeViewModel, DocumentViewModel, IViewerHost, MainServices)`. `MainServices` record = 대화상자·셸·로그·시간 + `Watcher`(기본 감시 없음)
  + `FileExists`(탭 복원 확인, 기본 `File.Exists`). 테마 메뉴는 init 속성 `Theme`(`ThemeViewModel`). 시작은 `InitializeAsync(request, SessionState(LastFolder, Tabs))` —
  인수가 없을 때만 되살린다. 부분 파일: `MainViewModel.Tabs.cs`(탭·편집·저장·창 닫기·활성 파일 감시), `MainViewModel.Menus.cs`(우클릭 메뉴 명령).
- **편집 레이아웃:** 편집기(AvalonEdit `TextEditor`)는 `MainWindow`에 직접 둔다(별도 `EditorView` 없음). 탐색 패널은 `IsNavigationPanelVisible`이 정하고,
  보기 → 편집 전환에서 접었다가 편집 → 보기(보기 모드 탭으로 옮김 포함)에서 되돌린다.
- **`F5`:** 활성 탭에 변경이 있으면 F-10 확인 뒤 `ReloadActiveTabAsync` — 편집 중인 탭은 편집 모드를 유지하고 버퍼를 파일 내용으로 바꾼다.
- **창 닫기:** `Closing`을 멈추고 확인한 뒤 `Dispatcher.BeginInvoke(Close)`로 닫는다 — "저장 안 함"은 `await` 없이 끝나 아직 `Closing` 처리 중이라 바로
  `Close()`를 부를 수 없다(E2E로 찾음). 확인 중 예외가 나면 창을 남긴다(저장 안 된 변경 보호). 확인이 진행 중이면 다시 누른 X는 무시한다.
- **저장 중 입력:** `ITextBuffer.Version`(내용이 바뀔 때마다 증가)을 쓰기 전에 기억하고, 쓰기 뒤 같을 때만 `MarkSaved`한다 — 쓰는 동안 친 글자는
  파일에 없으므로 변경 있음(`*`·●)으로 남긴다.
- **트리 감시 해제:** 접힌 폴더를 다시 쓸 때(`PrepareForReuse`) 빠지는 자식 아래 펼쳐 둔 폴더의 감시도 멈춘다. `ReplaceChildren`의 빠진 노드 찾기는 참조 집합.
  폴더를 접으면 그 아래 전체(`StopWatchingRecursive`)를 멈추고, 다시 펼치면 `OnNodeExpanded`가 펼쳐 둔 채인 하위 폴더의 감시를 다시 건다.
  자식 재사용은 경로(대소문자 무시)로 찾고 이름(대소문자 구분)·종류가 같을 때만 다시 쓴다 — 이름이 같은 즐겨찾기가 서로 가리지 않는다.
- **리뷰 반영 (2026-11-18, csharp·code·security 리뷰):**
  - 큰 파일 확인에서 취소한 새 탭은 `ShowNotOpened`(빈 상태 + "큰 파일이라 열지 않았습니다"). `BeginEdit`은 보여 주는 파일이 활성 탭 파일일 때만 된다.
  - 저장 전 `ConfirmOverwriteIfChangedOutsideAsync`: 지금 메타데이터가 `KnownMetadata`와 다르면 `IDialogService.Confirm`으로 덮어쓸지 묻는다.
    저장할 수 없는 탭(읽기 전용·손상)은 이유를 `ShowError`로 알린다.
  - 바깥 변경: await 뒤 활성 탭이 바뀌었으면 무시, 읽는 동안 `ITextBuffer.Version`이 바뀌었으면 충돌로 돌린다. 알린 충돌은 `ConflictMetadata`에
    기억해 같은 변경으로 다시 알리지 않는다. 보기 탭 다시 읽기 실패는 `ReloadCoreAsync(keepShownOnFailure: true)` → `ExternalChangeResult.ReloadFailed`.
  - 탭 활성화는 요청 번호(`_activationRequest`)로 마지막 요청만 문서를 바꾼다. "다른 탭 모두 닫기"는 남길 탭으로 먼저 옮긴다.
  - 탭 복원의 파일 존재 확인은 `Task.Run`(끊긴 UNC).
  - `JsonSettingsStore`: 항목마다 따로 읽어(`ReadItems`) 틀린 항목만 기본값, 최상위가 JSON 객체가 아닐 때만 `.bak`. 임시 파일은 GUID 이름 +
    `Flush(flushToDisk: true)`. 새 항목 `declinedShellReregistrationExe`.
  - `ShellIntegrationService`: `GetStatus`가 네 키를 모두 본다(`Incomplete` 추가), `Register`가 실패하면 앱 키를 지우고 다시 던진다.
  - `MarkdownRenderer` 정규식: 시간 제한 1초, 하이픈 단어는 앞쪽 내다보기로 길이(20자)를 먼저 제한.
  - `ThemeService.ApplyAsync`는 적용 번호로 앞선 적용을 멈춘다. `SystemThemeSource`는 레지스트리 예외를 밝게로 본다.
  - 테마 메뉴의 `DataContext`는 `PlacementTarget.DataContext.Theme` — 버튼 클릭으로 코드에서 연(`IsOpen`) 메뉴는 DataContext를 물려받지 않아
    항목 명령이 비었다(E2E로 재현·확인).
  - 반영하지 않은 지적과 이유: `ShellLauncher.OpenFolder`를 `explorer.exe` 인수로 바꾸기(인수 따옴표 해석이 확인되지 않아 셸 실행 유지 — 위 항목),
    `Debouncer`의 컨텍스트 없음 금지(단위 테스트가 컨텍스트 없이 같은 스레드 실행을 쓴다), 읽기 전용 파일 편집 막기(01 F-07 결정: 편집은 되고 저장만
    막는다), 문서 루트를 드라이브 전체로 매핑(`../` 상대 그림을 위해 — 스크립트·CSP로 읽어 내보낼 수 없다), `File.Replace`의 ACL·대체 스트림·
    심볼릭 링크 보존, 설치 파일 서명(배포 결정), 도움말 이중 렌더(작은 문서라 체감 없음).
- **트리 감시:** 노드마다 감시 구독과 `Debouncer`를 `CompositeDisposable`로 묶어, 접거나 부모가 노드를 빼면 함께 끝낸다. 자동 새로고침이 고른 노드가 있는
  폴더의 자식을 바꾸면 `SelectionRestoreRequested`로 다시 고르게 한다.
- **탐색기에서 열기(폴더):** 인수 문자열을 만들지 않고 폴더 경로 자체를 셸 실행한다(`ExternalLaunchPolicy.IsOpenableFolderPath` — 완전한 경로만).
- **테마:** 뷰어 준비 전에 받은 테마는 기억만 하고 템플릿을 불러올 때 넣는다(준비 전 잠금 진입 예외를 없앰).
- **E2E 설정 격리:** Debug 빌드에서만 `MDFILEVIEWER_E2E_SETTINGS` 환경 변수가 설정 파일 경로를 바꾼다. E2E는 세션마다 임시 경로를 준다 — 사용자의 실제
  `settings.json`을 읽거나 덮지 않는다. Release 빌드는 늘 기본 위치다.
- **E2E WebView2 데이터 격리 (2026-11-21):** Debug 빌드에서만 `MDFILEVIEWER_E2E_WEBVIEW_DATA` 환경 변수가 WebView2 사용자 데이터 폴더(§6.3)를 바꾼다
  (`AppPaths.ResolveWebViewDataFolder`). 같은 데이터 폴더를 쓰는 앱들은 WebView2 브라우저 프로세스 하나를 나눠 쓴다 — 사용자가 설치본을 켜 둔 채 E2E를
  돌리면 테스트 앱이 그 브라우저 프로세스에 붙어 자기 자식 프로세스가 없었다(시험 실행: 테스트 앱 아래 `msedgewebview2` 0개, 설치본의 브라우저 프로세스
  자식이 5 → 6개). E2E는 `%TEMP%\MDFileViewer.E2E\WebView2`를 준다(프로필을 매번 새로 만들지 않도록 실행마다 같은 폴더). Release 빌드는 늘 기본 위치다.
  창을 여러 개 띄운 사용자의 창들은 지금도 브라우저 프로세스를 나눠 쓴다(단일 인스턴스가 아니므로).
- **단위 테스트의 동기화 컨텍스트:** 타이머를 쓰는 ViewModel은 만들 때의 컨텍스트로 실행을 넘기므로, 테스트는 `NoSyncContext.Create`로 컨텍스트 없이 만들어
  `FakeTimeProvider.Advance`가 같은 스레드에서 바로 실행하게 한다(xUnit 컨텍스트는 다른 스레드에서 나중에 돌려 확인과 경쟁했다).

### 17.10 끌어다 놓아 열기 (01 F-19, 2026-11-18)

- **분류 (Core `DroppedPathsClassifier`, 순수 함수):** 놓은 경로 목록과 `fileExists`·`directoryExists` 함수를 받아 `DroppedPaths`
  (`MarkdownFiles`, `Folder`, `SkippedCount`)를 돌려준다. 빈 경로·`Path.GetFullPath`가 거절하는 경로·없는 경로는 건너뜀으로 센다.
  같은 파일을 두 번 놓으면(대소문자 무시) 한 번만 연다. md 파일이 하나라도 있으면 폴더는 건너뜀으로 세고 `Folder`는 `null`이다.
  md 파일이 `MaxDroppedFiles`(20)를 넘으면 앞 20개만 연다.
- **열기 (`MainViewModel.OpenDroppedAsync`):** 분류는 `Task.Run`에서 한다(끊긴 UNC 확인이 오래 걸려 UI를 멈추지 않게 — 링크 분류와 같은 이유).
  둘째 파일부터 거꾸로 `Tabs.OpenOrGet(path, isPreview: false)` 한 뒤 첫 파일을 `NavigateToFileAsync`로 연다 — 새 탭은 활성 탭 오른쪽에
  끼므로 거꾸로 넣어야 놓은 순서가 된다. 폴더면 `NavigateToFolderAsync`. 건너뛴 항목이 있으면 `UiText.DropSkippedFormat`, 열 것이 없으면
  `UiText.DropNothingToOpen`을 상태 표시줄에 보인다. `MainServices.DirectoryExists`(기본 `Directory.Exists`)는 테스트가 바꾼다.
- **창 (App `MainWindow`):** 창에 `AllowDrop`을 켜고 `PreviewDragOver`·`PreviewDrop`(터널링)에서 `DataFormats.FileDrop`일 때만
  처리하고 `Handled = true` — 편집기(AvalonEdit)가 파일 경로를 글자로 넣지 않게 한다. 파일이 아닌 끌기(편집기 안 글자 옮기기)는 건드리지 않는다.
  끄는 동안의 커서는 존재 확인 없이 정한다(파일 목록이면 복사, 아니면 놓을 수 없음) — 마우스가 움직일 때마다 디스크를 묻지 않는다.
- **뷰어 영역 (PoC-7, 2026-11-22 고침):** WebView2는 자체 창(HWND)으로 그려져, 그 위의 드롭은 창의 WPF 이벤트로 오지 않는다. 처음에는
  `AllowExternalDrop = false`로 두면 창이 받을 것으로 보았으나 PoC-7에서 아무 데도 오지 않았다(사용자 보고 결함 — 05 10-6).
  그래서 `AllowExternalDrop = true`로 두고, WebView2가 놓은 항목마다 보내는 `NewWindowRequested`(`file:` 주소, `IsUserInitiated`)를 `WebViewHost`가 막아
  Core `DroppedFileUrl.TryGetLocalPath`로 로컬 경로로 바꾼다. 항목마다 따로 오므로 `DropBatchDelay`(0.1초) 동안 모아 `IViewerHost.PathsDropped`로 한 번 알리고,
  `MainViewModel`이 창 드롭과 같은 `OpenDroppedAsync`로 연다. 새 창은 만들지 않고 그 파일로 이동하지도 않는다.
  - 끄는 동안 뷰어 위의 커서는 WebView2가 정한다(시험에서는 `.txt`도 "복사"였다). 열 수 없는 항목은 놓은 뒤 상태 표시줄로 알린다.
  - 문서 안의 `file:` 링크(`target="_blank"`)가 같은 이벤트로 올 수 있는지는 확인하지 않았다. 온다면 드롭처럼 다뤄 md 파일은 탭으로 열고 폴더는 트리에서 고른다 —
    파일을 실행하거나 탐색기를 열지는 않는다(md 링크·폴더 이동과 같은 수준). 그 밖의 `file:` 이동(`NavigationStarting`)은 지금처럼 막는다(§6.4).
  - 도움말 창의 뷰어도 같은 컨트롤이라 드롭을 받지만 구독자가 없어 아무 일도 하지 않는다.
- **놓은 순서 (2026-11-22 고침):** 첫 파일을 먼저 열어 활성 탭으로 만든 뒤 나머지를 거꾸로 그 오른쪽에 넣는다. 나머지를 먼저 넣던 처음 구현은 탭이 하나도 없을 때
  첫 파일이 맨 뒤로 갔다(단위 테스트로 발견).

### 17.11 뷰어 안 찾기 (01 F-20, 2026-11-22)

WebView2의 찾기 API(`CoreWebView2.Find`)를 기본 찾기 창 없이 쓰고, 찾기 줄은 앱(WPF)이 그린다(사용자 결정). 동작 근거는 PoC-8(§11).

- **`IViewerHost` 추가 멤버:** `Task StartFindAsync(string term, CancellationToken)`(처음부터 새로 찾음, `term`은 비어 있지 않음), `void FindNext()`, `void FindPrevious()`,
  `void StopFind()`, `event EventHandler<FindMatchesChangedEventArgs> FindMatchesChanged`(`MatchCount`, `ActiveMatchIndex` — 1부터, 없으면 0).
- **`FindViewModel` (Core, `MainViewModel.Find`):** `IsOpen`, `Term`, `StatusText`(`3/12`·"결과 없음"·빈 값), `HasNoMatches`, 명령 `OpenCommand`·`CloseCommand`·`NextCommand`·`PreviousCommand`,
  이벤트 `FocusRequested`(입력란 포커스·전체 선택)·`Closed`(포커스를 문서로). `Term`이 바뀌면 `Debouncer`(`FindDebounce` 0.2초)로 찾는다. 빈 글자면 `StopFind`하고 상태를 지운다(PoC-8 주의 1).
  `NextCommand`는 입력란의 글자가 마지막으로 찾은 글자와 다르면(디바운스 대기 중) 기다리지 않고 그 글자로 찾고, 같으면 `FindNext`. 닫을 때 `StopFind`하고 상태를 지운다(PoC-8 주의 3).
  `OpenCommand`는 "문서가 보이고 편집 모드가 아닐 때"만 실행된다 — `MainViewModel`이 조건 함수를 주고, `Document.IsDocumentVisible`·`IsEditing`이 바뀌어 조건이 깨지면 `Close`한다.
  찾기 시작 실패(시간 초과 등)는 로그로 남기고 상태를 지운다.
- **`WebViewHost` (App, `WebViewHost.Find.cs`):** 찾는 글자를 기억한다(`_findTerm`). `StartFindAsync`는 표시 잠금(§6.2) 안에서 `Find.Stop()` → `Find.StartAsync(옵션)` —
  옵션은 `SuppressDefaultFindDialog=true`, `ShouldHighlightAllMatches=true`, 대소문자·단어 구분 없음. 시작이 끝나면 결과를 한 번 알린다(개수가 그대로면 이벤트가 없을 수 있음).
  **문서 표시·본문 교체(`ShowDocumentAsync`·`UpdateBodyAsync`) 뒤에 글자가 기억돼 있으면 같은 잠금 안에서 다시 시작한다**(PoC-8 주의 2) — 탭 전환·`F5`·자동 새로고침·프로세스 복구 뒤에도
  개수가 새 내용 기준이 된다. `FindNext`·`FindPrevious`는 글자가 기억돼 있고 템플릿이 있을 때만 부르고 `InvalidOperationException`은 로그만 남긴다(PoC-8 주의 4).
  컨트롤을 새로 만들 때마다(`InitializeCoreAsync`) 찾기 이벤트를 다시 건다. 죽은 컨트롤의 늦은 이벤트는 구독할 때의 세대 번호로 버린다 — 이벤트를 보낸 객체와 `core.Find`를 객체 비교하면 같은 객체가 아니라서 모든 이벤트가 버려졌다(2026-11-22 E2E로 발견). 시작 대기는 `ViewerResponseTimeout`을 쓴다. 기다리는 사이 `StopFind`가 왔으면 끝난 뒤 바로 `Stop`한다.
- **창 (App `MainWindow.Find.cs`):** 찾기 줄은 탭 줄 아래 한 줄(03 §2.5) — WebView2(HwndHost) 위에는 WPF 요소를 겹칠 수 없어 문서 위에 띄우지 않고 줄을 끼운다.
  `Ctrl+F`·`F3`·`Shift+F3`은 창 `InputBindings`(문서 영역 포커스에서도 WPF로 온다 — PoC-3), `Enter`·`Shift+Enter`·`Esc`는 입력란 `InputBindings`,
  문서 영역 포커스의 `Esc`는 창 `OnPreviewKeyDown`에서 찾기 줄이 열려 있을 때만 처리한다. 편집 모드에서 편집기에 포커스가 있으면 `Ctrl+F`는 AvalonEdit 찾기 패널이 먼저 받는다
  (명령이 실행 불가라 창 바인딩은 넘어간다).
- **찾기 강조 색:** Chromium 기본 색(노랑·주황)을 그대로 쓴다 — 페이지 CSS로 바꿀 수 없고, 두 테마 바탕에서 모두 보인다(PoC-8 캡처).
- **테스트:** `FindViewModelTests`(가짜 뷰어·가짜 시간), `MainViewModel` 연결(편집 모드 진입·문서 숨김 때 닫힘), E2E 1개(`Ctrl+F` → 입력 → `1/N` → `Enter` → `2/N` → 다른 문서 → 개수 바뀜 → `Esc`).
  `WebViewHost`의 다시 시작은 App 계층이라 E2E로만 확인한다.

- **리뷰 반영 (2026-12-05, csharp-reviewer):**
  - (HIGH) 문서 표시·본문 교체 안의 다시 찾기는 `RestartFindAfterDisplayInGateAsync`로 감싼다 — `Stop`·`StartAsync`의 `InvalidOperationException`·`TimeoutException`·`COMException`은
    경고 로그만 남기고 삼킨다. 문서는 이미 그려졌으므로 찾기 실패가 "문서를 표시하지 못함"으로 번지지 않게 한다. 사용자가 직접 찾은 `StartFindAsync`는 예외를 그대로 올린다.
    App 계층이고 찾기 실패를 일부러 일으킬 수 없어 빌드와 코드로만 확인했다.
  - 찾기 시작이 실패하면 `_searchedTerm`도 지운다 — 다음 `Enter`·`F3`가 세션 없는 뷰어에 "다음"을 보내지 않고 처음부터 다시 찾는다(`FindViewModelTests`).
  - 찾기 요청 번호(`_findRequest`) — 잠금을 기다리는 사이 더 새 요청이 있으면 앞 요청은 건너뛴다(같은 글자로 두 번 찾지 않음).
  - 다른 문서를 읽기 시작하면(`DocumentState.Loading`) `FindViewModel.ClearMatchesForNewDocument`로 옛 개수를 지운다. 리뷰는 경로(`FilePath`) 변경 때 지우라 했지만,
    경로는 새 문서를 보인 뒤에 바뀌고 그때는 뷰어가 이미 새 개수를 알렸으므로 읽기 시작 때로 했다(`MainViewModelFindTests`).
  - 고치지 않은 LOW: `MainViewModel`이 `Find`를 해제하지 않음(앱 수명 동안 하나), 디바운서가 UI 스레드 밖에서 만들어지면 스레드 풀에서 찾음(지금은 UI 스레드에서 만든다),
    개수가 있는데 위치 -1이 `0/N`으로 잠깐 보일 수 있음.

### 17.12 목차 패널 (01 F-21, 2026-11-22)

- **제목 추출 (Core `MarkdownRenderer.ExtractHeadings`):** 렌더링과 **같은 Markdig 파이프라인**으로 파싱해 `HeadingBlock`마다 `OutlineHeading(Level, Title, AnchorId)`를 만든다.
  앵커 id는 자동 id 확장이 파싱 때 붙인 값(`GetAttributes().Id`)을 그대로 쓴다 — 렌더 결과의 `<h2 id>`와 같아야 이동이 맞는다(한글 제목, 같은 제목의 `-1` 접미사 포함. 단위 테스트로 렌더 결과와 대조한다).
  제목 글자는 인라인의 글자·코드만 이어 붙인다(강조 기호·링크 주소 제외). id가 없는 제목(빈 제목)은 뺀다. 도움말 창은 렌더 결과 HTML에서 `<h2>`만 정규식으로 읽지만(§17.4),
  여기는 모든 단계와 단계 값이 필요해 파싱 결과를 쓴다.
- **`OutlineViewModel` (Core, `MainViewModel.Outline`):** `IsPanelOpen`(사용자가 여닫은 상태 — 설정에 저장), `IsVisible`(= 열림 && 문서가 보임 && 편집 모드 아님),
  `Headings`, `IsEmpty`(보이는데 제목이 없음), `ToggleCommand`, `GoTo(heading)`. `DocumentViewModel`의 `Content`·`IsDocumentVisible`·`IsEditing` 변경을 듣고,
  패널이 보일 때만 `Content.Text`에서 제목을 뽑는다(UI 스레드 밖, 요청 번호로 늦은 결과는 버림). 패널이 숨어 있으면 목록을 비워 두고 다시 보일 때 뽑는다.
  이동은 `DocumentViewModel.ScrollToAnchorAsync`(링크의 문서 내 앵커와 같은 길).
- **설정:** `layout.isOutlineVisible`(bool, 기본 `false`, §10). `JsonSettingsStore.Sanitize`가 레이아웃을 새로 만들며 새 필드를 버리지 않게 `with`로 바꾼다.
  창을 닫을 때 `Outline.IsPanelOpen`을 저장하고(편집 모드로 숨겨진 상태가 아니라 사용자가 고른 상태), 시작할 때 넣는다.
- **창 (App `MainWindow.Outline.cs`):** `BodyGrid`에 열 두 개(구분선 6, 패널 260·최소 160)를 문서 열 오른쪽에 더하고, `Outline.IsVisible`에 따라 열 너비를 0으로 접거나 되돌린다
  (탐색 패널과 같은 방식, 애니메이션 없음 — 03 §8). 목록은 `ListBox`이고 고르면 이동한다(도움말 창 목차와 같다). 같은 항목을 다시 눌러도 이동하도록 클릭도 처리한다.
  `Ctrl+Shift+B`는 창 `InputBindings`.
- **테스트:** `MarkdownRendererTests`(추출·렌더 id 대조), `OutlineViewModelTests`/`MainViewModel` 연결, `JsonSettingsStoreTests`(왕복), E2E 1개(켜기 → 항목 → 문서 바뀜 → 편집 모드에서 숨김).

- **리뷰 반영 (2026-12-05, csharp-reviewer):**
  - 앵커 이동 스크립트(`ViewerScriptBuilder.ScrollToAnchor`)는 본문 요소(`#content`) 안에서 id를 먼저 찾고, 없을 때만 페이지 전체에서 찾는다 — 제목 "Content"·"DocBase"의
    자동 id가 템플릿 요소(`<main id="content">`, `<base id="docbase">`)와 겹치면 템플릿 요소로 가던 것을 막는다(목차·본문 안 `#content` 링크 모두). 메서드는 프로토타입으로 부른다.
    단위 테스트는 스크립트 모양만 보고, 실제 이동은 E2E `OutlineTests.ChoosingHeadingWhoseIdMatchesTemplateElement_…`가 본다.
  - 같은 문서를 다시 읽으면(저장·자동 새로고침) 새 목록을 알린 뒤 `ActiveHeading`을 늘 다시 알린다 — 같은 절은 값이 같은 record라 속성 설정으로는 알림이 가지 않아,
    목록이 바뀌며 풀린 목록 선택이 다음 물음까지 돌아오지 않았다(`OutlineFollowTests`).
  - 제목 글자에 자동 링크(`<주소>`)의 주소를 넣고, 보이는 글자가 없는 제목(대체 글 없는 그림만)은 제목 id를 보인다(`MarkdownOutlineTests`). 리뷰가 든 이모지(`:tada:`)는
    이 앱 파이프라인에 이모지 확장이 없어 글자 그대로 나오므로 해당 없다.
  - 고치지 않은 LOW: 새 문서의 제목을 뽑는 동안 옛 목록이 잠깐 남음, 목록에서 ↑↓마다 문서가 스크롤함·목록에서 문서로 돌아가는 키 없음, 이동 실패는 로그만(설계상 허용).

### 17.13 코드 블록 구문 색상 (01 F-22, 2026-11-22)

- **라이브러리:** `TextMateSharp`(토큰화) + `TextMateSharp.Grammars`(VS Code와 같은 TextMate 문법 64개). 뷰어 스크립트를 막아 둔 구조(§6.2 안 A, §6.5 CSP)라
  highlight.js 같은 뷰어 쪽 스크립트 방식은 쓸 수 없어, 렌더링 단계(C#)에서 `<span class="tk-…">`를 만든다. 정규식 엔진은 네이티브 `libonigwrap.dll`(Oniguruma)이다.
  후보 비교(2026-11-22): ColorCode 2.0.15는 10배 이상 빠르지만 25개 언어뿐이고(bash·yaml·go·rust 없음) 2023-07 이후 갱신이 없다 — 사용자가 TextMateSharp를 골랐다.
- **측정(2026-11-22, Release, 이 PC):** 코드 200줄(약 5,600자) C# 153~175ms·C++ 126~351ms(ColorCode는 7~12ms). 처음 쓸 때 문법 목록·레지스트리 준비 약 1초,
  언어별 문법 로딩 0~300ms(C# 294ms, 셸 277ms, JSON·YAML·XML 2ms 이하). 그래서 **한 번에 표시하지 않고 두 단계로 나눈다**(사용자 결정).
- **두 단계 표시:**
  1. `MarkdownRenderer.RenderBody(markdown)` — 지금과 같은 자리에서 부른다. 코드 블록은 **이미 색을 입혀 기억해 둔 것만** 색을 입혀 내고(사전 조회뿐, 토큰화·라이브러리 준비 없음),
     나머지는 지금과 같은 HTML이다. 그래서 문서 표시 시간은 구문 색상이 없을 때와 같다.
  2. 문서를 보여 준 뒤 `DocumentViewModel`이 UI 스레드 밖에서 `MarkdownRenderer.RenderHighlightedBody(markdown, token)`을 부른다. 기억에 없는 블록을 토큰화해 기억에 넣고
     전체 본문 HTML을 돌려준다(색을 입힌 블록이 하나도 없으면 `null`). `DocumentViewModel`은 결과가 **화면에 보여 준 본문과 다를 때만** `IViewerHost.UpdateBodyAsync`로
     본문을 바꾼다(스크롤 유지, 찾는 중이면 뷰어가 다시 찾는다 — §17.11). "새로 토큰화했는가"로 판단하지 않는다 — 1단계와 2단계 사이에 다른 문서가 같은 블록을
     기억에 넣으면 화면은 색이 없는데 새로 입힌 것도 없는 경우가 생긴다(리뷰 2026-11-22).
  - 블록 하나에서 실패(문법 로딩·토큰화 예외)하면 그 블록만 색 없이 두고 로그를 남긴 뒤 나머지를 계속 입힌다. 로딩에 실패한 문법은 없는 것으로 기억해 다시 시도하지 않는다.
  - 2단계를 시작하는 곳: 문서 열기, 새로고침(`F5`·자동), 편집 중인 탭으로 돌아올 때, 편집 미리보기 갱신. 새 요청(다른 문서·새로고침·미리보기)이 시작되면 진행 중인
    2단계를 취소한다(`CancellationToken`, 줄마다 확인) — 앞 문서의 색이 새 문서를 덮지 않는다. 취소·실패는 로그만 남기고 문서는 색 없이 그대로 둔다.
  - 본문을 바꾸면 사용자가 그사이 한 글자 선택은 풀린다(알려진 한계 — 새로고침·미리보기와 같다).
  - **알려진 한계(리뷰 2026-11-22, 보류):** 색이 나오기 전에 시작한 다른 열기가 실패·거절되면(큰 파일 확인에서 취소 등) 화면에 남은 앞 문서는 색 없이 남는다(`F5`로 다시 입혀진다).
    편집 중인 블록은 글자를 칠 때마다 새 내용으로 기억에 쌓여, 큰 블록을 오래 고치면 기억 상한에 닿아 전부 비워질 수 있다(다시 입히면 된다).
- **코드 블록 렌더러:** Markdig `CodeBlockRenderer`를 상속한 렌더러로 바꿔 끼운다. 언어(`FencedCodeBlock.Info`)가 있고 색을 입힌 HTML이 있으면
  `<pre><code class="language-…">` 안에 그것을 쓰고, 아니면 기본 렌더러 그대로다(출력이 지금과 같다).
- **`CodeHighlighter`(Core, static):**
  - 언어 찾기: 정보 문자열을 소문자로 바꿔 문법의 id → 별칭 → 확장자(점 뺌) 순으로 찾는다(`csharp`·`c#`·`cs`, `shellscript`·`bash`·`sh`, `yaml`·`yml`). 추가 별칭 `shell` → `shellscript`.
  - 토큰화: 줄 단위(`IGrammar.TokenizeLine`, 줄마다 앞 줄의 상태를 넘김). 줄마다 시간 제한(`HighlightLineTimeout`)을 주고, 토큰이 줄 끝까지 덮지 않으면 남은 글자는 색 없이 쓴다.
    TextMateSharp의 스레드 안전성은 확인하지 못해 토큰화 전체를 잠금 하나로 직렬화한다. 레지스트리와 문법은 처음 쓸 때 만든다(앱 시작을 늦추지 않는다).
  - 분류: 토큰의 scope를 안쪽에서 바깥쪽으로 보며 처음 맞는 규칙의 클래스를 쓴다. 보간(`meta.interpolation`·`meta.embedded`·`meta.template.expression`)을 만나면 멈춘다 — 문자열 안 `{x}`의 `x`가 문자열 색이 되지 않게.

    | scope 앞부분 | 클래스 |
    |--------------|--------|
    | `comment` | `tk-comment` |
    | `string` | `tk-string` |
    | `constant.numeric`, `constant` | `tk-number` |
    | `support.type.property-name`, `entity.other.attribute-name` | `tk-attribute` |
    | `entity.name.tag` | `tk-tag` |
    | `entity.name.function`, `support.function` | `tk-function` |
    | `entity.name.type`·`class`·`namespace`·`section`, `entity.other.inherited-class`, `support.type`, `support.class` | `tk-type` |
    | `keyword.operator` | 글자로 시작하면(`new`, `typeof`, `and`) `tk-keyword`, 기호면 색 없음 |
    | `keyword`, `storage`, `variable.language` | `tk-keyword` |
    | `markup.inserted` / `markup.deleted` (diff) | `tk-inserted` / `tk-deleted` |

    변수·구두점은 색을 입히지 않는다(색 수를 줄여 03 "종이와 잉크" 방향을 지킨다). 같은 클래스가 이어지는 토큰은 한 `<span>`으로 합친다.
  - 글자는 모두 HTML 이스케이프하고, 클래스 이름은 위 고정 목록에서만 나온다 — 문서 내용이 태그·속성으로 들어갈 길이 없다(§6.5).
  - 기억(캐시): `(소문자 언어 문자열, 코드)` → 색 입힌 HTML. 기억한 코드 글자 수 합이 `HighlightCacheMaxLength`를 넘으면 전부 비운다(단순하게 — 다시 열면 다시 입힌다).
  - `MaxHighlightedBlockLength`를 넘는 블록은 입히지 않는다(5만 자 ≈ 수 초).
  - 2단계 생략(2026-12-09, 성능): 1단계(`RenderBody`)가 기억을 볼 때 "기억에 없고 입힐 수 있는 블록"(언어 있음, 크기 상한 안, 문법이 없다고 알려진 언어가 아님)이
    있었는지도 알려 준다. 없으면 `DocumentViewModel`이 2단계를 시작하지 않는다 — 편집 미리보기마다 문서를 한 번 더 해석·렌더링해 같은 본문을 얻고 버리던 것을 없앤다.
    문법이 없는 언어는 한 번 찾아본 뒤 `CodeHighlighter`가 잠금 없이 읽는 목록에 남긴다.
  - scope 판정 기억(2026-12-10, 성능): `ClassOf`가 토큰마다 scope를 안에서 밖으로 보며 접두사 20여 개를 비교하던 것을, scope 이름별 판정
    (보간인지·연산자인지·색 클래스)을 `ScopeRules`에 기억해 한 번만 한다. 이름 수 상한 `HighlightScopeRuleCacheMaxEntries`(4,096)를 넘으면 기억하지 않는다.
    옛 판정과 무작위 scope 목록 20만 개에서 같고, 그 비교 시간이 71ms → 31ms(토큰화 자체가 주된 비용이라 체감은 작다).
- **스타일:** `viewer.css`의 `--code-*` 변수 8개(테마 블록마다)와 `.tk-*` 규칙. 테마를 바꿔도 다시 렌더링하지 않는다(CSS 변수만 바뀐다). 색 값은 03 §6.1.
- **도움말 창:** `RenderBody`만 부르므로 색을 입히지 않는다(같은 블록을 뷰어에서 이미 입혔다면 기억에서 나온다).
- **배포:** `TextMateSharp.dll`(0.15MB)·`TextMateSharp.Grammars.dll`(6.7MB)·`Onigwrap.dll`·네이티브 `libonigwrap.dll`(win-x64 0.5MB)이 배포본에 더해진다.
- **테스트:** `CodeHighlighterTests`(언어 찾기, 분류, 이스케이프, 여러 줄 상태, 캐시, 취소, 큰 블록), `MarkdownRendererTests`(두 단계 출력), `DocumentViewModelHighlightTests`
  (2단계 본문 교체, 취소, `null`이면 교체 없음), `ViewerTemplateTests`(색 토큰 03 §6.1과 대조), `LicenseNoticesTests`(고지).

### 17.14 창 하나로 열기 — 단일 인스턴스 (01 F-23, 2026-11-22)

- **역할 나누기:** 메인 창을 띄우는 실행은 시작할 때 이름 있는 뮤텍스(`PrimaryInstanceMutexName`)를 잡아 본다. 잡은 앱이 **받는 창**이다
  — 창을 만들기 전에 이름 있는 파이프(`OpenRequestPipeName.<세션 번호>`)를 열어 열기 요청을 받는다. 잡지 못한 앱은 설정이
  `openInSingleWindow`면 받은 인수를 넘기고 끝나고, 아니면 자기 창을 띄운다. 받는 창은 **자기 설정과 상관없이** 늘 받는다 — 설정을 켠 뒤의
  첫 실행부터 지금 창으로 오게 하려는 것이다. 뮤텍스로 가르므로 동시에 여러 개가 실행돼도(탐색기에서 파일 여러 개 열기) 하나만 받는 창이 된다.
- **기존 뮤텍스와의 구분:** `InstanceMutexName`(§15.1)은 "앱이 켜져 있다"를 설치 프로그램에 알리려고 모든 창이 만들기만 한다(쥐지 않는다).
  `PrimaryInstanceMutexName`은 한 앱만 쥔다. 둘은 따로 둔다.
- **요청 형식 (`OpenRequestProtocol`, Core):** UTF-8 한 줄 JSON `{"v":1,"args":[…],"cwd":"…"}` + `\n`. `args`는 넘기는 쪽이 받은 명령줄
  인수 그대로, `cwd`는 그 앱의 작업 폴더다. 받는 쪽이 `CommandLineParser.Parse(args, cwd)`로 풀어 시작할 때와 같은 `StartupRequest`를 얻는다
  (§9) — 해석 규칙을 두 군데에 두지 않는다. `v`가 다르거나 항목이 빠졌으면 읽지 않는다(버전이 다른 포터블 exe와 섞였을 때).
- **주고받기:** 받는 쪽(`OpenRequestServer`)은 한 줄을 읽어 `OK` 또는 `ERR` 한 줄로 답한 뒤 요청을 처리기로 넘긴다. 답을 먼저 보내므로
  넘기는 쪽(`OpenRequestClient.TrySendAsync`)은 창이 뜨기를 기다리지 않는다. 넘기는 쪽은 `OpenRequestTimeout`(5초) 안에 `OK`를 받지 못하면
  실패로 본다. 받는 쪽은 한 줄이 `MaxOpenRequestBytes`를 넘거나 5초 안에 오지 않으면 버린다. 요청 하나가 잘못돼도 다음 요청은 받는다.
  **`OK`로 답한 요청은 반드시 처리기로 넘긴다** — 넘기는 쪽은 답을 받으면 끝나므로 그 뒤에 잃으면 아무도 열지 않는다. 그래서 답을 쓴 직후
  처리기를 부르고, 상대가 연결을 닫기를 기다리는 일은 그 뒤에 한다(기다리다 실패해도 잃는 것이 없다). 파이프에는 버퍼(4KB)를 준다 — 버퍼가
  없으면 답 쓰기가 상대가 다 읽을 때까지 끝나지 않고, `Flush`도 같은 이유로 부르지 않는다(멈춘 상대에게 붙잡힌다, 테스트로 확인).
  받는 루프는 예상하지 못한 예외에도 끝내지 않고 1초 쉬었다가 다시 받는다 — 끝나면 뮤텍스만 쥔 채 파이프가 사라진다.
- **넘기지 못했을 때:** 뮤텍스를 다시 잡아 보고(받는 창이 그사이 닫혔으면 이 앱이 받는 창이 된다) 자기 창을 띄워 연다 — 요청을 잃지 않는다.
- **보안:** 파이프는 양쪽 모두 `PipeOptions.CurrentUserOnly`로 연다(같은 Windows 사용자만). 파이프 이름은 컴퓨터 전체에서 보이므로 세션
  번호를 붙여 사용자 세션을 나눈다(뮤텍스는 이름만으로 세션마다 따로다). 넘어오는 것은 경로뿐이고, 받는 쪽은 그것을 명령줄 인수와 똑같이
  다룬다(존재 확인 뒤 열기) — 같은 사용자가 명령줄로 줄 수 있는 것 이상을 할 수 없다. 요청 내용은 로그에 쓰지 않는다(요청 종류만 남긴다).
  관리자 권한으로 띄운 창과 보통 권한의 실행은 서로 붙지 못할 수 있다 — 그러면 넘기지 못한 것으로 보고 새 창을 띄운다(확인하지 않은 조합이다).
  **뮤텍스를 열지 못할 때 (2026-11-23):** 권한이 다른 실행이 먼저 만든 뮤텍스는 열 때 `UnauthorizedAccessException`이 난다(`NamedMutexTests`가
  현재 사용자를 거부한 뮤텍스로 재현). 예전에는 이 예외가 시작 전체를 실패시켰다("시작하지 못했습니다"). 이제 `NamedMutex.TryOpen`이 잡아 경고를
  남기고 `null`을 돌린다 — `TryBecomePrimary`는 받는 창이 되지 못한 것으로 보고, 넘기기도 실패하면 자기 창을 띄운다. 실제 권한 조합(같은
  계정의 관리자 권한 창, 다른 관리자 계정으로 켠 창)에서 예외가 나는지는 실행해 보지 않았다.
- **받는 쪽 처리 (`App.SingleInstance.cs`):** 파이프 스레드에서 온 요청을 UI 스레드로 넘겨 **온 순서대로 하나씩** 처리한다(앞 요청의 작업에
  이어 붙인다). 순서: 메인 창과 시작 인수 처리가 끝나기를 기다림 → 인수 해석(UI 스레드 밖) → 창을 맨 앞으로 → 창이 대화상자에 막혀 있으면
  풀릴 때까지 0.2초마다 다시 봄 → `MainViewModel.OpenRequestAsync(request)`. 시작 인수를 다 연 뒤에 넘겨받은 요청을 열어야 지난 탭 복원이나
  시작 파일이 넘겨받은 파일을 덮지 않는다.
- **`MainViewModel.OpenRequestAsync`:** `OpenFile` → `NavigateToFileAsync`(고정 탭, 시작 인수·끌어다 놓기와 같다), `OpenFolder` →
  `NavigateToFolderAsync`, `InvalidPath` → 경로 없음 알림, 그 밖(`None`, 등록·해제)은 아무것도 하지 않는다. `InitializeAsync`도 `None`이 아닌
  요청은 이 메서드로 연다.
- **창을 맨 앞으로 (`WindowActivator`, App):** 넘기는 쪽이 넘기기 전에 `AllowSetForegroundWindow(ASFW_ANY)`를 부른다 — Windows는 맨 앞 창을
  가진 프로세스가 허락해야 다른 프로세스가 맨 앞으로 나올 수 있다. 받는 쪽은 최소화돼 있으면 `ShowWindow(SW_RESTORE)`(최대화했던 창을 작게
  되돌리지 않게 `WindowState`를 쓰지 않는다) 뒤 `SetForegroundWindow`를 부른다. 창이 대화상자에 막혀 있으면(`IsWindowEnabled`가 거짓)
  `GetLastActivePopup`으로 그 대화상자를 올린다.
- **받기를 멈추는 때:** 메인 창이 닫히면(`Closed`) 파이프를 닫고 뮤텍스를 놓는다 — 다음에 실행된 앱이 받는 창이 된다. 창을 띄우지 못한
  때(WebView2 Runtime 없음 안내, 시작 중 예외)에도 멈춘다 — 열 창이 없는 앱이 요청을 받아들이기만 하지 않게. 닫히는 중인 창에 넘어온
  요청은 열리지 않고 사라질 수 있다(알려진 한계 — 로그에 경고를 남긴다). 뮤텍스는 쥔 스레드에서만 놓을 수 있어, 잡기와 놓기를 모두 UI 스레드에서 한다.
- **설정 (`⋯` → 창 하나로 열기):** `MainWindow.OpenInSingleWindow`(메뉴 체크)와 `OpenInSingleWindowChanged` 이벤트. App이 바뀔 때 바로
  저장하고(§10) 상태 표시줄로 알린다. 저장하지 못하면 "설정을 저장하지 못했습니다"를 보여 준다. 다른 창의 메뉴 체크는 그 창을 다시 띄울
  때까지 예전 값으로 보일 수 있다(알려진 한계 — "여러 창"으로 쓸 때만 생긴다).
- **Debug 빌드·E2E 격리:** Debug 빌드는 뮤텍스·파이프 이름 뒤에 `.Debug`를 붙여 설치본(Release)과 섞이지 않는다 — 개발 중인 앱이 켜 둔
  설치본에 요청을 넘기지 않는다. Debug 빌드에서만 환경 변수 `MDFILEVIEWER_E2E_INSTANCE`의 값을 더 붙인다. E2E(`AppSession`)는 실행마다 다른
  값을 주어 테스트 앱이 스스로 받는 창이 되게 하고, 창 하나로 열기를 보는 테스트만 두 실행에 같은 값을 준다.
- **테스트:** `OpenRequestProtocolTests`(왕복, 줄 바꿈이 든 인수, 틀린 형식·다른 판), `OpenRequestChannelTests`(실제 파이프 — 전달, 한꺼번에
  8개, 받는 창 없음, 틀린 형식·한도 초과 뒤에도 계속 받음, 처리기 예외, 닫은 뒤), `MainViewModelOpenRequestTests`(파일·이미 열린 파일·폴더·
  없는 경로·인수 없음·등록 해제), `JsonSettingsStoreTests`(기본값·왕복·틀린 형식), E2E `SingleInstanceTests`(두 번째 실행이 넘기고 끝남,
  메뉴에서 끄면 새 창).

### 17.15 릴리즈 노트 (01 F-24, 2026-11-22)

- **문서:** `Resources/release-notes.md`(Core). 도움말과 같이 출력 폴더의 `Resources\`로 복사되어 배포본에 들어간다. 버전마다 `## 1.2.3`
  제목 하나(뒤에 날짜 같은 덧붙임 가능), 최신 버전이 위. 버전 안은 `### ` 소제목과 목록으로 쓴다.
- **창:** `HelpWindow`를 그대로 쓴다 — 왼쪽 목록은 `HelpDocument`가 렌더 결과의 `<h2>`에서 뽑으므로(§17.4) 버전 목록이 된다. 창 제목·
  AutomationId(`HelpWindow` / `ReleaseNotesWindow`)·목록의 접근성 이름("목차" / "버전")은 문서마다 달라 생성자에서 받는다. App은 문서별로
  창을 하나씩만 둔다(`BundledDocument` → 창).
- **`ReleaseNotes`(Core):** `DefaultPath`와 `Versions(markdown)`(코드 블록 밖의 `## x.y.z` 제목을 적힌 순서대로). 창을 띄우는 데는 쓰지 않고,
  문서가 규칙대로 쓰였는지 테스트가 볼 때 쓴다.
- **테스트:** `ReleaseNotesTests` — 버전 제목 읽기, 내장 문서의 버전이 최신순이고 겹치지 않음, 최신 버전이 `Directory.Build.props`의
  `<Version>`보다 낮지 않음(버전을 올리고 노트를 빠뜨리면 실패), `## ` 제목이 모두 버전임(창 목록에 버전만 보이게). E2E
  `ReleaseNotesButton_OpensWindowListingVersions`.

### 17.16 Mermaid 다이어그램 (01 F-25, 2026-11-22)

- **방식 (PoC-9):** 뷰어에서 앱 폴더의 스크립트만 실행을 허용하고(§6.2 4, §6.5), 앱 스크립트 `viewer.js`가 내장 `mermaid.min.js`로 그린다.
  렌더러(Markdig)는 바꾸지 않는다 — ```` ```mermaid ```` 블록은 지금처럼 `<pre><code class="language-mermaid">원문</code></pre>`로 나오고
  (꺾쇠는 이스케이프된 글자), `viewer.js`가 그 모양을 찾아 `<pre>`를 통째로 `<div class="diagram">SVG</div>`로 바꾼다.
  구문 색상(§17.13)은 `mermaid`를 모르는 언어로 보아 건드리지 않는다(`MarkdownDiagramBlockTests`).
- **부르는 곳:** `ViewerScriptBuilder.RenderDiagrams`(`if(window.mdfv){window.mdfv.renderDiagrams();}`)를 본문·테마를 바꾸는 스크립트
  (`ShowDocument`, `UpdateBody`, `SetTheme`) 끝에 붙인다. 스크롤 스크립트에는 붙이지 않는다. `window.mdfv`가 없으면(스크립트를 읽지 못함) 아무 일도 하지 않고
  문서는 코드 블록으로 보인다.
- **지연 로드:** `renderDiagrams()`가 그릴 블록을 찾았을 때만 `<script src="https://appassets.example/mermaid.min.js">`를 `<head>`에 넣는다(한 번).
  그림 없는 문서에서는 라이브러리를 읽지 않는다(요청 기록으로 확인). 읽기에 실패하거나 읽은 것을 쓸 수 없으면 다음 호출에서 다시 시도하고, 그동안 문서는 코드 블록으로 남는다.
- **그리기:** `mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme })` 뒤 블록마다 `mermaid.render('mdfv-diagram-N', 원문)`.
  테마는 `<html data-theme>`이 `dark`면 `dark`, 아니면 `default`. 블록은 문서 순서대로 하나씩 그린다.
- **보안 경계:** 문서가 스크립트를 실행하지 못하게 하는 것은 CSP다(§6.5). `strict`는 그 안쪽의 한 겹으로, 그림 원문의 스크립트·이벤트 속성을 지우고
  클릭 동작을 만들지 않는다. 그림 글자에 넣은 `<img>` 같은 태그는 정화된 채 그림 안에 남는다 — 문서 본문에 직접 쓴 HTML이 할 수 있는 것(그림·링크·스타일)을
  넘지 않고, 같은 CSP와 탐색 가로채기(§6.4)를 받는다.
- **실패한 블록:** `render`가 던지면 그 `<pre>`에 `data-diagram-failed`를 붙여 원문 그대로 두고(같은 본문에서 다시 시도하지 않는다 — 본문이 바뀌면 새 요소라 다시 시도한다),
  Mermaid가 `body`에 남긴 임시 요소(id가 그림 id, `d`+id, `i`+id)를 지운다. 오류 그림을 문서에 넣지 않는다.
- **기억(캐시):** `테마 + 원문 → SVG`를 `CACHE_LIMIT`(200)개까지 기억한다. 넘으면 전부 비운다. 기억한 그림은 `renderDiagrams()` 호출 안에서 바로 넣는다 —
  본문을 넣은 같은 스크립트 안이라 화면이 한 번 그려지기 전이고, 구문 색상 2단계의 본문 교체·새로고침·편집 미리보기에서 코드 블록이 깜박이지 않는다.
- **다시 그리기(테마):** 그린 그림 요소와 그 원문을 `WeakMap`에 둔다. 테마가 바뀌면 그 요소들을 새 테마로 다시 그린다. 문서가 흉내 낸
  `<div class="diagram">`은 이 맵에 없으므로 건드리지 않는다.
- **문서 전환과의 경쟁:** `renderDiagrams()`를 부를 때마다 세대 번호를 올리고, 그리는 중인 앞선 호출은 `await` 뒤마다 번호를 확인해 그만둔다.
  번호가 바뀐 뒤에 끝난 그림은 넣지도 기억하지도 않는다 — 뒤 호출이 `initialize`로 테마를 바꾼 뒤에 끝났을 수 있어, 기억하면 다른 테마 색의 그림이
  앞 테마 이름으로 남는다(리뷰 지적). 앞 문서의 그림이 새 문서에 끼어들지 않는다.
  테마를 바꿔 다시 그리던 그림이 실패하면 앞 테마의 그림을 그대로 둔다.
- **DOM clobbering:** §6.2와 같은 이유로 `viewer.js`는 `document.x`·`element.x`를 읽지 않고, 본문이 들어오기 전(파일이 읽힐 때) 잡아 둔 프로토타입
  메서드·접근자를 `call`로 쓴다. 진입점 `window.mdfv`는 `Object.defineProperty`로 바꿀 수 없게 둬 본문의 `<img name="mdfv">`가 덮지 못한다
  (바꿀 수 없는 자체 속성이 이름 있는 요소보다 먼저 잡힌다 — 확인). `window.mermaid`도 라이브러리가 만든 자체 속성이라 `<img name="mermaid">`보다 먼저 잡혔다(확인).
- **스타일:** `.markdown-body .diagram`은 아래 여백 16px과 가로 스크롤(`overflow-x: auto`), 안의 `svg`는 `display: block; height: auto`(03 §6.2).
  그림 안의 색은 Mermaid 테마가 SVG 안 `<style>`로 넣는다(CSP `style-src 'unsafe-inline'` 아래 동작).
- **확인 결과 (2026-11-22, 시험 앱 — 실제 `Resources`를 앱과 같은 WebView2 설정으로 로드, Runtime 157.0.4341.60):**
  그림 없는 문서에서 라이브러리 요청 없음 / 상태 다이어그램·순서도 등 그림 3개가 그려지고 틀린 블록 1개는 원문 유지 / 문서의 `<script>`·`<img onerror>`·
  `javascript:` 링크(클릭), 그림 원문 안의 `<img onerror>`·`<script>`·`click "javascript:"`가 모두 실행되지 않음 / 문서가 흉내 낸 `div.diagram`은 그대로 /
  `body`에 남은 임시 요소 없음 / 같은 본문 재삽입 직후(같은 호출) 그림 3개 / 테마 전환 뒤 SVG가 바뀜 / 그림 30개를 그리는 도중 다른 문서로 바꾸면 새 문서에 그림 0개 /
  `getElementById`·`querySelector`·`createElement`를 덮는 요소가 든 문서에서도 그림이 그려짐.
  그림 레이블에 넣은 `<img>`는 `onerror`가 지워진 채 그림 안에 남는다(실행되지 않음).
- **보안 리뷰 (2026-11-22, security-reviewer):** 문서가 스크립트를 실행시키는 경로는 찾지 못했다(인라인·이벤트 속성·`javascript:`·문서 폴더의 js·`<base>`·`<meta http-equiv>`·`<iframe>`·`<object>`·SVG를 정책과 코드로 확인).
  - **확인해 본 지적:** "라이브러리를 처음 읽는 순간 본문이 `<img name="implementation">`으로 `document.implementation`을 덮고 있으면 DOMPurify가 꺼진다"(번들 코드 근거의 추정) —
    시험 앱으로 그 상태를 만들어 봤다(`document.implementation`이 요소로 덮인 것 확인). 그림 글자의 `<script>`·`onerror`는 덮지 않았을 때와 똑같이 지워졌고 실행도 없었다.
    재현되지 않아 지연 로드를 유지한다. 다만 이 정화가 어떤 문서에서도 유지된다고 증명한 것은 아니므로, 위 "보안 경계"대로 CSP를 경계로 본다.
  - **반영:** 세대가 바뀐 뒤 끝난 그림을 기억하지 않음, 쓸 수 없는 라이브러리도 다시 시도, 넣기(`show`)의 오류를 문법 오류로 취급하지 않음, 다시 그리기 실패 시 앞 그림 유지,
    `Resources`의 스크립트 파일이 둘뿐임을 보는 테스트.
  - **반영하지 않은 것:** 가상 호스트 매핑을 `DenyCors`로 바꾸기(그림·글꼴 로드에 영향이 없는지 실행 확인이 필요 — 지금은 CSP `default-src 'none'`이 `fetch`를 막는다), 그리기 실패를 로그로 남길 통로(웹 메시지를 닫아 두어 없다), 기억하는 그림의 바이트 상한(개수 200만 본다), `maxTextSize`·`maxEdges`를 기본값보다 낮추기, 같은 원문이 한 문서에 두 번 나올 때 SVG 안 id 겹침(화면 문제는 확인하지 않았다), mermaid 11.17.2의 알려진 취약점 공지 확인.
- **알려진 한계:**
  - 그림은 문서가 보인 뒤에 그려져 아래 내용이 밀린다. 앵커로 연 위치·복원한 스크롤 위치·찾기(§17.11) 결과 개수가 그리기 전 기준일 수 있다. 확인·보정하지 않았다.
  - 그림이 많은 문서는 순서대로 그려져 뒤쪽 그림이 늦게 나타난다(12.3.0 기준 20개 1.4초 — 11.17.2로는 재지 않았다).
  - 그림의 접근성 이름(스크린 리더가 읽는 내용)은 Mermaid가 만드는 대로다 — 확인하지 않았다.
  - 포터블(단일 exe) 배포본에서 `Resources\mermaid.min.js`·`viewer.js`가 풀려 읽히는지는 배포본 확인(05 9-x) 때 본다.
- **테스트:** `ViewerTemplateTests` — CSP 고정, 템플릿이 스크립트를 앱 폴더의 `viewer.js` 하나만 절대 URL로 읽음, `viewer.js`가 라이브러리를 지연 로드하고 `strict`를 씀,
  `ViewerScriptBuilder`가 부르는 진입점이 있음, `document.x`를 읽지 않음, 내장 파일의 버전이 상수·고지 파일과 같음, 넓은 그림 스타일, `Resources`의 스크립트 파일은 둘뿐.
  `ViewerScriptBuilderTests` — 본문·테마 스크립트 끝에 그리기 호출, 스크롤 스크립트에는 없음. `MarkdownDiagramBlockTests` — 렌더 결과의 블록 모양.
  E2E `DiagramTests.MermaidBlock_BecomesDiagramAndBrokenBlockStaysAsCode`(작성·빌드만, 미실행). `viewer.js`의 동작 자체(브라우저 안)는 단위 테스트로 볼 수 없어
  위 시험 앱과 E2E로 본다.

### 17.17 인쇄, PDF·HTML로 내보내기 (01 F-26, 2026-11-23)

- **새 의존성 없음.** 인쇄와 PDF는 WebView2의 `CoreWebView2.ShowPrintUI(Browser)`·`PrintToPdfAsync`, HTML은 뷰어의 본문을 꺼내 Core가 문서로 만든다.
- **흐름:** `MainViewModel.Export.cs`의 `PrintCommand`·`ExportPdfCommand`·`ExportHtmlCommand`(문서가 보이고 파일 경로가 있을 때만 실행 가능)
  → `IDialogService.PickSaveFile`(PDF·HTML) → `IViewerHost.ShowPrintDialogAsync` / `SaveAsPdfAsync` / `GetOutputHtmlAsync`
  → (HTML만) `HtmlExporter.Build` + 파일 쓰기(UI 스레드 밖, UTF-8 BOM 없음) → 상태 표시줄.
  파일 쓰기 실패·뷰어 실패(`IOException`·`UnauthorizedAccessException`·`InvalidOperationException`·`TimeoutException`)는 로그와 대화상자로 끝낸다.
- **항상 밝은 테마 — 두 부분으로 나눠 푼다.**
  - **색:** `viewer.css`의 `@media print` 블록이 `:root[data-theme="dark"]`의 색 토큰을 밝은 테마 값으로 덮는다. 인쇄 미리보기와
    `PrintToPdfAsync`는 인쇄용 스타일로 그리므로 화면의 테마 속성을 건드리지 않고 밝게 나온다. CSS에는 블록을 가리켜 다시 쓰는 방법이
    없어 값을 한 번 더 적었다 — `ViewerTemplateTests.Stylesheet_PrintsDarkThemeWithLightTokens`가 밝은 테마 블록과 같은지 비교한다.
  - **Mermaid 그림:** 그림의 색은 그릴 때 SVG에 박히므로 CSS로 바꿀 수 없다. 내보내기 전에 `viewer.js`의 `prepareOutput()`이
    어두운 테마로 그려 둔 그림마다 밝은 그림을 따로 그려 그 상자 안에 숨겨서 붙인다(`div.diagram-light`, 상자에 `data-has-light`).
    화면에서는 숨기고 인쇄용 스타일에서만 어두운 그림 대신 보여 준다. 밝은 테마면 할 일이 없다. 본문을 다시 넣으면 사라지고, 그린 결과는 기억한다.
  - 테마를 잠깐 밝게 바꿨다가 되돌리는 방식은 쓰지 않았다 — 인쇄 창은 띄우고 바로 돌아와 언제 되돌릴지 알 수 없고, 화면이 번쩍인다.
- **준비를 기다리는 방법:** 밝은 그림 그리기는 비동기(Promise)인데 웹 메시지를 닫아 두어(§6.3) 끝났다고 알릴 통로가 없다.
  호스트가 `prepareOutput()`을 부른 뒤 `isOutputReady()`가 참이 될 때까지 50ms 간격으로 묻는다(`WebViewHost.Output.cs`, 최대 30초).
  이 동안 뷰어 잠금을 쥐고 있어 본문 교체·테마 변경이 끼어들지 않는다.
- **그리기 직렬화:** Mermaid 설정(테마)은 전역이라 어두운 그림 그리기와 밝은 그림 그리기가 겹치면 테마가 섞인다. `viewer.js`의 그리기를
  모두 하나의 큐(`enqueue`)로 차례대로 한다. `prepareOutput`은 큐 끝에 들어가므로, 아직 코드 블록인 그림이 다 그려진 뒤에 준비가 끝난다.
- **HTML 만들기 (`HtmlExporter`):** `exportHtml()`이 본문의 복사본에서 어두운 그림을 밝은 그림으로 바꿔 돌려주고(화면은 그대로),
  Core가 `<!DOCTYPE html>` + `data-theme="light"` + `<style>`(`viewer.css` 전체) + `<main class="markdown-body">`로 감싼다.
  - **그림 넣기:** `<img src>`가 로컬 파일이면(문서 기준 상대 경로, 루트 기준 경로, `file:` 주소) `data:` URI로 바꾼다. `?`·`#` 뒤는 떼고
    `%20` 같은 이스케이프는 푼다. 그림 확장자(png·jpg·gif·svg·webp·bmp·ico·avif)가 아니면 읽지 않는다 — 그림이 아닌 파일을 통째로
    넣지 않는다. `MaxEmbeddedImageBytes`를 넘거나 읽지 못하면 원래 주소로 남기고 개수를 센다. 원격(`http`·`https`)·`data:`는 그대로 둔다.
  - **보안:** 문서의 원시 HTML에 든 `<script>`·이벤트 속성은 뷰어에서 CSP가 막고 있을 뿐 본문에는 들어 있다. 내보낸 파일에도
    CSP를 넣는다 — `default-src 'none'; img-src data: https: file:; style-src 'unsafe-inline'; font-src data:; form-action 'none'; base-uri 'none'`.
    스크립트 출처를 하나도 허용하지 않는다. 스타일 글자 안의 `</`는 `<\/`로 바꿔 `<style>`을 끝내지 못하게 한다.
- **리뷰 반영 (code-reviewer, 2026-11-23 — CRITICAL 없음, HIGH 1·MEDIUM 3·LOW 3):**
  - **HIGH — 넣는 그림의 범위:** 처음 구현은 `file:` 주소·다른 드라이브·UNC 경로의 그림도 읽어 넣었다. 뷰어는 문서가 있는 루트 하나만
    가상 호스트로 열어 두므로(§6.2) 그런 그림은 화면에 나오지 않는다 — 화면에 없던 파일이 내보낸 파일에 실리고, 문서가 적어 둔 서버에
    접속(SMB)하게 된다. 이제 **절대 주소는 건드리지 않고, 상대 주소가 문서 루트(`DocumentUrlMapper.GetRootFolder`) 안으로 풀릴 때만** 읽는다.
    `//server/share/a.png`처럼 상대 주소 모양으로 다른 서버를 가리키는 것도 루트 검사에서 걸린다.
  - **MEDIUM — 문서가 바뀐 경우:** 저장 위치를 묻는 동안 보고 있는 문서가 바뀌면(창 하나로 열기로 넘어온 파일 등) 고른 이름으로 다른 문서가
    나갈 수 있었다. 대화상자가 닫힌 뒤 `Document.FilePath`가 그대로인지 보고, 다르면 내보내지 않고 상태 표시줄로 알린다.
    (확인한 뒤 뷰어 잠금을 얻기까지의 짧은 틈은 남는다 — 알려진 한계.)
  - **MEDIUM — 덮어쓰기:** HTML은 옆의 임시 파일(`<이름>.mdfv-part`)에 다 쓴 뒤 고른 이름으로 바꾼다 — 쓰다 실패해도 기존 파일이 반쪽으로 남지 않는다.
  - **MEDIUM — 시간 제한:** `PrintToPdfAsync`에 2분 제한을 건다(끝나지 않으면 뷰어 잠금을 쥔 채 이후 표시가 모두 멈춘다). 준비를 기다리는
    동안 취소에 반응한다.
  - **LOW:** 뷰어 프로세스가 끝났을 때의 `COMException`·이상한 답의 `JsonException`을 `InvalidOperationException`으로 바꿔 "내보내지 못했습니다"로
    알린다. 내보낸 파일의 CSP `img-src`에서 `http:`를 뺐다(뷰어와 같게 — 위 CSP 문자열은 `img-src data: https: file:`이다).
  - **반영하지 않은 것:** `<img srcset>`은 처리하지 않는다(상대 경로 `srcset`이 있으면 내보낸 파일에서 그 그림이 깨질 수 있다 — 알려진 한계).
    그리기 큐가 끝나지 않는 그림 하나에 막히면 이후 그리기가 모두 기다린다(직렬화 전에는 겹쳐 돌았다) — 재현하지 못해 두었다.
- **여백에 찍히는 바탕색 (2026-11-23 사용자 보고):** 어두운 테마에서 만든 PDF의 용지 여백이 어두운 색으로 찍혀 테두리처럼 보였다.
  WebView2의 `DefaultBackgroundColor`(템플릿을 불러오는 동안 번쩍이지 않게 테마 바탕색을 넣어 둔다, §6.6)는 페이지가 칠하지 않는 곳에 깔리는데,
  인쇄물에서는 용지 여백이 그런 곳이다. PoC-10에서 이 색을 어둡게 두면 여백이 어둡고 흰색으로 두면 사라지는 것을 PDF로 확인했다
  (처음 PoC는 기본값인 흰색으로 돌려 이 문제가 보이지 않았다). 내보내는 동안 종이색으로 둔다(`MarkdownView.UsePaperBackground`) —
  PDF는 만든 뒤 바로 되돌리고, 인쇄 창은 닫히는 때를 알 수 없어 다음 템플릿 로드·테마 변경 때 되돌린다. 화면은 템플릿이 전체를 칠해 달라 보이지 않는다.
  인쇄 미리보기 창에서도 여백이 밝게 나오는지는 실행해 보지 않았다.
- **종이용 스타일:** 본문 여백 0(용지 설정이 정한다), `pre code`는 `pre-wrap` + 아무 데서나 줄 바꿈, 표·그림 상자의 가로 스크롤 해제,
  제목 `break-after: avoid`, 코드·표·그림·인용 `break-inside: avoid`.
- **PoC-10 (2026-11-23, 저장소 밖 시험 프로그램 — 창을 띄우지 않는 WebView2에 실제 `Resources`를 물림. WebView2 Runtime 157):**
  - 어두운 테마에서 `PrintToPdfAsync` 결과가 밝은 테마로 나온다(글·코드 색·표·인용·Mermaid 그림 2개). 밝은 테마의 결과와 파일 크기가 같다.
  - 문서를 넣은 직후(그림이 그려지기 전) 준비를 시켜도 그림이 다 그려진 뒤에 끝난다 — 화면 그림 2개, 밝은 사본 2개, 틀린 블록 1개는 코드로 남음.
    걸린 시간은 처음(라이브러리 읽기 포함) 약 5초, 기억한 뒤 0.6초, 밝은 테마 0.01초.
  - 내보낸 HTML을 파일 주소로 열면 그림(넣은 PNG)·SVG 2개가 보이고 바탕 흰색·글자 `#1E2228`이며, 본문의 `<script>`가 실행되지 않는다(제목이 바뀌지 않음).
  - 내보낸 뒤 화면의 테마 속성과 그림 수는 그대로다.
  - 처음에는 긴 코드 줄이 종이에서 잘렸다(`pre`가 아니라 `pre code`에 `white-space: pre`가 걸려 있었다) — 고친 뒤 줄이 바뀌는 것을 PDF로 확인.
- **확인하지 못한 것:** 인쇄 미리보기 창(`ShowPrintUI`)이 실제로 뜨는지와 그 미리보기의 모양, `Ctrl+P`·메뉴 동작, 저장 대화상자,
  앱 안에서의 PDF·HTML 결과(시험 프로그램은 앱의 `WebViewHost`가 아니라 같은 스크립트를 직접 불렀다), 쪽이 여러 장인 문서의 쪽 나눔,
  큰 그림·넓은 표, 배포본.
- **테스트:** `HtmlExporterTests`(문서 틀, CSP, 그림 넣기·경로 풀기·남기기, 태그 경계, 스타일 닫힘 방지, 크기 제한),
  `MainViewModelExportTests`(명령 가능 여부, 권하는 이름·폴더, 취소, 성공·실패 알림, 파일 내용),
  `ViewerTemplateTests`(진입점 이름, 인쇄용 색 = 밝은 테마 색, 밝은 사본 표시 규칙). `viewer.js`의 동작과 `WebViewHost.Output.cs`는
  단위 테스트로 볼 수 없어 PoC-10과 실행 확인으로 본다. E2E는 만들지 않았다.

### 17.18 트리에서 파일 관리 (01 F-27, 2026-11-24)

- **구성:**
  - `Core/Services/FileNameRules.TryNormalize(input, fallbackExtension, out error)` — 이름을 다듬고 검사한다(순수 함수, 파일 시스템에 묻지 않는다).
    앞뒤 공백 제거 → 빈 이름 → `Path.GetInvalidFileNameChars()`(경로 구분자 포함 — 고른 폴더 밖으로 나가지 못한다) → Markdown 확장자가 없으면
    `fallbackExtension` 붙임 → 이름 부분이 점·공백뿐인지 → 첫 점 앞이 장치 이름인지 → `MaxFileNameLength`. 이유는 `UiText` 문구로 돌려준다.
  - `Core/Abstractions/IFileOperations` + `Core/Services/FileOperations` — `Exists`(파일 또는 폴더), `CreateEmptyFile`(`FileMode.CreateNew` —
    확인과 만들기 사이에 생긴 파일을 덮지 않는다), `Rename`(`File.Move(overwrite: false)`), `UsesRecycleBin`, `Delete(path, toRecycleBin)`.
    `MainServices.Files`로 주입한다(기본값은 실제 구현, 테스트는 `FakeFileOperations`).
  - `Core/Models/TextPromptRequest` + `IDialogService.PromptText` — 제목·설명·처음 글자·선택 길이·버튼 글자·검사 함수 둘
    (`Validate`: 입력할 때마다, 이름 규칙만 / `ValidateOnConfirm`: 확인을 누를 때 한 번, 이미 있는 이름인지까지). App은
    `Views/TextInputDialog`(`MessageDialog`와 같은 모양)로 띄운다. 창은 검사 함수의 결과를 보여 주기만 한다 — 규칙은 Core에 있다.
  - `Core/ViewModels/MainViewModel.Files.cs` — `NewDocumentCommand`(폴더 노드), `RenameFileCommand`·`DeleteFileCommand`(md 파일 노드).
    `RelayCommand<TreeNodeViewModel>`이고 다른 종류의 노드에서는 `CanExecute`가 `false`다.
  - App `MainWindow.Menus.cs` — 트리 우클릭 메뉴 항목과 `OnTreePreviewKeyDown`(`F2`·`Delete`, 수식 키 없이, 고른 노드가 md 파일일 때만).
- **검사는 두 번:** 대화상자의 검사 함수와, 답을 받은 뒤 뷰모델에서 한 번 더(`ResolveTargetPath`). 뷰모델이 파일을 만드는 경계라 대화상자만
  믿지 않는다. 이미 있는 이름인지는 `IFileOperations.Exists`로 본다 — 이름 바꾸기에서 자기 자신(대소문자만 다른 경로)은 "이미 있음"이 아니다.
  `Exists`는 입력할 때마다 부르지 않고 확인을 누를 때만 부른다 — UI 스레드에서 도는 조회라 끊긴 네트워크 폴더에서 글자마다 창이 멈춘다
  (리뷰 2026-11-24). 이유가 있으면 창을 닫지 않고 입력란 아래에 보여 준다.
- **새 문서:** `CreateEmptyFile` → 폴더 노드 `ReloadChildrenAsync` → `OpenInTabAsync(isPreview: false, syncTree: true)` → `BeginEditActive`.
  빈 파일은 0바이트다(BOM 없음) — 저장할 때의 인코딩은 §7의 읽기 규칙(UTF-8)이 정한다.
- **이름 바꾸기:** 저장하지 않은 변경이 있는 탭이면 알리고 그만둔다. `Rename` 뒤 `FollowRenamedFileAsync` — 열린 탭은
  `DocumentTabViewModel.Rename(새 경로)`로 경로만 바꾼다(탭을 닫았다 열지 않는다 — 탭 순서·고정 상태 유지). 활성 탭이었으면
  `Document.ShowTabAsync`로 다시 보여 주고(제목·경로·감시가 새 경로를 따른다), 그 뒤에 부모 노드를 다시 읽고 `SelectFileInTreeAsync(새 경로)`.
  - **`FilePath` setter를 쓰지 않는 이유 (리뷰 2026-11-24 HIGH):** setter는 다른 파일로 바뀌는 경우(미리보기 탭)를 위한 것이라 `Format`·
    `HasDecodingErrors`·`KnownMetadata`·`ConflictMetadata`를 지운다. 편집을 시작했지만 아직 고치지 않은 탭(`IsDirty`가 아니라 막히지 않는다)은
    파일을 다시 읽지 않으므로 지운 값을 되찾지 못해, 그 뒤 저장이 UTF-8 + CRLF로 나가고(원래 CP949·LF였어도), 읽지 못한 글자가 있는 파일의
    저장 차단이 풀리고, 바깥 변경 덮어쓰기 확인이 건너뛰어졌다. 보기 모드 탭도 큰 파일 확인이 다시 떴다. `Rename`은 같은 파일이므로 모두 둔다.
  - **순서:** 탭을 먼저 다시 보여 주고 트리를 읽는다 — 바깥 변경 감시가 옛 이름을 보고 있는 시간을 줄인다.
- **삭제:** `UsesRecycleBin`으로 문구와 방식을 정한다 → `Confirm` → `Delete` → 탭이 있으면 `RemoveTabAsync`(저장 확인 없이 닫기 — `CloseTabAsync`에서
  떼어 낸 뒷부분) → 부모 노드 다시 읽기 → 고른 노드였고 남은 탭이 없으면 부모 폴더를 고른다.
  - 지우려는 파일이 이미 없으면(`FileNotFoundException`·`DirectoryNotFoundException`) 실패로 알리지 않고 탭·트리 정리로 넘어간다 —
    휴지통 방식은 예외를 던지고 `File.Delete`는 조용히 넘어가 결과가 갈리던 것을 맞췄다.
  - **휴지통:** `Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin,
    UICancelOption.ThrowException)`. .NET에서 휴지통으로 보내는 API는 이것뿐이다(셸의 파일 작업을 부른다). `Microsoft.VisualBasic`은 .NET 공유
    프레임워크에 들어 있어 **새 패키지가 아니다**(배포 폴더에 이미 `Microsoft.VisualBasic.Core.dll`이 있다). 셸 오류 창에서 취소하면 오는
    `OperationCanceledException`은 `IOException`으로 바꾼다.
  - **휴지통 유무:** 경로 루트의 `DriveInfo.DriveType == Fixed`일 때만 `true`. UNC 경로는 `DriveInfo`를 만들 수 없어 예외 → `false`.
    네트워크·이동식 드라이브는 `false` → 영구 삭제(`File.Delete`)임을 알리고 묻는다.
- **실패 처리:** `IOException`·`UnauthorizedAccessException`·`NotSupportedException`·`ArgumentException`을 잡아 경고 로그와
  "작업하지 못함" 대화상자로 알린다. 그 뒤 단계(탭·트리 갱신)는 하지 않는다. 로그에는 예외의 종류 이름만 남긴다 — 이 예외들의 메시지에는
  파일 경로가 들어 있다(§13). 그 밖의 예외는 명령 공통의 "예상하지 못한 오류" 경로로 간다.
- **트리 갱신:** 펼쳐 둔 폴더는 F-18 감시가 다시 읽지만(0.5초 뒤) 기다리지 않고 바로 부모 노드를 다시 읽는다 — 만든 파일을 곧바로 골라야 하고,
  감시가 안 되는 위치도 있다.
- **상수:** `MaxFileNameLength` = 255(§12).
- **테스트:** `FileNameRulesTests`(36 — 다듬기, 확장자 붙이기, 금지 문자, 장치 이름과 비슷하지만 되는 이름, 길이 경계. 구현 전 실패 확인),
  `FileOperationsTests`(8 — 임시 폴더에서 만들기·덮지 않음·이름 바꾸기·대소문자만 바꾸기·영구 삭제·UNC 판단. **휴지통으로 보내기는 돌리지
  않는다** — 사용자의 휴지통에 파일을 남긴다), `MainViewModelFilesTests`(23 — 명령 가능 여부, 권하는 이름, 검사 함수, 만들기·열기·편집,
  탭이 따라오는 이름 바꾸기, 편집 중인 탭의 형식 유지, 저장 안 한 변경, 확인·취소, 휴지통 없는 위치, 이미 없는 파일, 실패 시 탭 유지).
  뷰모델 테스트 21개는 구현을 먼저 쓰고 붙였다(실패 실행을 먼저 보지 못했다). 리뷰로 더한 2개(편집 중인 탭의 형식 유지, 이미 없는 파일)는
  고치기 전에 실패를 확인했다. `TextInputDialog`와 트리의 키·메뉴는 단위 테스트로 볼 수 없어 실행 확인으로 본다. E2E는 만들지 않았다.
- **확인하지 못한 것:** 실제 앱에서의 입력 창·메뉴·키, 실제 휴지통으로 보내기, 네트워크·이동식 드라이브에서의 문구와 영구 삭제.
- **코드 리뷰(code-reviewer, 2026-11-24):** CRITICAL 없음. HIGH 1건(위 `FilePath` setter)과 MEDIUM 4건(큰 파일 확인 다시 뜸, 이름 바꾸기 순서,
  글자마다 파일 시스템 조회, 50줄 넘는 함수), LOW 2건(로그의 경로, 이미 없는 파일)을 반영했다. **고치지 않고 남긴 것:**
  - 휴지통을 끈 고정 디스크·휴지통 용량을 넘는 파일·고정 디스크의 연결 폴더(junction) 너머 네트워크 위치에서는 "휴지통으로 보낼까요?"라고
    묻고도 Windows가 바로 지울 수 있다(리뷰의 추정 — 실행해 확인하지 않았다). 휴지통 설정을 읽는 방법은 넣지 않았다.
  - 셸이 띄우는 오류 창은 소유 창이 없어 앱 창 뒤에 뜰 수 있고, 떠 있는 동안 앱이 멈춘다(추정).
  - `SecurityException`·셸의 `Win32Exception`은 따로 잡지 않는다 — "예상하지 못한 오류" 창으로 간다(자료를 잃지는 않는다).
  - 장치 이름 목록에 위 첨자 숫자(`COM¹` 등)와 `CONIN$`·`CONOUT$`는 없다. 전체 경로 길이는 따로 보지 않고 실패로 알린다.

### 17.19 편집기 서식·바꾸기 (01 F-28, 2026-11-24)

- **구성:**
  - `Core/Services/MarkdownFormatter` — 서식 로직(순수 함수). `Apply(text, selectionStart, selectionLength, MarkdownFormat)` →
    `TextEdit(Start, Length, Text, SelectionStart, SelectionLength)`: "문서의 이 범위를 이 글로 바꾸고, 그 뒤 이렇게 선택하라". 편집기 부품을 모른다.
    `GetHeadingLevel(lineText)`는 도구 모음의 제목 단계 표시에 쓴다.
  - **인라인 코드 (2026-11-26, 같은 날 두 번 바뀜):** `MarkdownFormat.Code`는 `MarkdownFormatter.Code.cs`의 `ToggleCode`가 맡고, 늘 `ToggleInline`이다.
    코드 버튼이 여러 줄·빈 줄에서 코드 블록을 넣던 것(같은 날 오전)은 걷어냈다 — 코드 블록은 §17.29의 메뉴가 맡는다(`Apply`의 `newLine` 인수도 뺐다).
    `SpansLines(text, selectionStart, selectionLength)`: 끝의 공백·줄 끝을 뺀 선택에 `\n`이 있는지. 참이면 `Apply`는 아무것도 바꾸지 않는 `TextEdit`를 돌려주고,
    창(`ApplyFormat`)은 그 전에 `UiText.CodeNeedsOneLine`을 상태 줄에 띄우고 돌아간다.
    테스트: `MarkdownFormatterTests`의 `Code_WrapsOrUnwraps`·`Code_IsAlwaysInline`·`Code_MultiLineSelection_ChangesNothing`·`SpansLines_*`.
  - `Core/Models/MarkdownFormat`(enum — Bold, Italic, Strikethrough, Code, Link, Paragraph, Heading1~6, BulletList, NumberedList, TaskList, Quote),
    `Core/Models/TextEdit`(record).
  - `Core/Services/TextSearch` — 찾기·바꾸기 로직(순수 함수). `FindNext`·`FindPrevious`(끝에서 처음으로 돌아감), `FindAll`(겹치지 않게 전부),
    `Count`, `IsMatch`(선택한 곳이 찾을 말인지). 비교는 `Ordinal` / `OrdinalIgnoreCase` — 문화권 규칙을 쓰지 않는다.
    App에서는 WPF의 `System.Windows.Controls.TextSearch`와 이름이 겹쳐 `using` 별칭으로 가리킨다.
  - App `MainWindow.Formatting.cs` — 편집기 키 처리(`OnEditorPreviewKeyDown`), 도구 모음 버튼, 제목 단계 드롭다운, `TextEdit` 적용.
    `MainWindow.Replace.cs` — 찾기·바꾸기 줄.
- **키 처리:** `Editor.PreviewKeyDown`(터널링)에서 가로채 `Handled`로 끝낸다 — 창의 `KeyBinding`(`Ctrl+B` 탐색 패널, `Ctrl+F` 문서 안 찾기)과
  AvalonEdit의 기본 키(`Ctrl+I` 들여쓰기 맞춤)보다 먼저 온다. 편집기에 포커스가 없으면 이 처리기는 불리지 않으므로 창 단축키는 그대로다.
  `Alt`가 눌린 조합은 `Key.System`으로, 한글 입력 중에는 `Key.ImeProcessed`로 올 수 있어 `SystemKey`·`ImeProcessedKey`에서 실제 키를 꺼낸다.
  다만 찾기 줄의 키(`Esc`·`F3`)는 `ImeProcessed`일 때 받지 않는다 — 조합을 취소하려던 `Esc`가 찾기 줄을 닫지 않게.
  편집기의 `F3`은 찾기 줄이 닫혀 있으면 줄을 연다(그대로 두면 창의 "문서 안 찾기" 명령으로 간다).
- **AvalonEdit 기본 키 (6.3.1.120, 2026-11-24 DLL에서 읽어 확인):** `Ctrl+I` IndentSelection, `Ctrl+D` DeleteLine, `Insert` 겹쳐 쓰기,
  찾기 패널의 `F3`·`Shift+F3`·`Esc`. 그 밖의 명령(대소문자 바꾸기 등)에는 키가 없다. 계획한 키 가운데 겹치는 것은 `Ctrl+I` 하나다.
- **적용:** `Document.BeginUpdate()` ~ `EndUpdate()` 안에서 `Document.Replace(Start, Length, Text)` 한 번 → 실행 취소 한 단계. 그 뒤 `Editor.Select`.
  모두 바꾸기는 `FindAll`의 목록을 `BeginUpdate` 한 번 안에서 **뒤에서부터** 하나씩 바꾼다 — 실행 취소는 한 단계이고, 앞쪽 위치가 밀리지 않으며,
  문서를 통째로 갈아 끼우지 않아 커서·스크롤이 남는다(리뷰 2026-11-24). `ITextBuffer.ReplaceText`는 쓰지 않는다 — 실행 취소 기록을 지운다.
  사각형 선택(`RectangleSelection`)일 때는 서식을 적용하지 않는다 — 시작·길이 한 쌍으로 나타낼 수 없다.
- **인라인 서식의 판단:** 선택 양 끝(안쪽 → 바로 바깥 순)에 같은 기호가 이어진 길이로 본다. 굵게·취소선은 2개 이상, 코드는 1개 이상,
  기울임은 `*`이 1개 또는 3개일 때(2개는 굵게다) "이미 적용됨"으로 보고 벗긴다. 선택이 없고 커서가 빈 기호 쌍 사이(`**|**`)면 쌍을 지운다.
- **줄 서식의 판단:** 선택이 걸친 줄 범위(선택 끝이 줄 맨 앞이면 그 줄은 뺀다)를 줄마다 `들여쓰기 + 기호 + 나머지`로 나눈다. 기호는 제목
  `#{1,6} `, 작업 목록 `[-*+] [ ] `, 글머리 `[-*+] `, 번호 `숫자[.)] `, 인용 `> `. 비지 않은 줄이 모두 같은 종류면 벗기고, 아니면 그 종류로 맞춘다.
  CRLF 문서에서 범위의 마지막 `\r`은 뺀다 — 넣으면 바꾼 뒤의 선택이 `\r`과 `\n` 사이에서 끝난다(리뷰 2026-11-24, 테스트로 재현 뒤 수정).
- **찾기·바꾸기 줄:** AvalonEdit `SearchPanel`에는 바꾸기가 없어(공개 멤버 확인) 설치하지 않고 앱의 줄로 대신한다. 상태(찾을 말·바꿀 말·
  대소문자)는 창이 갖는다 — 탭마다 따로 두지 않는다. 지금 가리키는 곳은 편집기의 선택으로 보여 준다.
- **형광펜 강조 (2026-11-24):**
  - **편집기:** App `Services/SearchHighlightRenderer`(AvalonEdit `IBackgroundRenderer`, `KnownLayer.Selection`)가 `TextSearch.FindAll`의 목록 가운데
    화면에 보이는 줄에 걸친 곳만 `BackgroundGeometryBuilder`로 그린다. 색은 테마 토큰 `Find.Highlight`. `RefreshMatches`가 목록·개수·미리보기를
    한꺼번에 맞춘다 — 찾는 말·대소문자·문서(탭)가 바뀔 때와, 글이 바뀐 뒤 한가할 때(`DispatcherPriority.Background`로 한 번에 모아) 부른다.
    글을 고친 직후 한 박자는 목록이 옛 위치라, 문서 밖을 가리키는 곳은 그리지 않는다.
  - **미리보기:** `IViewerHost.SetTextHighlightAsync(term, matchCase)` → `ViewerScriptBuilder.HighlightText` → viewer.js `mdfv.highlightText`.
    **CSS Custom Highlight API**(`CSS.highlights`, `::highlight(mdfv-find)`)로 칠한다 — DOM을 바꾸지 않아 스크롤·선택·Mermaid 그림을 건드리지 않는다.
    WebView2 찾기(`CoreWebView2Find`, §17.11)를 쓰지 않은 이유: 시작할 때마다 첫 결과로 스크롤해 글을 고칠 때마다 미리보기가 튀고, 대소문자 구분을
    보기 모드 찾기와 따로 둘 수 없다. 본문을 바꾸면(`UpdateBody`·`ShowDocument`) 칠한 것이 사라지므로 `WebViewHost`가 말을 기억했다가 다시 보낸다.
    글자 조각(텍스트 노드) 하나 안에서만 찾고, 5,000곳(`FIND_HIGHLIGHT_LIMIT`)까지만 칠한다. `document.createTreeWalker`는 본문이 덮지 못하게
    프로토타입으로 부른다(§6). 인쇄용 CSS에서는 바탕을 투명하게 한다.
  - `MainViewModel.HighlightInPreview`가 뷰어에 넘긴다. 실패는 경고 로그만 남기고 창으로 알리지 않는다(찾는 말은 로그에 쓰지 않는다, §13).
  - **테스트:** `ViewerScriptBuilderTests`(말이 JSON 문자열로 들어가는지, 빈 말은 지우기), `MainViewModelTabsTests`(뷰어로 전달, 실패 시 창 없음),
    `ViewerTemplateTests`(강조 이름이 css·js에서 같은지, 인쇄에서 숨기는지, 색 토큰), `ThemeDictionaryTests`(`Find.Highlight`). 구현 전 컴파일 실패 확인.
  - **확인하지 못한 것:** 실제 화면의 색·모양(밝게·어둡게), 글을 고칠 때 깜빡임, 이 PC의 WebView2가 `CSS.highlights`를 지원하는지
    (없으면 스크립트가 아무것도 하지 않는다 — 편집기 쪽 강조만 보인다).
- **상수:** `MaxHeadingLevel` = 6(§12).
- **테스트:** `MarkdownFormatterTests`, `TextSearchTests` — 모두 121개. 처음 115개는 빈 구현에서 103개 실패를 본 뒤 구현했고, 리뷰로 더한 것
  (CRLF 선택 끝, `FindAll`, 경계)도 실패를 본 뒤 고쳤다. 키 처리·도구 모음·찾기 줄은 단위 테스트로 볼 수 없어 실행 확인으로 본다. E2E는 만들지 않았다.
- **코드 리뷰(code-reviewer, 2026-11-24):** CRITICAL·HIGH 없음. 반영 — CRLF 선택 끝, 사각형 선택, 모두 바꾸기 방식, 조합 중 `Esc`, 탭을 바꾼 뒤의
  찾은 개수, 편집기의 `F3`, 제목 단계 값이 두 곳에 있다는 주석. **고치지 않고 남긴 것:**
  - `Ctrl+Alt`를 `AltGr`로 쓰는 자판에서는 `Ctrl+Alt+숫자`가 글자 입력(`@`·`#` 등)을 막는다(추정 — 그런 자판으로 확인하지 않았다). UI가 한국어뿐이라 두었다.
  - 인라인 서식은 양 끝의 기호 개수만 본다 — 굵은 글 둘이 맞붙은 곳(`**가**|**나**`)이나 기호 쌍 둘에 걸친 선택에서는 엉뚱하게 벗기거나 합친다.
  - 여러 문단에 걸친 굵게·링크는 기호가 줄바꿈을 건너 Markdown이 서식으로 보지 않는다(01 F-28 알려진 한계). → 굵게·기울임·취소선은 2026-12-14에 고쳤다(아래).
  - 줄 서식의 정규식은 코드 블록·가로줄(`- - -`)을 가리지 않는다. 제목 단계 표시도 코드 블록 안의 `# 주석`을 제목으로 본다.
  - 서식·찾기마다 `Document.Text`로 문서 전체 글을 만든다(O(n)). 수 MB까지는 문제없을 것으로 보지만 재지 않았다.
  - 도구 모음 버튼은 Tab으로 닿지 않는다(03 §2.2 — 의도한 것, 키보드는 단축키).
- **확인하지 못한 것:** 실제 앱에서의 키(한글 입력 상태의 `` Ctrl+` ``·`Ctrl+Shift+숫자`·`Ctrl+Alt+숫자`), 도구 모음 모양(밝게·어둡게), 실행 취소 단위.
- **보완 (2026-12-14, 01 F-28·F-33·F-42):**
  - `MarkdownFormatter.Spans.cs` — `ToggleInlineSpans`: 굵게·기울임·취소선의 선택이 여러 줄이면 줄마다 앞 기호(들여쓰기·`>`·`#`·목록·작업 칸, `InlinePrefix` 정규식)와 앞뒤 공백을 뺀 조각으로 나눈다.
    빈 줄·울타리 줄(```` ``` ````·`~~~`)·`|`로 시작하는 표 줄은 건너뛴다. 조각이 하나 이하면 예전 `ToggleInline`. 모든 조각이 이미 감싸였으면 모두 벗기고, 아니면 안 감싼 조각만 감싼다.
    바꾼 범위 전체를 `TextEdit` 하나로 돌려주므로 실행 취소는 한 단계다.
  - `ToggleInline`은 `*`·`**`를 벗길 때 `_`·`__`도 본다(`VariantsOf`). `_`는 바깥에 글자·숫자가 붙어 있으면(`snake_case`) 벗기지 않는다(`IsEmphasisBoundary`).
    `IsApplied`는 `*`·`_` 하나짜리 기호에서 길이 1 또는 3만 기울임으로 본다(`**`가 기울임 둘로 보이지 않게). 코드 기호는 예전처럼 1개 이상.
  - 링크: `TryUnwrapLink` — 커서·선택이 그 줄의 `[글](주소)` 안이면 `글`만 남기고 선택한다. 앞에 `!`가 있는 그림은 벗기지 않는다(새 링크를 넣는다).
  - 코드 블록 판정: `MarkdownCodeBlocks.Contains(text, offset)` — 울타리·들여쓰기 기호가 없으면 바로 거짓, 있으면 `MarkdownRenderer.Parse`(표시와 같은 파이프라인)의
    `CodeBlock`(머리말 제외) 범위로 본다. 닫히지 않은 울타리는 Markdig `Span`이 여는 줄뿐이라 마지막 줄의 끝까지로 넓힌다.
    `ListContinuation`(F-33)과 `ListRenumbering.RenumberList`(F-42)가 코드 블록 안에서는 `null`(보통의 동작)을 돌려준다.
  - 같은 번호 목록: `ListRenumbering.RepeatedNumber` — 같은 목록의 형제(위·아래)가 하나 이상 있고 번호가 모두 같으면 그 번호 표시를 돌려준다.
    `ListContinuation`은 그 번호를 그대로 넣고 아래를 다시 매기지 않는다.
  - 테스트: `MarkdownFormatterTests`(`Bold_SelectionOverLines_WrapsEachLine`·`Italic_UnwrapsUnderscoreButNotInsideWords`·`Bold_UnwrapsDoubleUnderscore`·`Link_InsideLinkUnwraps`),
    `ListContinuationTests`(`OnEnter_InsideCodeBlock_ReturnsNull` 등), `ListRenumberingTests`(`OnEnter_InListNumberedAllTheSame_KeepsTheNumber`·`RenumberList_InsideCodeBlock_ReturnsNull`).

### 17.20 그림 붙여넣기 (01 F-29, 2026-11-25)

- **나눔:** 이름·경로·링크 규칙은 Core `ImageLinks`(순수 함수), 저장과 알림은 `MainViewModel.Images.cs`, 클립보드·끌기·편집기 삽입은
  App `MainWindow.Images.cs`. 서식(§17.19)과 같은 나눔이다.
- **`ImageLinks`:** `IsImageFile(path)`(확장자 7종, 대소문자 무시), `PastedFileName(documentPath, now)`(`문서이름-yyyyMMdd-HHmmss.png`, 현지 시각),
  `UniqueName(fileName, exists)`(`-2`…`-99`, 그래도 없으면 `null`), `RelativePath(documentPath, imagePath)`(문서 폴더 안이면 `/`로 이은 상대 경로, 밖이면 `null`),
  `BuildMarkdown(documentPath, imagePath)`(`![이름](경로)`, 대체 글의 `[`·`]`는 `\`로 막고, 경로에 공백·괄호가 있으면 `<…>`).
- **`IFileOperations` 추가:** `CopyFile(source, target)`(덮지 않음), `WriteFile(path, bytes)`(덮지 않음). 둘 다 대상 폴더가 없으면 만든다.
- **`MainViewModel`:** `ImportPastedImageAsync(pngBytes)`와 `ImportImageFilesAsync(paths)` — 넣을 Markdown 조각들을 돌려준다(없으면 빈 목록).
  편집 중인 탭이 없으면 아무것도 하지 않는다. 파일 작업은 UI 스레드 밖에서 한다(§9). 실패(`IOException`·`UnauthorizedAccessException` 등)는
  로그에 예외 종류만 남기고 `ShowError`로 알린다(§13 — 경로는 로그에 쓰지 않는다). 여러 파일 가운데 일부가 실패하면 거기서 멈추고 그때까지 저장한 것만 돌려준다.
- **창:** 편집기의 `PreviewKeyDown`에서 `Ctrl+V`·`Shift+Insert`를 먼저 본다 — 편집기 부품의 붙이기는 글자가 없으면 실행되지 않아 붙이기 처리기로는
  그림을 받을 수 없다. 클립보드에 글자가 있으면 손대지 않는다. 그림 파일 목록이면 `ImportImageFilesAsync`, 그림이면 `PngBitmapEncoder`로 바꿔
  `ImportPastedImageAsync`. 받은 조각은 문서의 줄 끝 문자로 빈 줄을 사이에 두고 이어, 선택 자리에 실행 취소 한 단계로 넣는다.
  끌어다 놓기는 `OnPreviewDrop`에서 편집기 위인지와 그림 파일이 있는지를 먼저 보고, 놓은 점의 문서 위치(`GetPositionFromPoint`)에 넣는다.
- **리뷰 반영(code-reviewer, 2026-11-25 — CRITICAL·HIGH 없음):** ① 경로의 `%`·`#`을 `%25`·`%23`으로 바꾼다 — 그대로 두면 주소로 읽힐 때
  인코딩 표시·앵커로 풀려 그림을 찾지 못한다(한글·공백은 그대로 둔다). 만든 글을 Markdig로 다시 읽어 주소가 통째로 잡히는지 테스트한다.
  ② 넣을 자리는 저장하기 전에 `TextAnchor`로 잡아 둔다 — 저장하는 사이 글을 고쳐도 제자리에 들어가고, 그 자리가 지워졌으면 지금 커서에 넣는다.
  ③ 저장하는 동안의 붙이기·놓기는 받지 않는다(키를 누르고 있으면 같은 이름으로 두 번 저장하려다 하나가 실패했다).
  ④ 클립보드에 `PNG` 형식이 있으면 그 바이트를 그대로 쓴다(`Clipboard.GetImage`는 투명한 부분을 검게 만들 수 있다).
  **남긴 것:** 편집기에 우클릭 메뉴가 없어 붙이기는 키로만 한다. 편집기에 md 파일과 그림을 함께 놓으면 그림만 넣고 md는 열지 않는다(01 F-29).
  줄 번호 칸이나 글 아래 빈 곳에 놓으면 문서 끝에 들어간다. PNG로 바꾸는 일은 UI 스레드에서 한다(아주 큰 그림에서 잠깐 멈출 수 있다).
- **테스트:** `ImageLinksTests`(이름·경로·링크), `MainViewModelImagesTests`(저장 위치, 겹친 이름, 문서 폴더 안의 파일, 그림 아닌 항목, 실패 알림, 편집 중이 아닐 때).
  클립보드와 끌기는 단위 테스트로 보지 못한다 — 실행 확인 대상이다.

### 17.21 빠른 열기·폴더 안 내용 검색 (01 F-30·F-31, 2026-11-26)

새 패키지 없음.

- **파일 모으기 — `IMarkdownFileFinder`(Core `MarkdownFileFinder`):** 범위 폴더 아래의 md 파일 경로를 `IAsyncEnumerable<string>`으로 낸다.
  폴더를 너비 우선으로 훑고, 폴더 하나는 트리와 같은 규칙(`FileSystemEnumerable`, 숨김·시스템 제외, md 확장자는 `MarkdownPath`)으로 읽는다.
  재분석 지점(정션·심볼릭 링크) 폴더는 들어가지 않는다 — 자기 조상을 가리키는 정션에서 끝나지 않는다. 읽지 못한 폴더는 건너뛴다.
  UI 스레드 밖에서 돌고 취소 토큰을 폴더마다 확인한다. 파일 수 상한(`QuickOpenMaxFiles` 20,000)은 쓰는 쪽이 센다.
  이름이 `node_modules`·`.git`·`.svn`·`.hg`인 폴더는 들어가지 않는다(숨김 속성이 없어도 — 수만 폴더가 들어 있고 찾는 문서는 없다).
  점으로 시작하는 폴더를 통째로 빼지는 않는다(`.github`·`.claude`에는 문서가 있다). 훑은 폴더가 `SearchMaxFolders`(50,000)에 닿으면
  `onFolderLimitReached`를 한 번 부르고 멈춘다 — md가 거의 없는 큰 폴더에서 파일 수 상한에 닿지 못한 채 끝없이 훑지 않게.
- **거르기 — `QuickOpenMatcher`(Core, 순수 함수):** 01 F-30의 규칙대로 점수를 매긴다. 상대 경로를 한 번 만들어 두고 치는 대로 다시 거른다
  (2만 개에서도 문자열 비교뿐이라 UI 스레드에서 한다). 맞는 것을 모두 정렬하지 않고 보여 줄 수(`QuickOpenMaxShown`)만큼만 더미로 쥐어 고른다 —
  순서는 모두 정렬한 것과 같다(같으면 들어온 차례). 2026-12-09, 성능: 2만 개에서 입력 한 번에 10~13ms → 0.5~0.8ms(옛 구현과 9천 번 비교해 같음).
- **`QuickOpenViewModel`:** 열기(범위 폴더를 받아 모으기 시작)·닫기(모으기 취소)·입력·고른 줄 이동·고르기. 고르면 `MainViewModel`이
  `NavigateToFileAsync`(고정 탭)로 연다. 모은 파일은 창을 닫으면 버린다 — 다음에 열 때 다시 모은다(그사이 파일이 바뀔 수 있고, 캐시 무효화를 두지 않는다).
- **내용 검색 — `IFolderSearch`(Core `FolderSearch`):** `IMarkdownFileFinder`로 파일을 모아 `ITextFileCodec`으로 읽고(`SearchParallelFiles`개까지 함께 읽되 결과는 파일 순서대로 낸다 — 2026-12-09, 성능. 전체 상한의 남은 몫이 파일 하나의 상한보다 적으면 앞 파일이 끝날 때까지 새 파일을 시작하지 않아 상한 처리는 하나씩 읽을 때와 같다. 인코딩 판별은
  문서 열기와 같다) `TextSearch.FindAll`(F-28의 것, 상한 인수 `maxCount` 추가)로 찾는다. 결과는 파일 단위(`FolderSearchFileResult` — 경로,
  찾은 곳들, 전체 줄 수)를 담은 `FolderSearchUpdate`(+ 그때까지 건너뛴 파일 수, 일부만 모았는지)로 `IAsyncEnumerable`에 내고, 끝에 파일 없는
  소식을 한 번 더 낸다. 찾은 곳 하나가 결과 한 줄이다(한 줄에 두 번 나오면 두 줄 — "n곳"과 줄 수가 같다). 파일 하나를 읽고 찾는 일은
  `Task.Run`으로 UI 스레드 밖에서 한다. 파일 크기는 생성자의 `readLength`(기본 `FileInfo.Length`)로 읽는다. `LargeFileWarningBytes`(5MB)를 넘는 파일과 읽기 실패는 건너뛰고 수를 센다. 한 파일 200곳(`SearchMaxMatchesPerFile`),
  전체 2,000곳(`SearchMaxMatches`)에서 멈춘다. 찾은 줄의 미리보기는 찾은 곳 앞 30자부터 최대 160자다.
- **`SearchViewModel`:** 검색어·대소문자 구분·범위·요약·결과. 결과는 파일 줄(`SearchFileRowViewModel`)과 찾은 줄(`SearchLineRowViewModel`)을
  한 목록(`Rows`)에 편 것이고, 파일 줄을 접으면 그 줄들을 목록에서 뺀다. 새 검색은 앞 검색을 취소하고 결과를 비운 뒤 시작한다 —
  늦게 도착한 앞 검색의 결과는 세대 확인으로 버린다. `Esc`(`StopCommand`)는 찾은 만큼 남기고 요약에 "그만둠"을 붙인다.
  줄을 열 때는 그 결과를 낸 검색의 말·대소문자 구분을 쓴다(그 뒤 입력란을 바꿨어도). `MainServices.FolderSearch`로 주입한다.
  줄을 고르면 `MainViewModel`이 미리보기 탭으로 열고(`NavigateToFileAsync(isPreview: true)`), `IViewerHost.ScrollToRatioAsync`(줄 번호 ÷ 전체 줄 수)와
  `SetTextHighlightAsync`(F-28의 CSS Custom Highlight)를 부른다. 뷰어는 칠할 말을 기억했다가 문서가 바뀌어도 다시 칠하므로,
  `MainViewModel`이 칠해 둔 문서 경로(`_searchHighlightPath`)를 기억했다가 다른 문서가 보이거나(`Document.FilePath` 변경) 새 검색을 시작하면
  지운다. 검색으로 칠한 적이 없으면 건드리지 않는다(편집기 찾기의 칠을 지우지 않는다). 문서를 열지 못했으면 칠하지 않는다.
- **탐색 패널 화면 전환:** `MainViewModel.IsSearchViewActive`. 검색을 열면 `IsNavigationPanelVisible`도 켠다.
  전환 칸은 `Checked`로 받는다(`Click`은 UI 자동화·화면 낭독기의 선택에서 오지 않는다).
- **범위 — `MainViewModel.SearchScopeFolder`:** 빠른 열기와 내용 검색이 함께 쓴다. 트리 선택이 바뀔 때(`OnTreeSelectionChanged`) 정한다:
  사용자가 폴더 노드를 골랐거나(코드로 고른 것이 아님), 새 폴더가 지금 범위 밖이거나, 범위가 아직 없으면 새 폴더가 범위가 된다.
  범위 안의 문서를 연 것이면(사용자가 트리에서 파일을 누른 것 포함) 그대로 둔다. 아래 "범위 유지"는 이 규칙의 한 경우다.
- **범위 유지:** 검색 결과를 열면 트리 선택이 그 파일의 폴더로 옮겨 가 주소 표시줄이 바뀌지만, 그 때문에 검색 범위(`Search.ScopeFolder`)를
  바꾸지는 않는다 — 하위 폴더의 결과 하나를 열었다고 다음 검색이 그 폴더로 좁아지지 않게. 사용자가 트리·주소 표시줄로 폴더를 옮기면 바뀐다.
  빠른 열기도 같은 범위를 쓴다.
- **칠의 주인:** 편집기 찾기(F-28)가 미리보기를 칠하면(`HighlightInPreview`) 검색은 그 칠을 자기 것으로 보지 않는다 — 나중에 지우지 않는다.
- **결과 줄의 `Enter`:** 키보드 포커스가 있는 줄을 연다(없으면 고른 줄).
- 검색어와 결과 줄 내용은 문서 내용이므로 로그에 쓰지 않는다(§13).

### 17.22 뒤로·앞으로 (01 F-32, 2026-11-26)

- **`NavigationHistory`(Core, 순수 클래스):** 경로 목록과 현재 위치. `Visit(path)`(연달아 같은 경로면 무시, 현재 뒤의 항목을 버리고 덧붙임,
  `NavigationHistoryCapacity` 100개를 넘으면 앞에서 버림), `TryGoBack`·`TryGoForward`(현재 위치를 옮기고 경로를 돌려줌), `Remove(path)`(없어진 파일).
- **기록 시점:** `DocumentViewModel.FilePath`가 바뀔 때(문서가 실제로 보였을 때) `MainViewModel`이 `Visit`한다. 뒤로·앞으로로 간 것은 기록하지 않는다
  (가는 동안 켜 두는 표시로 가린다). 이름 바꾸기(F-27)로 경로가 바뀌면 새 경로가 방문으로 기록된다 — 옛 경로는 없어진 파일로 건너뛴다.
- **기록 위치:** 가려던 문서의 탭이 실제로 활성이 된 뒤에만 위치를 옮긴다(읽지 못해 오류를 보여 주는 탭도 간 것으로 친다).
  탭이 바뀌지 않았으면(저장하지 않은 변경에서 취소 등) 위치를 그대로 둔다 — 버튼 상태가 보이는 탭과 어긋나지 않게.
- **가기:** 탭이 있으면 `ActivateTabAsync`, 없으면 `NavigateToFileAsync(isPreview: true)`. 파일이 없으면(`MainServices.FileExists`) 그 항목을 지우고 다음으로 간다.
- 마우스 XButton1·XButton2는 창의 `PreviewMouseDown`에서 받는다(툴바·탐색 패널·편집기 위).
- **문서 영역 위의 마우스 버튼:** 문서 영역(WebView2)은 다른 프로세스의 창이라 마우스 입력이 앱 창으로 오지 않는다. 웹 메시지는 꺼 두었으므로(§6.4)
  새 통로를 열지 않고 링크와 같은 길을 쓴다 — `viewer.js`가 `mouseup`(button 3·4)에서 `AppConstants.ViewerHistoryBackUrl`·`ViewerHistoryForwardUrl`
  (`https://appassets.example/history/…`)로 가려 하고, `WebViewHost`가 모든 탐색을 막아 `LinkActivated`로 넘기면 `MainViewModel.HandleLinkAsync`가
  이 두 주소를 먼저 알아보고 뒤로·앞으로를 실행한다. 문서 안의 링크가 이 주소를 가리켜도 같은 일이 일어난다(해가 없다 — 본 문서 사이의 이동뿐이다).

### 17.23 `Enter`로 목록 이어 쓰기 (01 F-33, 2026-11-26)

- **`ListContinuation.OnEnter(text, caretOffset, newLine)`(Core, 순수 함수):** 커서가 있는 줄을 보고 `TextEdit`(F-28의 것)를 돌려준다.
  목록·인용 줄이 아니거나 커서가 기호보다 앞이면 `null`(편집기의 보통 `Enter`). 줄 끝 문자는 문서가 쓰는 것(`\r\n`·`\n`)을 받는다.
- 편집기의 `PreviewKeyDown`(F-28이 쓰는 처리기)에서 `Enter`(수정 키 없음, 선택 없음, `Key.ImeProcessed` 아님)일 때 부르고,
  결과가 있으면 `ApplyTextEdit`(실행 취소 한 단계)로 적용한다.

### 17.24 최근 문서·최근 폴더 (01 F-34, 2026-11-26)

새 패키지 없음.

- **`RecentList`(Core, 순수 클래스):** 경로 목록과 상한. `Touch(path)`(맨 앞으로 옮기거나 넣고, 넘치면 뒤에서 버림), `Remove`, `Clear`, `Paths`, `Changed`.
  같은 경로는 대소문자를 가리지 않고 한 번만 둔다. `MainServices.RecentDocuments`(20, `RecentDocumentsCapacity`)·`RecentFolders`(10, `RecentFoldersCapacity`)로 주입한다.
- **기록 시점:** 문서는 `DocumentViewModel.FilePath`가 바뀔 때(뒤로·앞으로로 간 것 포함). 폴더는 `NavigateToFolderAsync`가 폴더를 찾았을 때 —
  폴더 열기 창·주소 표시줄·시작 인수·끌어다 놓기·최근 폴더 메뉴가 모두 이 길로 온다. 트리 클릭과 지난 세션 되살리기는 이 길이 아니라 기록하지 않는다.
- **빠른 열기:** `QuickOpenViewModel.Open(root, recentPaths, currentPath)`. 모으기를 시작할 때 최근 문서의 존재를 UI 스레드 밖에서 확인하고
  (폴더 훑기와 함께 진행한다 — 끊긴 네트워크 경로의 확인을 기다리느라 범위 폴더의 파일이 늦게 나오지 않게)
  (`fileExists`, 끊긴 네트워크 경로에서 멈추지 않게) `QuickOpenItem.CreateRecent`로 만든다(`IsRecent`, 범위 밖이면 폴더 자리에 전체 폴더 경로).
  `QuickOpenMatcher.Match(items, recent, query, maxItems)` — 입력이 비면 최근(`QuickOpenRecentShown` 10개까지) + 나머지 경로순, 입력이 있으면
  둘을 합쳐(같은 파일은 최근 쪽 하나만) 기존 규칙으로 거른다.
- **최근 폴더 메뉴:** 창이 열 때마다 `RecentFolders.Paths`로 만든다(트리 우클릭 메뉴와 같은 방식). 항목은 `OpenRecentFolderCommand`,
  맨 아래는 `ClearRecentCommand`. 없어진 폴더(`MainServices.DirectoryExists`, UI 스레드 밖)는 알리고 목록에서 뺀다.
- **저장:** `AppSettings.Recent`(`RecentSettings { Documents, Folders }`). 창을 닫을 때 다른 설정과 함께 저장한다 — 문서를 열 때마다 쓰면
  설정 파일을 너무 자주 쓴다. 읽을 때 빈 경로는 버리고 상한을 넘는 뒤쪽은 자른다. 경로는 사용자 폴더 구조이므로 로그에 쓰지 않는다(§13).
  설정 파일에는 경로가 남는다(마지막 폴더·즐겨찾기·열린 탭과 같은 종류) — 지우려면 최근 폴더 메뉴의 "최근 기록 지우기"를 쓴다.
- **여러 창:** 닫을 때 설정 파일을 다시 읽어 그사이 다른 창이 남긴 기록을 이 창의 것 뒤에 잇는다(`RecentList.MergedWith`, 중복 제거·상한).
  이 창에서 "최근 기록 지우기"를 했으면(`WasCleared`) 잇지 않는다 — 지운 것이 되살아나지 않게. 아직 열려 있는 다른 창이 나중에 닫히며
  자기 기록을 다시 쓰는 것은 막지 않는다.
- **범위 안 판정 — `PathScope.IsInside`:** 찾는 범위(§17.21)와 최근 문서의 "범위 밖" 표시가 같은 함수를 쓴다.

### 17.25 검색 결과의 줄로 이동 (01 F-35, 2026-11-26)

- **줄 번호 심기:** `MarkdownRenderer.RenderBody(markdown, withSourceLines: true)`·`RenderHighlightedBody(…, withSourceLines: true)`가
  파싱한 뒤 블록(문단·제목·코드 블록·목록 항목·인용·표 줄·가로줄)에 `data-line="줄 번호(1부터)"` 속성을 단다(Markdig `Block.Line`,
  front matter를 포함한 파일 기준 줄). 문서 표시 경로(`DocumentViewModel`의 보기·미리보기·구문 색상)만 켠다 — 도움말·릴리즈 노트 창은 쓰지 않는다.
  두 함수가 같은 값을 써야 "색을 입힌 본문이 화면의 본문과 같은가" 비교(§17.13)가 맞는다.
- **이동 — `IViewerHost.ScrollToLineAsync(line, fallbackRatio)`:** `ViewerScriptBuilder.ScrollToLine` → `window.mdfv.scrollToLine(line, ratio)`.
  본문의 `[data-line]` 요소 중 줄 번호가 `line` 이하이면서 가장 큰 요소를 `scrollIntoView({ block: 'center' })`로 보여 준다
  (문서 순서대로 커진다고 가정하지 않는다 — 각주는 정의가 어디 있든 문서 끝에 그려진다). 그런 요소가 없으면
  `ratio`로 스크롤한다(F-31의 방식). 문서 안 원시 HTML이 `data-line`을 달고 있어도 스크롤 위치가 어긋날 뿐이다.
- `MainViewModel.OpenSearchChoiceAsync`가 `ScrollToRatioAsync` 대신 부른다.
- **내보내기:** `viewer.js`의 `exportHtml()`이 복사본에서 `data-line`을 지운다.

### 17.26 편집기 → 미리보기 줄 단위 스크롤 동기화 (01 F-36, 2026-11-26)

- **편집기 쪽 — `MainWindow.ReadScrollSyncPosition`:** `TextView.GetDocumentLineByVisualTop(VerticalOffset)`으로 맨 위에 걸린 원본 줄을 얻고,
  그 줄의 위·아래 경계(`GetVisualTopByDocumentLine`) 사이에서 지나간 정도를 소수로 더한다 — 자동 줄 바꿈으로 화면 여러 줄이 된 한 줄 안에서도
  값이 이어진다. 줄 수와 세로 비율(0~1)도 함께 보낸다. 스크롤이 몰려도 진행 중이면 마지막 값만 한 번 더 보내는 방식(`DrainScrollSyncAsync`)은 그대로다.
- **전달:** `DocumentViewModel.SyncPreviewScrollAsync(line, totalLines, ratio)` → `IViewerHost.SyncScrollAsync` →
  `ViewerScriptBuilder.SyncToLine` → `window.mdfv.syncToLine(line, totalLines, ratio)`. 뷰어 스크립트를 읽지 못했으면 같은 스크립트 안에서 비율로 맞춘다.
  `IViewerHost.ScrollToRatioAsync`는 없앴다(쓰는 곳이 이것뿐이었다).
- **뷰어 쪽 — `viewer.js` `syncToLine`:** `ratio`가 0·1이면 맨 위·맨 아래로 간다. 아니면 `[data-line]` 블록(§17.25) 중 줄 번호가 `line` 이하인
  가장 큰 것(앞 블록)과 `line`보다 큰 가장 작은 것(뒤 블록)을 찾아, 두 블록의 세로 위치를 줄 번호 비례로 나눈 곳을 `window.scrollTo`로 맨 위에 둔다.
  앞 블록이 없으면 문서 처음(1번 줄, 위치 0)부터, 뒤 블록이 없으면 문서 끝(`totalLines + 1`번 줄, `scrollHeight`)까지를 나눈다.
  `.footnotes` 안의 블록은 세지 않는다(문서 끝에 그려져 줄 번호 순서가 뒤집힌다). 블록이 하나도 없으면 비율로 스크롤한다.
  블록 목록(줄 번호 순으로 정렬, 각주를 뺀 것과 모두)은 본문이 바뀔 때만 다시 모으고 이분 탐색한다 — 스크롤할 때마다 모든 블록을 훑던 것을 바꿨다
  (2026-12-09, 성능: 블록 2만 개 문서에서 한 번에 5.4ms → 0.6ms, Chromium에서 옛 방식과 1,200번 비교해 결과가 같음). 버리는 때는 `renderDiagrams`(본문을 넣은 직후)와
  `MutationObserver`(다이어그램이 코드 블록을 바꾸는 등 그 밖의 DOM 변경)다. `scrollToLine`(§17.25)도 같은 목록을 쓴다.
- **편집 미리보기 부분 갱신 — `viewer.js` `updateBody` (2026-12-09, 성능):** `ViewerScriptBuilder.UpdateBody`는 `window.mdfv.updateBody(html)`을 부르고,
  뷰어 스크립트가 없을 때만 `innerHTML`로 통째로 넣는다(본문 리터럴은 스크립트에 한 번만). `updateBody`는 새 본문을 `<template>`에 풀고 본문 바로 아래 노드를
  앞·뒤에서부터 견주어(열쇠: `outerHTML`에서 `data-line`을 뺀 것, 넣을 때 기억) 같은 것은 남기고 가운데만 바꾼다. 남긴 블록은 줄 번호(`data-line`)만
  새 것으로 고친다 — 줄 번호를 단 곳의 수가 다르면(이 파일이 안을 바꾼 블록) 새 것으로 바꾸고, 줄 번호를 단 곳이 없으면(다이어그램으로 바꾼 코드 블록) 그대로 둔다.
  다이어그램은 원래 코드 블록의 열쇠를 이어받고 그린 테마를 기억해, 테마가 같으면 `renderDiagrams`가 다시 그리지 않는다.
  결과 DOM은 통째로 넣은 것과 같다(Chromium에서 무작위 편집 600번 비교, 노드 89% 재사용). 블록 3천 개 문서에서 한 번 고칠 때 42ms → 18ms.
- 검색 결과 이동(§17.25 `scrollToLine`)과 다른 함수로 둔 까닭: 그쪽은 "그 줄이 든 블록을 가운데에"이고 이쪽은 "그 줄을 맨 위에, 블록 사이도 이어서"다.

### 17.27 목차가 읽는 곳을 따라가기 (01 F-37, 2026-11-26)

- **알리는 길:** 웹 메시지는 꺼져 있다(§6). 뷰어가 스크롤할 때마다 탐색 가로채기(§17.22의 마우스 버튼 방식)로 알리면 취소되는 탐색이 초당 여러 번
  생기므로 쓰지 않는다. 대신 **앱이 묻는다** — 목차 패널이 보이는 동안 `DispatcherTimer`(`AppConstants.OutlineFollowIntervalMs` = 250ms)가
  `OutlineViewModel.FollowAsync()`를 부른다. 패널이 숨으면 타이머를 끄고, 최소화한 창에서는 묻지 않는다.
- **물음 — `IViewerHost.GetReadingPositionAsync`:** `ViewerScriptBuilder.ReadingPosition` → `window.mdfv.readingPosition()`이
  `"스크롤 위치\n제목 id"`를 돌려주고 `ViewerReadingPosition.TryParse`가 읽는다(뷰어 스크립트가 없으면 빈 글 → `null`).
  본문의 `h1[id]`~`h6[id]` 중 위쪽 경계가 화면 맨 위에서 80px 이내인 마지막 것이 읽는 절이다. 맨 아래까지 스크롤했으면 마지막 제목이다.
  `DocumentViewModel.GetReadingPositionAsync`는 문서가 보이고 편집 중이 아닐 때만 묻는다.
- **`OutlineViewModel.ActiveHeading`:** 답의 id와 `AnchorId`가 같은 제목. id가 비었으면 `null`, 목차에 없는 id(본문의 원시 HTML 제목)면 앞의 값을 둔다.
  앞선 물음이 끝나지 않았으면 건너뛰고, 묻는 사이 문서가 바뀌었으면(`_request`) 답을 버린다. 뷰어의 실패는 처음 한 번만 로그에 남긴다(간격마다 쌓이지 않게).
- **고른 제목 지키기:** `GoToAsync`가 고른 제목을 `ActiveHeading`으로 두고 기억한다. 그 뒤 첫 답의 스크롤 위치를 적어 두고, 위치가 그대로인 동안에는
  답의 제목을 무시한다(끝의 짧은 절은 제목이 맨 위까지 오지 못해 앞 절이 답으로 온다). 이동 전에 보낸 물음의 답이 이동 뒤에 와서 덮지 않게
  `_choiceVersion`으로 가른다.
- **다시 읽기:** 제목 목록이 바뀔 때(`SetHeadings`) 새 목록에 같은 `AnchorId`가 있으면 표시를 이어 간다 — 저장·새로고침 때 표시가 깜빡이지 않게.
- **표시 — `MainWindow.ShowActiveHeading`:** 목록의 `SelectedItem`을 바꾸고 `ScrollIntoView`한다. 이때 `SelectionChanged`가 그 제목으로 다시
  스크롤시키지 않게 `_isShowingActiveHeading`으로 막는다. 선택으로 표시하므로 따로 색 토큰을 두지 않는다.

### 17.28 표 편집 도우미 (01 F-38, 2026-11-26)

- **Core `Services/TableEditor`** — 편집기 부품을 모르는 순수 함수(§17.19 `MarkdownFormatter`, §17.23 `ListContinuation`과 같은 방식). `TextEdit`를 돌려주고
  창의 `ApplyTextEdit`가 실행 취소 한 단계로 적용한다.
  - `Insert(text, caretOffset, newLine, headers)`: 커서 줄이 비었으면 그 줄을 바꾸고, 아니면 줄 끝에 빈 줄을 두고 넣는다. 앞·뒤 줄이 글이면 빈 줄을 더한다.
    커서가 표 줄이면 이어진 표 줄의 마지막 아래에 넣고, 코드 울타리 안이면 `null`(넣지 않는다).
    제목 글은 창이 `UiText.TableHeaderFormat`("제목 N")으로 `AppConstants.InsertedTableColumns`(3)개 만들어 넘긴다.
  - `OnTab(text, caretOffset, backward, newLine)`: 표 안이 아니면 `null`(편집기의 보통 `Tab`).
- **표 찾기:** 커서 줄에서 위아래로 `|`로 시작하는(들여쓰기 허용) 줄이 이어진 덩어리를 잡고, 그 둘째 줄의 칸이 모두 `:?-+:?` 꼴이어야 표다.
  커서 줄보다 위에서 코드 울타리(``` · `~~~`)가 열린 채면 표로 보지 않는다(백틱 울타리는 같은 줄 뒤쪽에 백틱이 없어야 울타리다). 칸은 이스케이프되지 않은 `|`로 나눈다(`\|`는 칸 안의 글자).
- **지금 칸:** 커서 앞의 `|` 수 − 1(줄을 닫는 `|` 뒤는 마지막 칸으로). 옮겨 갈 칸은 구분 줄을 건너뛰고, 마지막 칸 다음은 새 빈 줄이다.
- **다시 쓰기:** 열 수는 칸이 가장 많은 줄에 맞추고(칸을 버리지 않는다), 열 너비는 가장 긴 칸의 화면 너비(최소 3, 한글·한자·전각은 2칸)다.
  줄마다 `| 칸 | 칸 |` 꼴로, 제목 줄의 들여쓰기를 모든 줄에 쓴다. 줄 끝은 넘겨받은 `newLine`이다. 이미 가지런하면 글은 그대로고 선택만 옮긴다.
- **키 — `MainWindow.Formatting.cs`:** `PreviewKeyDown`에서 `Tab`·`Shift+Tab`을 받아 `TryMoveInTable`(읽기 전용·사각형 선택·여러 줄 선택이면 넘긴다),
  `Ctrl+Shift+T`와 도구 모음 `표` 버튼(`FormatTableButton`)은 `InsertTable`.

### 17.29 코드 블록 언어 고르기 (01 F-39, 2026-11-26)

- **Core `MarkdownFormatter.Code.cs`** (§17.19의 코드 블록과 같은 파일, 순수 함수):
  - `SetCodeLanguage(text, selectionStart, selectionLength, language, newLine)` → `TextEdit`. 선택의 시작이 코드 블록 안이면 여는 울타리의
    "기호 뒤 ~ 줄 끝"을 `language`로 바꾼다. 밖이면 선택이 걸친 줄 전체를 ```` ```language ```` … ```` ``` ````로 감싼다(공백뿐이면 빈 블록).
  - `GetCodeLanguage(text, offset)` → 블록 안이면 여는 울타리 뒤의 첫 낱말(없으면 빈 문자열), 밖이면 `null`. 메뉴의 체크 표시에 쓴다.
  - `FindFence`: 문서 처음부터 줄마다 울타리를 세어 `offset`이 든 줄을 품은 블록의 여는 울타리를 찾는다(울타리 줄 포함, 닫히지 않은 블록은 글 끝까지).
    울타리는 들여쓰기 3칸까지, ``` 또는 `~~~` 3개 이상. 백틱 울타리는 같은 줄 뒤에 백틱이 없어야 하고, 닫는 울타리는 같은 기호로 그 이상 길고 뒤에 글이 없다(CommonMark).
    위에서부터 세는 까닭 — "안인가 밖인가"는 줄 하나로 알 수 없다. `TableEditor`에도 같은 규칙의 판별이 있다(§17.28, 합치지 않았다).
  - `RemoveCodeBlock(text, selectionStart, selectionLength)` → `TextEdit?` (2026-11-26 추가). `FindFence`로 찾은 여는 줄부터 `FindClosingLine`이 찾은 닫는 줄까지를
    본문(닫는 줄 앞의 줄 끝 글자는 뺀다)으로 바꾼다. 닫히지 않은 블록은 여는 줄만 사라진다. 선택은 여는 줄의 길이만큼 당기고 본문 범위 안으로 맞춘다.
    블록 밖이면 `null`. 닫는 줄의 조건(`Closes`)은 `FindFence`와 같이 쓴다. 전에 코드 버튼이 하던 벗기기(줄 모양만 보던 `RemoveSelectedFence`·`RemoveSurroundingFence`)는 지웠다.
- **App `MainWindow.Formatting.cs`:** `CodeLanguageButton`(글자는 "코드 블록")을 누르면 `ContextMenu`를 만든다(제목 단계 메뉴와 같은 방식) — "언어 없음", 구분선,
  `AppConstants.CodeLanguageChoices`, 구분선, "코드 블록 풀기"(`GetCodeLanguage`가 `null`이면 꺼 둔다). 언어를 고르면 `SetCodeLanguage`, 풀기는 `RemoveCodeBlock`
  → `ApplyTextEdit`(실행 취소 한 단계). 사각형 선택이면 하지 않는다.
- **테스트:** `CodeLanguageTests` — 블록 안(이름 넣기·바꾸기·지우기, 커서 위치, `~~~`·긴 울타리·닫히지 않은 블록, CRLF), 블록 밖(빈 줄·한 줄·여러 줄),
  `GetCodeLanguage`, 메뉴의 이름 20개에 `CodeHighlighter`가 색을 입히는지, `RemoveCodeBlock_*`(블록 안·울타리 줄 위·닫히지 않은 블록·블록 밖·CRLF·겹친 울타리).
  구현 전 컴파일 실패 확인.

### 17.30 편집기 글꼴 크기 (01 F-40, 2026-11-26)

- **Core `Services/EditorFontSize`:** `Larger`·`Smaller`(`AppConstants.EditorFontSizes`에서 지금보다 크거나 작은 가장 가까운 단계 — `ZoomViewModel`과 같은 방식),
  `Normalize`(수가 아니거나 10~32 밖이면 14).
- **설정:** `EditorSettings.FontSize`(§10 `editor.fontSize`). `JsonSettingsStore.Sanitize`가 `Normalize`로 맞춘다 — 다른 편집기 항목은 그대로 둔다.
  항목이 없던 판의 설정 파일은 기본값 14다. 창을 닫을 때 저장한다(줄 번호·줄 바꿈과 같다).
- **App:** `MainWindow.EditorFontSize` 속성(`Editor.FontSize`). `Editor.PreviewMouseWheel`에서 `Ctrl`이 눌렸으면 처리하고 `Handled`
  (편집기가 스크롤하지 않게). 키는 §17.19의 `OnEditorPreviewKeyDown`에서 `TryHandleFontSizeKey` — `Ctrl+OemPlus`(`Shift`가 함께 눌려도)·`Ctrl+Add`,
  `Ctrl+OemMinus`·`Ctrl+Subtract`, `Ctrl+D0`·`Ctrl+NumPad0`. 터널링이라 창의 줌 `KeyBinding`보다 먼저 온다 — 편집기에 포커스가 없으면 불리지 않아 뷰어 줌은 그대로다.
  한글 조합 중(`Key.ImeProcessed`)에는 받지 않는다.
- **테스트:** `EditorFontSizeTests` — 단계 이동, `Normalize`, 설정 저장·읽기·범위 밖 값. 키·휠은 실행 확인으로 본다.

### 17.31 편집기 찾기 — 단어 단위·정규식 (01 F-41, 2026-11-26)

- **Core `TextSearch.Patterns.cs`**(`TextSearch`를 partial로 나눴다): `SearchOptions(MatchCase, WholeWord, UseRegex)` 레코드와 그것을 받는
  `FindNext`·`FindPrevious`·`FindAll`·`IsMatch` 오버로드, `IsValidPattern`, `GetReplacement`. 옵션 둘이 다 꺼져 있으면 지금의 글자 비교(`Ordinal`)로 넘긴다 —
  `bool matchCase`를 받는 기존 메서드와 폴더 안 내용 검색(§17.21)은 그대로다.
- **정규식 만들기:** 정규식이 아니면 `Regex.Escape`. 단어 단위면 `(?<![\p{L}\p{N}_])(?:식)(?![\p{L}\p{N}_])`로 감싼다 — `\b`는 기호로 시작·끝나는 말(`c++`)에서
  경계를 잡지 못해 쓰지 않는다. 옵션은 `CultureInvariant | Multiline`(+ 대소문자를 가리지 않으면 `IgnoreCase`), 시간 제한 `RegexSearchTimeout`.
- **줄 끝 (리뷰 2026-11-26):** .NET의 `$`는 `\n` 앞에서만 맞고 `.`은 `\r`도 잡는다 — CRLF 문서에서 `글$`를 찾지 못하고 `.+`를 바꾸면 `\r`이 지워졌다.
  `AdaptToLineEndings`가 식의 `$`를 `(?=\r?$)`로, `.`을 `[^\r\n]`으로 바꿔 넣는다. `\` 뒤의 글자와 대괄호 안(`[.$]`, 여는 대괄호 바로 뒤의 `^`·`]` 포함)은 그대로 둔다.
  단어 단위와 함께 켰을 때는 감싸기 전의 식을 먼저 만들어 본다 — `a)(b`가 감싼 뒤에 맞는 식이 되지 않게.
- **실패 처리:** 잘못된 식(`ArgumentException`)은 `IsValidPattern` = `false`, 찾기는 빈 결과. 시간 초과(`RegexMatchTimeoutException`)는 그때까지 찾은 곳만. 예외를 UI로 올리지 않는다.
- **길이 0인 곳**은 건너뛴다. `FindPrevious`는 `FindAll`의 목록에서 고른다(정규식은 뒤에서부터 찾으면 다른 곳이 나올 수 있다).
  `IsMatch`는 그 자리에서 시작한 첫 일치가 선택과 길이까지 같을 때다.
- **바꾸기:** `GetReplacement`·`GetReplacements`가 정규식일 때 `Match.Result(바꿀 말)`로 `$1`을 채운다. 그곳을 다시 맞춰 보지 못하면(시간 초과 등)
  원래 글을 그대로 돌려준다(`$1`을 글자로 넣지 않는다). 모두 바꾸기는 고치기 전의 글에서 `GetReplacements`로 곳마다 바꿀 글을 먼저 만들고(식은 한 번만 만든다)
  §17.19대로 뒤에서부터 바꾼다.
- **App `MainWindow.Replace.cs`:** `FindOptions`가 토글 셋(`MatchCaseToggle`·`WholeWordToggle`·`RegexToggle`)을 읽는다. `RefreshMatches`는 식이 잘못됐으면
  `UiText.RegexInvalid`를 보여 준다. `SyncPreviewHighlight`는 단어 단위·정규식일 때 미리보기에 말을 보내지 않는다.
- **테스트:** `TextSearchOptionsTests` — 단어 단위(영문·한글·기호가 든 말), 정규식(길이가 다른 일치, 빈 일치, 줄마다의 `^`, 대소문자, `maxCount`), 잘못된 식,
  `FindNext`·`FindPrevious`의 돌아감, `IsMatch`, `GetReplacement`. 구현 전 컴파일 실패 확인.

- **시간 초과 알리기 (2026-12-05 리뷰 반영):** `FindAll(…, out timedOut)`이 시간 제한에 걸렸는지 알린다 — 편집기는 개수 자리에 `RegexTimedOut`.
  `TryGetReplacements`는 한 곳이라도 시간 초과면 바로 멈추고 `null` — 모두 바꾸기는 아무것도 바꾸지 않고 `ReplaceAllTimedOut`을 알린다(곳마다 0.5초씩 쌓이지 않는다).
  테스트: `TextSearchOptionsTests`의 `(a+)+$`(40자 + `!`) — .NET이 최적화로 피하지 못해 시간 제한에 걸리는 것을 확인했다.
### 17.32 번호 목록 번호 다시 매기기 (01 F-42, 2026-11-26)

- **Core `Services/ListRenumbering`**(순수 함수):
  - `RenumberList(text, caretOffset)` → `TextEdit?`. 커서 줄이 번호 항목이 아니거나 바꿀 것이 없으면 `null`.
  - `RenumberBelow(text, offset)`(internal) → 그 항목 아래만 이어 매긴 글. `ListContinuation.OnEnter`가 새 항목을 끼워 넣은 글에 부른다.
  - 항목 줄은 `들여쓰기 + 숫자 + [.)] + 공백`(§17.23과 같은 꼴). 커서 줄에서 위·아래로 가며 같은 들여쓰기·같은 구분 기호의 항목을 모으고,
    빈 줄과 더 들여쓴 줄은 건너뛰고, 그 밖의 줄에서 멈춘다. k번째 항목의 번호는 `첫 번호 + k`. 번호 자리만 바꾼다(뒤에서부터 — 앞쪽 위치가 밀리지 않게).
    첫 항목은 적힌 그대로 둔다(`01.`도 고치지 않는다). 커서는 앞쪽에서 달라진 길이만큼 옮기고, 바뀌는 번호 안에 있었으면 새 번호 뒤에 둔다. 번호가 `long`을 넘으면 손대지 않는다.
- **`TextEdit.FromChange(before, after, selectionStart)`:** 글 전체의 앞뒤를 견주어 같은 머리·꼬리를 뺀 가운데만 담는다 — 여러 줄의 번호를 고친 결과를
  `Document.Replace` 한 번(실행 취소 한 단계)으로 적용한다. `Enter`는 번호가 실제로 바뀔 때만 이것을 쓰고, 아니면 전처럼 "커서 자리에 넣기" 하나다. 같은 머리·꼬리가 서로게이트 쌍의 가운데에서 끝나면 한 글자 물린다.
- **코드 리뷰(code-reviewer, 2026-11-26):** CRITICAL 없음, HIGH 1(§17.31 줄 끝 — 고침). 반영 — `GetReplacements`(식 한 번, 실패 시 원래 글), 단어 단위일 때 미리보기 형광펜 끔,
  첫 항목 그대로 두기, 서로게이트 쌍, 단어 단위가 잘못된 식을 가리던 것. **고치지 않고 남긴 것:** 번호 다시 매기기와 `Enter`는 코드 블록 안의 번호 줄도 목록으로 본다(01 F-42 한계),
  번호가 여러 줄 바뀌면 `Document.Replace` 한 번의 범위가 첫 변경부터 마지막 변경까지다(사이 줄의 표시가 다시 그려진다), `Ctrl+Alt+7`과 `AltGr` 자판(§17.19와 같다),
  시간 제한에 걸린 모두 바꾸기는 찾은 데까지만 바꾼다.
- **App:** `OnEditorPreviewKeyDown`에서 `Ctrl+Alt+7` → `RenumberList()`(결과가 없으면 `UiText.RenumberNothing`을 상태 표시줄에).
- **테스트:** `ListRenumberingTests` — 차례 매기기, 첫 번호 유지, 안쪽 목록·빈 줄 건너뛰기, 목록의 끝, 커서 위치, CRLF, `null` 경우, `Enter` 뒤 아래 번호. 구현 전 컴파일 실패 확인.

### 17.33 폴더 관리, 옮기기·복사, 탭 순서 (01 F-43·F-44·F-45, 2026-11-26)

새 패키지 없음. §17.18(md 파일 관리)의 구성과 규칙을 그대로 넓혔다.

- **이름 규칙 — `FileNameRules.TryNormalizeFolder(input, out error)`:** 앞뒤 공백 제거 → 빈 이름 → 금지 글자 → 점으로 끝나는 이름(Windows가 조용히 떼어 낸다)
  → 첫 점 앞이 장치 이름 → `MaxFileNameLength`. 확장자를 붙이지 않는다.
- **`IFileOperations` (실제 `FileOperations`):**
  - `IsFolder(path)`, `CreateFolder(path)`(같은 이름의 파일·폴더가 있으면 `IOException` — `Directory.CreateDirectory`는 조용히 넘어가므로 먼저 본다).
  - `Rename(path, newPath)`가 폴더와 다른 폴더로 옮기기까지 맡는다. 파일은 `File.Move(overwrite: false)`(다른 드라이브도 된다).
    폴더는 새 경로가 이미 있으면(대소문자만 다른 자기 자신은 제외) 실패하고, 같은 드라이브면 `Directory.Move`, 다른 드라이브면
    `Microsoft.VisualBasic.FileIO.FileSystem.MoveDirectory`(복사한 뒤 지운다 — 공유 프레임워크에 든 것, §17.18).
  - `CopyFolder(source, target)` — 대상이 있으면 실패, 없으면 `FileSystem.CopyDirectory(overwrite: false)`. 자기 안으로 복사하는 요청의
    `InvalidOperationException`은 `IOException`으로 바꾼다.
  - `Delete(path, toRecycleBin)`가 폴더면 `FileSystem.DeleteDirectory(…SendToRecycleBin…)` 또는 `Directory.Delete(recursive: true)`.
- **경로 따라가기 — `PathScope`:** `IsInside(path, folder)`(있던 것 — 자신 포함)로 "그 폴더 안의 탭·즐겨찾기"를 가리고, `Rebase(path, oldFolder, newFolder)`로
  새 경로를 만든다(`Path.GetRelativePath` — 바뀐 부분 아래의 이름은 적힌 그대로). `FavoritesList.Rebase`·`RemoveUnder`는 순서를 지키고 바뀐 것이 있을 때만 한 번 알린다.
- **`MainViewModel.Folders.cs` (F-43):** `NewFolderCommand`(폴더·드라이브·즐겨찾기 항목), `RenameFolderCommand`·`DeleteFolderCommand`(`TreeNodeViewModel.IsPlainFolder` —
  종류가 `Folder`이고 즐겨찾기 바로 아래 항목이 아닌 노드).
  - 새 폴더: `PromptText` → `ResolveFolderPath`(이름 규칙 + `UnlessTaken`) → `CreateFolder` → 부모 노드 다시 읽기 → `Tree.RevealAsync`(고른다).
  - 이름 바꾸기: 그 안에 저장 안 한 탭이 있으면 알리고 그만둔다 → `Rename` → `FollowMovedPathAsync` → 부모 다시 읽기 → 그 안에 보이는 문서가 있으면 그 문서를, 없으면 그 폴더를 고른다.
  - 삭제: 확인(휴지통 유무에 따른 문구, 저장 안 한 탭 경고) → `Delete` → 그 안의 탭을 저장 확인 없이 닫는다(보이는 탭은 마지막에) → 즐겨찾기에서 뺀다 →
    부모 다시 읽기 → 고른 것이 그 안이었으면 보이는 문서(없으면 부모)를 고른다.
  - **`FollowMovedPathAsync(oldPath, newPath)`** — 파일·폴더 공통. 그 경로 안의 탭마다 `DocumentTabViewModel.Rename`(§17.18과 같은 이유로 `FilePath` setter를 쓰지 않는다),
    보이는 탭이었으면 `Document.ShowTabAsync`로 다시 보여 주고(제목·감시가 새 경로를 따른다), `FavoriteFolders.Rebase`.
- **`MainViewModel.Transfer.cs` (F-44):** `CutCommand`·`CopyCommand`(md 파일·보통 폴더), `PasteCommand`(폴더류·md 파일, 잡아 둔 것이 있을 때).
  잡아 둔 것은 노드 하나(`_transferSource`)와 잘라내기 여부뿐이다 — Windows 클립보드를 쓰지 않는다. 잘라낸 노드는 `IsCut`으로 흐리게 보인다.
  - 붙여넣기: 대상 노드는 폴더면 그 노드, md 파일이면 그 부모. 원본이 없어졌으면 알리고 잊는다. 폴더를 자기 안(`IsInside(대상, 원본)`)에 넣는 것은 막는다.
  - 옮기기: 같은 폴더면 상태 줄만, 대상에 같은 이름이 있으면 알림, 저장 안 한 탭이 있으면 알림 → `Rename` → `FollowMovedPathAsync` → 옛 부모 다시 읽기.
  - 복사: `FindFreeCopyPath` — 원래 이름, `이름 - 복사본`, `이름 - 복사본 2`…(`MaxCopyNameNumber` 99, 파일은 확장자 앞) 가운데 비어 있는 첫 경로 → `CopyFile`/`CopyFolder`.
  - 끝: 대상 노드 다시 읽기 → 붙인 것을 고른다(열지 않는다) → 상태 줄. 옮긴 뒤에는 잡아 둔 것을 잊고, 복사해 둔 것은 남긴다.
- **탭 순서 (F-45):** `DocumentTabsViewModel.Move(tab, index)`·`CanMove`·`MoveBy`(`ObservableCollection.Move` — 활성 탭은 그대로, `Snapshot`이 새 순서를 담는다).
  `MoveTabLeftCommand`·`MoveTabRightCommand`(탭 우클릭 메뉴). 끌기는 `TabDragOrder.TargetIndex(tabs, dragged, pointerX)`(순수 함수) — 포인터가 옆 탭의 **가운데**를
  넘어간 데까지 옮긴다. 가운데 기준이라 너비가 다른 탭과 바꾼 직후 같은 포인터 위치에서 되돌아가지 않는다.
- **App:** `MainWindow.Menus.cs` — 트리 우클릭 메뉴(새 폴더, 잘라내기·복사·붙여넣기, 보통 폴더의 이름 바꾸기·삭제), `OnTreePreviewKeyDown`(`F2`·`Delete`·`Ctrl+X`/`C`/`V` —
  고른 노드에서 쓸 수 없는 명령이면 키를 가로채지 않는다), 탭 메뉴의 왼쪽·오른쪽으로 이동. `MainWindow.TabDrag.cs` — 탭을 누른 자리를 기억했다가 포인터가
  `SystemParameters.MinimumHorizontalDragDistance`를 넘으면 `TabStrip`이 마우스를 잡고, 움직일 때마다 탭 컨테이너들의 위치·너비를 재어 `TargetIndex`에 넘긴다.
  버튼을 떼거나 잡은 것을 잃으면 끝난다. xaml — `IsCut`이면 아이콘·이름의 불투명도 0.45.
- **실패 처리·로그:** §17.18의 `TryFileOperation`을 그대로 쓴다(예외의 종류 이름만 로그에 남긴다).
- **테스트:** `FolderManagementRulesTests`(이름 규칙, `IsInside`·`Rebase`, 즐겨찾기 따라가기·빼기, `TabDragOrder`, 탭 `Move`),
  `MainViewModelFoldersTests`(명령 가능 여부, 새 폴더, 이름 바꾸기 — 탭·즐겨찾기 따라가기·저장 안 한 변경·실패, 삭제 — 확인·취소·휴지통 없음·실패,
  잘라내기 표시, 옮기기 — 같은 폴더·같은 이름·저장 안 한 변경·폴더와 탭, 복사 — 복사본 이름·파일 노드에 붙이기·폴더, 자기 안에 넣기, 없어진 원본, 탭 이동 명령),
  `FileOperationsTests`(임시 폴더에서 폴더 만들기·이름 바꾸기·대소문자만 바꾸기·덮지 않음·영구 삭제·복사·자기 안으로 복사, 파일을 다른 폴더로).
  구현 전 컴파일 실패 확인. **휴지통으로 보내기와 다른 드라이브로 폴더 옮기기는 돌리지 않는다**(사용자의 휴지통·드라이브를 건드린다).
- **확인하지 못한 것:** 실제 앱에서의 메뉴·키, 탭 끌기의 느낌(탭 줄이 가로로 스크롤된 상태 포함), 잘라낸 항목의 흐림, 휴지통으로 가는 폴더 삭제, 다른 드라이브로 옮기기.
- **리뷰 (2026-11-26, code-reviewer — CRITICAL·HIGH 없음):** 고친 것 — ① 폴더 삭제·옮기기·복사가 도중에 실패하면 일부만 처리된 채 트리가 낡아 있던 것(실패해도 관련 폴더를 다시 읽는다, 탭은 F-17대로 둔다), ② 잘라내 둔 것을 노드로 붙잡아 다시 읽은 뒤 낡은 노드를 가리키던 것(경로를 기억하고 `FolderTreeViewModel.CutPath`·`FindLoadedNodes`로 가린다 — 새로 만들어진 노드도 흐리게 보인다), ③ 같은 폴더가 즐겨찾기 아래와 내 PC 아래에 함께 보일 때 한쪽만 다시 읽던 것(`ReloadFolderAsync`가 그 경로의 노드를 모두 읽는다), ④ 붙여넣기 도중 다른 것을 잡으면 그것까지 잊던 것, 지운 폴더 안의 것을 잡고 있던 것. **남긴 것:** 끄는 동안 탭 줄이 저절로 스크롤되지 않는다(01 F-45), md 파일 쪽(F-27)의 다시 읽기는 전처럼 노드 하나만 읽는다.

- **감시를 멈춘 채 옮기기·이름 바꾸기·지우기 (2026-12-05 리뷰 HIGH, 실제 디스크에서 재현):** Windows는 하위 폴더에 `FileSystemWatcher` 핸들이 열려 있으면
  위 폴더의 이름 바꾸기·옮기기를 `IOException`("접근 거부")으로 막는다 — 그 폴더 자신을 감시하는 것은 막지 않고, 지우기는 막히지 않았다.
  하위 폴더를 펼쳐 두었거나 그 안의 문서를 열어 둔 채(보이는 문서의 폴더를 감시한다, §17.6) 위 폴더를 옮기면 늘 실패했다.
  `MainViewModel.TryFileOperationUnwatched`가 작업 전에 그 경로 안의 감시를 멈추고(`FolderTreeViewModel.SuspendWatchingInside` — 즐겨찾기 아래 같은 폴더 포함,
  보이는 문서가 그 안이면 `_activeFileWatch`도), 실패하면 되살린다(`ResumeWatching` — 접혔거나 트리에서 빠진 노드는 건너뜀). 성공하면 다시 읽은 트리와
  새 경로로 보여 준 문서가 감시를 새로 건다. 폴더 이름 바꾸기·옮기기(파일 옮기기 포함)·폴더 지우기에 쓴다. 테스트: `FileOperationsTests.Rename_FolderWhileSubfolderIsWatched_IsRefusedUntilTheWatchStops`
  (Windows 동작 고정), `MainViewModelFoldersTests`의 감시 테스트 4개(가짜가 하위 폴더 감시 중이면 거부 — 구현 전 3개 실패 확인).
- **리뷰 MEDIUM 반영 (2026-12-05):**
  ① 큰 파일 작업을 화면 스레드 밖에서 — `MainServices.RunFileWork`(앱은 `StaWorker.RunAsync`: STA 스레드를 하나 띄운다 — 셸 파일 작업은 STA에서 불러야 한다, 기본·테스트는 `RunInline`).
  `TryFileOperationAsync`가 옮기기(`MoveAsync`)·복사(`CopyAsync`)·폴더 지우기에 쓰이고, 도는 동안 `IsFileOperationRunning` — 트리의 파일 명령 7개는 시작하지 않고
  `FileOperationBusy`를 알리며(`IsRefusedWhileFileWork`), `ConfirmCloseAllAsync`는 닫지 않는다. 폴더 이름 바꾸기·새로 만들기는 금방 끝나 화면 스레드에서 한다.
  `FileOperations(showShellProgress: true)`(앱)는 폴더 복사·다른 드라이브로 옮기기에 VB `UIOption.AllDialogs`로 Windows 진행 창(취소)을 띄운다.
  취소(`OperationCanceledException`)는 오류 창 없이 `FileOperationCancelled`, 트리는 실패처럼 다시 읽는다.
  ② 휴지통 보내기 — VB `FileSystem.DeleteDirectory(OnlyErrorDialogs)`는 셸 확인을 끄면서 "휴지통보다 커서 영구 삭제" 경고까지 꺼 버린다(`FOF_NOCONFIRMATION`).
  `ShellRecycleBin`이 `SHFileOperation`을 직접 불러 `FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_WANTNUKEWARNING | FOF_NOERRORUI`(진행 창을 안 띄우면 `FOF_SILENT`)로 지운다.
  경고에서 그만두면(`fAnyOperationsAborted`) `OperationCanceledException`. md 파일은 진행 창 없이. 휴지통으로 실제 보내는 것은 테스트하지 않는다(사용자 휴지통) —
  같은 함수를 휴지통 없이 불러 호출 구조를 확인한다(`FileOperationsTests.ShellDelete_*`). **영구 삭제 경고가 실제로 뜨는지는 큰 폴더로 사람이 확인해야 한다.**
  ③ 잡아 둔 경로 따라가기 — `FollowHeldTransfer`(폴더 이름 바꾸기·옮기기의 `FollowMovedPathAsync`, 파일 이름 바꾸기)가 `_transferPath`와 잘라낸 표시를 옮긴다.
  잘라내 붙인 뒤에는 옮겨 간 경로도 잊는다. 최근 문서·뒤로 기록·검색 범위는 옛 경로 그대로다(그 항목을 고를 때 "없음"으로 알린다).
  ④ 정규식 시간 초과 — §17.31.
  **고치지 않은 LOW:** 대소문자만 바꾼 폴더 안 파일의 트리 선택이 옛 노드에 남을 수 있음, 지울 때 즐겨찾기에서 빠지는 것을 알리지 않음, 폴더 복사가 정션을 따라감,
  탭 끌기 중 낡은 배치로 잼(실제 화면 확인 필요). 정규식을 칠 때마다 식을 다시 만든다(캐시 없음).

### 17.34 알림 상자, 코드 복사, 글자 수, 편집 내용 백업 (01 F-47~F-50, 2026-12-06)

새 패키지 없음.

**F-47 알림 상자.** Markdig 1.6의 `UseAdvancedExtensions()`가 이미 `UseAlertBlocks()`를 넣는다(레포 밖 콘솔로 확인 — `> [!NOTE]`가
`<div class="markdown-alert markdown-alert-note"><p class="markdown-alert-title"><svg …>…</svg>Note</p>…</div>`가 된다). 파이프라인은 그대로 두고
`viewer.css`에 `.markdown-alert`·`-title`·종류별 색(03 §6.3)만 더한다. 원시 HTML 정리(§6.4)는 `<meta`만 바꾸므로 SVG가 남는다.
내보낸 HTML은 `viewer.css`를 통째로 넣으므로(§17.17) 따로 할 일이 없다. 테스트: `MarkdownRendererTests`(다섯 종류가 클래스로 나온다),
`ViewerTemplateTests`(종류마다 색 변수 규칙이 있다).

**F-48 코드 복사.** 단추는 **하나**다(2026-12-06 사용자 기준 "느려지면 안 된다" — 처음 판은 본문을 넣을 때마다 모든 `pre`를 `div`로 감싸고
단추를 붙여, 편집 미리보기에서는 입력마다 블록 수만큼 DOM을 고쳤다). `viewer.js`가 처음 코드 블록에 마우스가 올라갈 때 `button.copy-code`
(`type=button`, `aria-label="코드 복사"`, 글자는 CSS `::before`의 `attr(data-label)`)를 만들어 `body` 끝(본문 `main` 밖)에 둔다.
- `window`의 `mouseover`(캡처, passive) 하나가 대상의 가장 가까운 `pre`를 찾아(본문 안, Mermaid 원문 제외) 단추를 그 블록 오른쪽 위 모서리로 옮긴다
  (`position: absolute` 문서 좌표 + `translateX(-100%)`). 블록 밖으로 나가거나, 창 크기가 바뀌거나, 문서 영역을 벗어나면 숨긴다.
  `renderDiagrams`(본문·테마를 바꿀 때마다 불린다)는 단추를 숨기기만 한다 — 본문을 넣는 비용이 늘지 않는다.
- 복사: `navigator.clipboard.writeText(code의 innerText)` — 보이는 글자만이라 문서가 CSS로 숨긴 글자가 섞이지 않는다(리뷰 2026-12-06). 끝 줄바꿈 하나는 뺀다.
  템플릿은 `https://appassets.example`(보안 컨텍스트)이고 클릭(사용자 활성화) 안에서 부른다. 실패하면 숨긴 `textarea`를 골라
  `document.execCommand('copy')`로 한 번 더 하고, 그것도 실패하면 "복사하지 못함". 웹 메시지는 꺼 둔 채다(§6.3).
- 클릭 처리기는 이 스크립트가 만든 단추 객체일 때만 동작한다. CSS 선택자는 `body > button.copy-code`라 문서 안의 같은 클래스 요소에 닿지 않는다.
- 내보내기: 단추가 본문 밖이라 `exportHtml()`(본문 복사본)에 들어가지 않는다. 인쇄·PDF는 `@media print`에서 숨긴다.
- 키보드: 단추는 마우스를 올렸을 때만 있어 `Tab`으로 갈 수 없다(01 F-48의 범위 결정).
- 테스트: `ViewerTemplateTests.Features`(단추 하나·본문 밖·`renderDiagrams`가 숨기기만 함·`innerText`·인쇄 숨김), E2E(코드에 마우스를 올려 단추를 눌러 클립보드 확인).

**F-49 글자 수.** Core `TextStatistics.Measure(markdown)` → `TextStatistics(int Characters, int ReadingMinutes)`.
`Markdown.ToPlainText(markdown, 같은 파이프라인)`의 결과에서 공백(`char.IsWhiteSpace`)이 아닌 글자를 `Rune` 단위로 센다(이모지 한 개 = 1).
읽는 시간은 `ceil(Characters / ReadingCharactersPerMinute)`, 0자는 0분. 문서를 한 번 더 해석하므로 **문서를 보여 준 뒤** 센다 —
`DocumentViewModel`이 화면에 보낸 다음(파일 읽기·다시 읽기, 편집 탭 보이기, 편집 미리보기) `StartStatistics(document)`가 스레드 풀에서 세어
`Statistics`에 둔다. 한 번에 하나만 센다: 세는 동안 온 새 글은 마지막 것만 기억했다가 끝난 뒤 센다. 세는 사이 다른 글을 보여 줬으면 결과를 버린다.
`StatisticsText`(`글자 {0:N0}자 · 약 {1}분` / `… · 1분 미만`)를 상태 표시줄이 묶는다. 문서가 보이지 않으면 `null`.
측정(2026-12-06, Release, 레포 밖 콘솔, PC가 바쁜 상태): 98KB 일반 문서 변환 39.0ms·세기 23.8ms, 98KB 코드 문서 4.9ms·3.1ms(중앙값 20회) —
그리기 전에 셌다면 일반 문서 표시가 약 60% 늦어졌다.
2026-12-10, 성능: 다시 해석하지 않는다 — `MarkdownRenderer.RenderBody(…, out document)`가 본문을 만들며 해석한 문서를 넘기고
`TextStatistics.MeasureParsed(MarkdownDocument)`가 `ToPlainText`와 같은 설정의 렌더러(HTML 태그·속성 끔)로 글자만 꺼낸다. 본문을 만들며 더한 것(표 칸 하이픈 span,
`data-line`)은 이 렌더러가 쓰지 않아 결과가 같다(레포의 .md 11개와 견본에서 확인, `TextStatisticsTests`). 168KB 문서에서 세기 5.8ms → 0.7ms(해석이 대부분이었다).

**F-50 편집 내용 백업.**
- **위치:** `%LOCALAPPDATA%\MDFileViewer\recovery\<세션 GUID>\`. 세션 폴더마다 `session.lock`(실행하는 동안 `FileShare.None`으로 열어 둔다)과
  탭마다 `<항목 GUID>.md`(편집 내용, UTF-8 BOM 없음) + `<항목 GUID>.json`(`{ "path", "savedAt", "fileSize", "fileLastWrite" }` — 백업 때 탭이 알던 파일 상태)을 둔다.
  쓸 때는 `.tmp`에 쓰고 바꿔 끼운다(md 먼저, json 나중 — json이 있으면 md도 있다). Debug 빌드는 `MDFILEVIEWER_E2E_RECOVERY`로 위치를 바꾼다(E2E가 실제 백업을 보지 않게).
- **남은 세션 판별:** 다른 세션 폴더의 `session.lock`을 `FileShare.None`으로 열 수 있으면 그 실행은 끝난 것이다(프로세스가 죽으면 OS가 잠금을 푼다).
  열지 못하면 실행 중인 창의 것이므로 건드리지 않는다. `session.lock`이 없고 항목이 있는 폴더도 남은 것으로 본다. 세션 폴더는 첫 백업을 쓸 때 만든다(잠금 먼저).
- **Core:** `IRecoveryStore`(실제 `RecoveryStore(root)`) — `Save(entryId, path, text, FileMetadata?)`, `Delete(entryId)`, `DeleteSession()`(정상 종료),
  `FindLeftovers()` → 남은 항목 목록(같은 경로가 여러 개면 `savedAt`이 가장 늦은 것), `Discard(leftovers)`, `Keep(leftover)` → 옮긴 md 경로(되살리지 못한 편집).
  `RecoveryCoordinator`(MainViewModel.Recovery.cs)가 탭마다 `Debouncer`(`RecoveryBackupDelay`)를 두고 `BufferChanged`·`FilePath` 변경에 걸어,
  `IsDirty`면 쓰고 아니면 지운다. 탭이 닫히면(`Tabs` 컬렉션에서 빠지면) 지운다. 쓰기는 `GetText()`를 화면 스레드에서 꺼낸 뒤 스레드 풀에서 한다.
  쓰기 실패는 로그만 남긴다(편집을 막지 않는다).
- **되살리기:** 시작 순서의 첫 문서 준비 뒤 `MainViewModel.OfferRecoveryAsync()`. 남은 항목마다 지금 파일을 읽어 내용이 같으면 바로 지우고,
  남은 것이 있으면 `IDialogService.AskRecovery(fileNames)` → `RecoveryChoice.Restore|Discard|Later`.
  Restore: 파일이 있으면 고정 탭으로 열고 `BeginEdit` → `ITextBuffer.SetTextAsEdit(text)`(실행 취소할 수 있는 편집 하나로 바꾼다 — 변경 있음) →
  탭의 `KnownMetadata`를 백업 때의 파일 상태로 바꾼다(그 뒤 바뀐 파일이면 저장할 때 §17.1의 덮어쓰기 확인이 나온다). 항목은 지운다 — 이 세션이 다시 백업한다.
  파일이 없으면 `Keep`으로 `recovery\되살리지 못한 편집\<이름> (yyyy-MM-dd HHmmss).md`로 옮기고 위치를 알린다.
- **정상 종료:** 닫기가 확정되면(`CloseConfirmed`, 설정 저장보다 먼저 — 그쪽이 실패해도 정리되게) `EndRecoverySession()`이 대기 타이머를 멈추고
  `DeleteSession()`을 작업 줄에 세운 뒤 `RecoveryShutdownWait`(3초)까지만 기다린다. `DeleteSession`은 잠금을 쥔 채 항목을 먼저 지우고 잠금을 푼 뒤
  폴더를 지운다 — 그 사이 다른 창이 버린 편집을 남은 것으로 보지 않게(리뷰 2026-12-06).
- **되살린 뒤:** 되살린 탭은 곧바로 이 실행의 백업에 쓰고(대기 없이), 그 쓰기가 끝난 뒤 지난 항목을 지운다. 옮겨 두기(`Keep`)에 실패한 항목은 지우지 않아
  다음 실행에서 다시 묻는다. 파일을 읽다 어떤 예외가 나도 그 항목만 "다름"으로 보고 나머지를 계속한다. 끝난 세션 폴더에 되살릴 항목이 없으면 `FindLeftovers`가 치운다.
- **비용:** 입력마다 대기 타이머를 다시 거는 것(`Debouncer.Trigger`)이 약 0.4µs. 시작할 때 백업 폴더 훑기는 폴더가 없으면 약 0.3ms, 비어 있으면 약 1.4ms(스레드 풀, 창·첫 문서 뒤).
- **보안:** 백업은 사용자 프로필(`%LOCALAPPDATA%`) 안이라 같은 사용자만 읽는다. 문서 내용이 디스크에 한 벌 더 생기는 것은 01 F-50의 목적 자체다.

### 17.35 탭 이름 바꾸기, 탭을 새 창으로, 그림 크게 보기 (01 F-51~F-53, 2026-12-08)

새 패키지 없음.

**F-51 탭 이름 바꾸기.** `MainViewModel.RenameTabCommand`(`RelayCommand<DocumentTabViewModel>`). 트리의 `RenameFileCommand`와 같은 흐름
`RenameFileAsync(oldPath, …)`를 쓴다 — 노드를 받던 것을 경로를 받게 바꿨다. 이름을 바꾼 뒤 트리는 노드의 부모 대신 `ReloadFolderAsync(폴더)`로
다시 읽는다(같은 폴더가 즐겨찾기 아래에도 보일 수 있다). 다시 고르는 것: 트리에서 바꿨으면 바뀐 파일, 탭에서 바꿨으면 바꾸기 전에 트리에서
고른 md 파일(그것이 바뀐 파일이면 새 경로). 테스트: `MainViewModelTabWindowTests`.

**F-52 탭을 새 창으로.**
- 명령줄(§9): `--new-window`(창 하나로 열기의 넘기기를 건너뜀)와 `--at=X,Y`(새 창 왼쪽 위, 화면 물리 픽셀 정수). `CommandLineParseResult.IsNewWindow`·
  `WindowPosition`(`PixelPoint?`, 물리 픽셀). 인수 만들기는 `CommandLineParser.BuildNewWindowArguments(path, position)` — 해석과 한곳에 둬 왕복을 테스트한다.
- `IShellLauncher.OpenInNewWindow(filePath, position)` — `ShellLauncher`는 `Environment.ProcessPath`를 `ProcessStartInfo.ArgumentList`로 실행한다
  (인수 문자열을 만들지 않아 따옴표 해석 차이가 없다). 절대 경로인 md 파일이 아니면 `ArgumentException`.
- `MainViewModel.MoveTabToNewWindow(tab, position)`: 변경 있음이면 안내(`NewWindowUnsavedMessage`)만, 띄우기에 실패하면 로그·상태 표시줄
  (`NewWindowFailed`)만, 성공하면 `RemoveTabAsync`(묻지 않는다 — 변경이 없다).
- 창(`MainWindow.TabDrag.cs`): 끄는 동안 포인터가 창 밖이면 순서를 바꾸지 않는다. 버튼을 뗄 때 끌고 있었고 포인터가 창 밖이면
  `PointToScreen`(물리 픽셀)을 넘겨 옮긴다. 메뉴는 창 왼쪽 위 + 32px.
- 시작(`App`): `IsNewWindow`면 `TryHandOverAsync`가 넘기지 않는다. `WindowPosition`이 있으면 보통 크기로 띄우고 `SourceInitialized`에서
  `WindowFitter.MoveTo`(SetWindowPos, 크기·Z 순서 유지) 뒤 `FitToWorkArea`로 모니터 안에 맞춘다.
- 테스트: `CommandLineParserTests`(새 옵션·왕복·잘못된 `--at`), `MainViewModelTabWindowTests`.
- 리뷰 반영(2026-12-08, csharp-reviewer): 창 안·밖은 `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)`(보이지 않는 크기 조절 테두리 제외, 실패하면 `GetWindowRect`),
  끄는 중 `Esc`는 `TryCancelTabDragWithEscape`, `ShellLauncher`는 파일이 없으면 띄우지 않는다, `--new-window` 창은 닫을 때 `Window`를 파일의 값으로 둔다(`_isNewWindowLaunch`).
  F-51 다시 고르기는 바꾼 폴더 안의 선택만(폴더면 `Tree.RevealAsync`). 남긴 것: 시작 성공 주고받기(HIGH — 알려진 한계로 01 F-52), 배율이 다른 모니터로 띄울 때의 크기(MEDIUM — 실제 확인 29-2).

**F-53 그림 크게 보기.** 복사 단추(§17.34)처럼 요소 하나(`div.image-zoom` + 안의 `img`)를 처음 쓸 때 만들어 `body` 끝(본문 밖)에 둔다 — 본문을
넣을 때 하는 일은 없다. `window`의 `click`(캡처) 하나가 왼쪽 버튼·보조 키 없음·`#content` 안의 `img`·`a[href]` 밖·읽은 그림(`complete`, `naturalWidth > 0`)일 때
`currentSrc`를 넣어 보이고 `preventDefault`. 크게 보기 위 클릭, `keydown` `Escape`, `renderDiagrams`(본문·테마가 바뀔 때)가 닫는다. 크게 보기의 `wheel`은
`preventDefault`(뒤 문서가 스크롤되지 않게, `Ctrl+휠`은 막지 않는다). 닫는 클릭은 `stopImmediatePropagation`, 닫는 `Esc`는 `stopPropagation`. `a[href], button, summary` 안의 그림은 열지 않는다. CSS: `position: fixed; inset: 0`, 어두운 바탕.
- **확대·축소(2026-12-08):** 그림은 원래 크기(`naturalWidth`×`naturalHeight`, 누른 그림에서 읽는다)로 두고 `transform: translate(x, y) scale(s)`
  (`transform-origin: 0 0`)로 그린다 — 다시 배치하지 않아 휠·끌기가 가볍다. 화면 맞춤 `fit = min((창 너비 − 48) / w, (창 높이 − 48) / h)`, 가운데 정렬.
  휠: `s' = s × 1.2^(−deltaY/100)`(줄·쪽 단위 휠은 ±1칸)를 `[fit/4, max(fit, 1)×8]`로 묶고 포인터 `p` 기준 `t' = p − (p − t) × s'/s`. 끌기: 그림의 `pointerdown`에서
  `setPointerCapture`, `pointermove`로 `t`를 옮긴다. 기준 거리(4px)를 넘게 움직였으면 바로 뒤의 `click`을 닫기로 보지 않는다. 더블클릭: 맞춤이면 100%(누른 자리 중심),
  아니면 맞춤. `resize`는 맞춤으로 되돌린다. 닫는 클릭은 대상이 크게 보기 바탕(그림 아님)일 때만.
`@media print`에서 숨긴다. 내보내기는 본문 복사본이라 들어가지 않는다. 테스트: `ViewerTemplateTests.Features`.

### 17.36 탭을 오갈 때 보던 곳 유지 (01 F-54, 2026-12-08)

새 패키지 없음.

- **기억:** `MainViewModel.ActivateTabAsync`가 다른 탭으로 갈 때 먼저 `DocumentViewModel.RememberViewPositionAsync()`를 부른다. 보기 모드로 보이는 탭이면
  `IViewerHost.GetScrollPositionAsync`의 답(`ViewerScrollPosition(Line, Offset, Ratio)`)을 `DocumentTabViewModel.ViewPosition`에 둔다. 답이 없으면(스크립트 없음) 앞의 값을 둔다.
  `FilePath`가 바뀌면(미리보기 탭이 다른 파일) 지운다. 이름 바꾸기(`Rename`)는 둔다.
- **되돌리기:** `ShowTabAsync`가 `OpenCoreAsync` 뒤에, 앵커가 없고 그 탭이 아직 활성이면 `RestoreScrollPositionAsync`. 실패는 로그만(문서는 맨 위부터 보인다).
- **뷰어 스크립트:** `scrollPosition()` — `[data-line]` 블록 중 위쪽 끝이 화면 맨 위 이상(0 이하)인 가장 아래 블록의 줄과 `-top`, 그리고 비율. 맨 위는 `0,0,0`, 맨 아래는 `0,0,1`.
  칸은 줄바꿈으로 나눈다. `restoreScrollPosition(line, offset, ratio)` — 같은 줄의 첫 블록 위치 + offset, 없으면 비율. 3초 동안 그림 `load`(캡처)와 Mermaid 그리기 끝에
  다시 맞추되, 지난번 맞춘 위치에서 1px 넘게 움직였으면(사용자 스크롤) 그만둔다.
- **편집기:** `MainWindow.Editing.cs` — `ConditionalWeakTable<TextDocument, EditorViewState>`(커서 오프셋, 세로·가로 스크롤). 편집기 문서를 바꾸기 전과 편집기를 접기 전에 기억하고,
  새 문서를 넣은 뒤 커서를 두고 스크롤은 `DispatcherPriority.Loaded`에서 맞춘다(그 전에는 문서 높이를 모른다). 편집을 끝내면 버퍼가 새로 생기므로 잊는다.
- **리뷰 반영(2026-12-08, csharp-reviewer — HIGH 2·MEDIUM 5):** 묻기는 `ViewPositionTimeout`(250ms, `TimeProvider`) 안에 답이 없으면 기억하지 않고 탭을 옮긴다.
  활성화 번호를 기다리기 전에 받아 마지막 클릭이 이긴다. 묻는 사이 탭의 파일이 바뀌었으면 쓰지 않는다. 닫혀 떠나는 탭은 묻지 않는다. 되돌린 위치는 한 번 쓰면 지운다
  (이름 바꾸기·옮기기로 다시 그릴 때 옛 자리로 튀지 않게). 뷰어: 크기 0인(숨긴) 블록 건너뛰기, 블록 찾기는 이분 탐색, 되돌릴 블록은 한 번 찾아 기억,
  다시 맞추기는 `requestAnimationFrame`으로 한 화면에 한 번, 본문이 바뀌거나(`renderDiagrams`) 다른 스크롤 요청(`scrollToLine`·`syncToLine`)이 오면 그만둔다.
  편집기: 같은 문서로 다시 보일 때도 되돌린다. 남긴 것(LOW): 3초가 지나 늦게 그려진 그림, 브라우저 스크롤 고정(scroll anchoring)이 따라가기를 일찍 끝낼 수 있음.
- 테스트: `ViewerScrollPositionTests`, `MainViewModelViewPositionTests`(느린 뷰어·마지막 클릭·다시 그리기 포함), `ViewerTemplateTests.Features`. 편집기 위치는 WPF라 실제 앱에서 확인한다(05 29-5).

### 17.37 이름 바꾸기·옮기기 뒤 따라가기와 링크 고치기 (01 F-27·F-43·F-44·F-55, 2026-12-14)

새 패키지 없음.

- **목록이 새 경로를 따라가기:** `MainViewModel.FollowPathInLists(oldPath, newPath)` — 파일 이름 바꾸기(`RenameFileAsync`)와 폴더 이름 바꾸기·옮기기(`FollowMovedPathAsync`) 뒤에 부른다.
  `RecentList.Rebase`(최근 문서·최근 폴더 — 안의 경로를 바꾸고, 겹치면 앞의 것만 두고, 바뀐 것이 있을 때만 `Changed` 한 번),
  `NavigationHistory.Rebase`(바꾼 뒤 이웃한 같은 항목을 합친다), 찾는 범위 `SearchScopeFolder`(옮긴 것 안이면). 경로 계산은 `PathScope.IsInside`·`Rebase`.
- **펼친 폴더 유지:** 옮기기 전에 `FolderTreeViewModel.ExpandedFoldersInside(path)`(읽어 둔 노드 중 펼친 폴더), 다시 읽은 뒤 `RestoreExpandedAsync` →
  `ExpandFoldersAsync`(새 경로로 바꿔 짧은 것부터 펼친다). 폴더 이름 바꾸기와 잘라내 붙이기에서 쓴다.
- **링크 찾기:** `Core/Services/LinkRewriter` — `FindFixes(markdown, oldDocumentPath, newDocumentPath, movedOldPath, movedNewPath)` → `LinkFix(Start, Length, Url)` 목록,
  `Apply(markdown, fixes)`는 뒤에서부터 바꾼다.
  - 파이프라인은 표시와 같은 확장 + `UsePreciseSourceLocation` — `LinkInline.UrlSpan`·`LinkReferenceDefinition.UrlSpan`이 원문의 주소 자리를 준다.
    그 자리의 글이 주소(또는 `<주소>`)와 같을 때만 쓴다. 참조 링크(`[글][이름]`)는 정의 쪽을, 자동 링크는 쓰지 않는다. 코드·원시 HTML은 `LinkInline`이 아니라 저절로 빠진다.
    `](`·`]:`가 없는 문서는 해석하지 않는다.
  - 주소: `#`·`?`·`/`·`\`로 시작하거나 첫 구분자 앞에 `:`(스킴·드라이브)가 있으면 건너뛴다. `#…`·`?…`를 떼고 퍼센트 인코딩을 풀고 `\`→`/`, 옛 문서 폴더 기준의
    전체 경로 → 옮긴 것 안이면 새 경로로 → 옛·새 문서 폴더 기준 상대 경로를 서수 비교해 같으면 둔다(대소문자만 바뀐 이름은 고친다). 다른 드라이브(뿌리가 남는 상대 경로)는 둔다.
  - 적기: `./`·끝 `/`·`%20` 쓰임을 따르고, `%`는 `%25`로, 공백·괄호·꺾쇠가 있거나 원래 꺾쇠였으면 `<…>`.
- **흐름:** `MainViewModel.Links.cs` `OfferLinkFixesAsync(oldPath, newPath, doneStatus)` — 파일 이름 바꾸기, 폴더 이름 바꾸기, 잘라내 붙이기가 끝난 뒤(트리·탭을 맞춘 뒤) 부른다.
  1. `IsFileOperationRunning` 동안 `Task.Run`으로 문서를 모은다 — 옮긴 문서(폴더면 `IMarkdownFileFinder`로 그 안), 찾는 범위 폴더(옮기기 **전**의 범위를 새 경로로 바꾼 값 — 옮긴 뒤 트리에서 옮긴 폴더를 고르면 범위가 그 폴더로 좁아지기 때문, CI에서 찾음). 중복 없이
     `AppConstants.LinkFixMaxFiles`(5,000)까지. `ITextFileCodec.ReadAsync`로 읽고 `HasDecodingErrors`·`LargeFileWarningBytes` 넘는 것은 건너뛴다.
     옮긴 것 안의 문서는 옛 경로를 `PathScope.Rebase(path, newPath, oldPath)`로 되돌려 `FindFixes`에 준다. 읽기 실패는 로그(예외 종류만)만.
  2. 저장하지 않은 탭(`IsDirty`)의 문서를 빼고, 남은 것이 있으면 `IDialogService.Confirm(LinkFixTitle, …, LinkFixButton)` — 문서 이름 `LinkFixListedFiles`(5)개, 나머지 수, 뺀 수.
     없거나 취소하면 `doneStatus`를 다시 보인다(확인하는 동안 상태 줄에 "확인하는 중"을 썼다).
  3. 읽을 때의 `TextFileFormat`으로 `WriteAsync`. 실패한 문서는 세기만 하고 계속한다. 쓴 문서의 탭은 `DocumentViewModel.RefreshRewrittenTabAsync` —
     보이는 탭은 `ReloadActiveTabAsync`, 편집 중인 다른 탭은 버퍼를 읽은 내용으로 바꾸고(`ReplaceText`, 읽는 사이 입력이 있었으면 두기) `KnownMetadata`·`Format`을 맞춘다.
     보기 모드의 다른 탭은 보여 줄 때 다시 읽는다.
- **사용자 결정(2026-12-14):** 확인 범위 = 찾는 범위 폴더(전체 드라이브를 훑지 않는다), 묻고 고친다(말없이 고치지 않는다).
- **남긴 것:** `/`로 시작하는 주소와 원시 HTML의 `href`·`src`는 고치지 않는다. 찾는 범위 밖 문서는 확인하지 않는다. 읽고 쓰는 사이에 바깥에서 바뀐 문서는 덮어쓴다(확인 창이 떠 있는 동안).
- **테스트:** `LinkRewriterTests`(운영체제의 경로로 — Linux에서도 돈다), `MainViewModelLinkFixTests`(이름 바꾸기·옮기기·폴더, 취소, 고칠 것 없음, 저장 안 한 탭, 보이는 탭, 편집 탭, 쓰기 실패),
  `RecentListTests`·`NavigationHistoryTests`의 `Rebase_*`, `MainViewModelFoldersTests`의 펼침 유지 2개. `FakeFileOperations`는 옮긴 md 파일의 내용을 가지고 간다(`FakeTextFileCodec.Move`).

## 변경 이력

- 2026-11-17: 최초 작성 — 스택, 의존성(승인 3·요청 4), 구조, 렌더링 안 A/B, 셸 통합 레지스트리, 설정 스키마, PoC 6건, 테스트 전략.
- 2026-11-17: 테스트 패키지·FlaUI 승인, 패키지 버전 고정, E2E 프로젝트 구성 확정.
- 2026-11-17: PoC 6건 모두 통과 — 안 A 확정, `<base href>`를 문서 파일 URL로, CSP에 `script-src 'none'`, 줌 단축키는 앱이 처리, E2E 맨 앞 창 처리 방침, 테스트 명령 분리.
- 2026-11-17: Phase 2 구현 반영 — 실패를 결과 값으로 알리는 원칙(§4.1), 드라이브 확인 시간 제한·실패 격리(§7.1), 검색 실패·잘림 규칙(§7.2), 엄격 디코딩·`HasDecodingErrors`·CP949 대체 문자(§7.3), md 아닌 파일 인수(§9), `DriveReadyTimeout`(§12), 로그 보관·공유 쓰기(§13), 테스트 환경 주의점(§14.2).
- 2026-11-17: Phase 3 구현 반영 — 파이프라인 순서·한글 제목 id(§6.1), Core 구성과 `HtmlPageBuilder` → `DocumentUrlMapper`·`ViewerScriptBuilder` 분리, DOM clobbering 대응, 본문 `<base>` 무시(§6.2), 사용자 시작 탐색만 처리(meta refresh), `LinkClassifier` 분류 규칙·경로 안전 규칙(§6.4), 리소스 상수(§12), 단위 테스트 표(§14.1).
- 2026-11-17: Phase 4 리뷰 반영 — 트리 새로고침은 펼친 노드만 재사용(§7.1), 시작한 표시는 끝까지·컨트롤 세대 번호(§6.2), 늦은 실패 로그 수준·표시 뒤 밀린 문서 기록(§13), 테스트 표·결과·`HeldCall` 모드(§14.1·§14.2), 클릭 지점 가림 확인·PC 사용 중 E2E 실패(§14.3).
- 2026-11-17: Phase 4 구현 반영 — 실제 인터페이스(§4.1), 시작 흐름(§5), 원시 `<meta>` 글자 처리(§6.1), 루트마다 템플릿 재로드·표시 잠금·응답 시간 제한(§6.2), 컨텍스트 메뉴·`Ctrl+O` 확인(§6.3), meta refresh는 `IsUserInitiated=true`(§6.4), `ExternalLaunchPolicy`(§6.5), 트리 새로고침의 노드 재사용·늦은 읽기 무시(§7.1), WebView2 상수(§12), 복구 횟수 제한·늦은 실패 처리·전역 예외(§13), 단위 테스트 표·Phase 4 결과·`HeldCall`(§14.1·§14.2), E2E 입력 안전·요소 찾기·그림 색 확인·루트 전환·프로세스 복구 규칙(§14.3).
- 2026-11-17: 사용자 결정으로 md 목록 창을 트리에 합침 — 구조도·인터페이스(§4·§4.1), 시작·파일 열기 흐름(§5), 트리 자식 항목·화살표·새로고침의 파일 노드(§7.1), `MarkdownFileFinder` 삭제(§7.2), 상수 2개 삭제(§12), 단위·통합 테스트 표(§14.1·§14.2).
- 2026-11-17: 시작 창 맞춤·모니터별 DPI(§4.2 새로 씀, 구조도), 트리 `F5` 다시 선택이 필요한 이유·자동 스크롤 가로채기(§7.1), 설정 예시에서 목록 창 필드 삭제(§10), `WorkAreaFillRatio`(§12), 단위 테스트 표·가로 스크롤 E2E(§14.1·§14.3).
- 2026-11-17: 사용자 결정 — 배포를 자체 포함 포터블 exe·Inno Setup 설치 파일로 바꿈(§15·§15.1 새로 씀), 빌드 도구 Inno Setup 6(§2).
- 2026-11-17: csharp-reviewer 3차 반영 — `F5` 중 사용자 선택 유지·목록에 없는 노드는 다시 읽으면 빠짐·겹친 이동의 중복 노드 방지(§7.1), 매니페스트 지원 OS(§4.2), 테스트 표(§14.1), 배포 측정값·배치 파일 안전장치(§15.1).
- 2026-11-18: E2E 좌표와 배율 — 테스트 프로세스 Per-Monitor V2, DIP 거리에 배율, 누르기 전 행을 화면 안으로, 맨 앞 창 진단(§14.3).
- 2026-11-18: 배포 산출물 폴더에 사용법 매뉴얼 함께 복사(§15.1).
- 2026-11-18: Phase 5~10·즐겨찾기·문서 탭·자동 새로고침 설계(§17 새로 씀), 설정 형식에 즐겨찾기·탭(§10), 상수(§12).
- 2026-11-18: Phase 5~10 구현 반영(§17.9) — MainServices·SessionState, 편집 레이아웃, F5 편집 탭 다시 읽기, 창 닫기 지연, 감시 묶음, 폴더 셸 실행, 테마 준비 전 처리, E2E 설정 격리, 테스트 동기화 컨텍스트.
- 2026-11-18: csharp-reviewer HIGH 반영(§17.9) — 저장 중 입력 보존(`ITextBuffer.Version`), 창 닫기 확인 실패 시 창 유지·중복 닫기 무시, 접힌 폴더 재사용 시 하위 감시 해제.
- 2026-11-18: 사용자 지적 — 표 칸의 짧은 하이픈 단어를 줄 바꿈 없는 span으로 감쌈(§6.1).
- 2026-11-18: 리뷰 3종 반영(§17.9) — 큰 파일 취소 탭, 덮어쓰기 확인, 바깥 변경 경합·실패·충돌 1회, 탭 활성화 번호, 접힌 하위 감시, 즐겨찾기 재사용 키, 설정 항목별 읽기·GUID 임시 파일·flush·재등록 거절 항목, 셸 등록 상태·되돌림, 정규식 시간 제한, 테마 적용 번호·메뉴 DataContext. 반영하지 않은 지적과 이유.
- 2026-11-18: 사용자 요청 — 끌어다 놓아 열기 설계(§17.10), `AllowExternalDrop`(§6.3), PoC-7(§11), `MaxDroppedFiles`(§12).
- 2026-11-18: 사용자 결정 — MIT 라이선스(저작권자 SYONG), 제3자 구성 요소 표·고지 파일·배포본 포함 방법·exe 속성·"정보" 창(§15.2).
- 2026-11-21: E2E 환경 격리 — Debug 전용 `MDFILEVIEWER_E2E_WEBVIEW_DATA`(§17.9), Windows 앱 모드에 기대지 않는 테마 확인·문서 영역 위치 잡기·`SafeInput`(§14.3).
- 2026-11-22: `ThemeDictionaryTests`·`RepositoryPaths`(§14.1).
- 2026-11-22: E2E 샘플 폴더를 `%TEMP%`에서 레포 `tests\.e2e-samples`로 옮김, 실패 화면 남기기(§14.3).
- 2026-11-22: 자동 새로고침 뒤 선택 복원 기준을 `F5`와 같게 수정(§17.6), E2E `CrowdedFolderTests` 추가.
- 2026-11-22: Phase 12-1 — PoC-8(찾기 API) 결과(§11), `FindDebounce`(§12), §17.11 뷰어 안 찾기 설계.
- 2026-11-22: 10-6 — PoC-7 결과(뷰어 위 드롭은 창으로 오지 않음), `AllowExternalDrop=true` + `NewWindowRequested`를 드롭으로 넘김(§6.3·§11·§17.10), 놓은 순서 수정.
- 2026-11-22: 9-7 — 설치·제거 프로그램의 실행 중 확인(`AppMutex`, §15.1), `InstanceMutexName`(§12).
- 2026-11-22: Phase 12-2 — §17.12 목차 패널 설계, 목차 패널 너비 상수(§12).
- 2026-11-22: 코드 블록 구문 색상(01 F-22) — §2 `TextMateSharp`·`TextMateSharp.Grammars` 2.0.5 추가(Onigwrap 전이), §12 상수 3개, §15.2 고지 대상, §17.13 설계(두 단계 표시·분류 규칙·측정값).
- 2026-11-22: §17.13 리뷰 반영 — 2단계 결과를 화면의 본문과 비교해 다를 때만 교체, 블록 단위 실패 격리, 알려진 한계 2건.
- 2026-11-22: Phase 12-4 — §17.14 창 하나로 열기 설계(뮤텍스·파이프·요청 형식·맨 앞으로 올리기·E2E 격리), §9 넘기기, §10 `openInSingleWindow`, §12 상수 4개.
- 2026-11-22: Phase 12-5 — §17.15 릴리즈 노트(`release-notes.md`, `HelpWindow` 재사용, `ReleaseNotes`), §12 `ReleaseNotesFileName`.
- 2026-11-22: §17.14·§10 리뷰 반영 — 답한 요청은 반드시 넘김(답 직후 처리기 호출, 파이프 버퍼, Flush 없음), 창을 띄우지 못하면 받기 중단, 예상 밖 예외에도 받기 유지, `ISettingsStore.TryLoad()`.
- 2026-11-22: PoC-9(Mermaid) 결과(§11) — 스크립트를 끈 채 앱이 넣는 방식은 안 되고, 앱 폴더 스크립트만 허용하는 방식은 된다. 방식·도입은 미정.
- 2026-11-22: Phase 12-7 — Mermaid 도입. §2 내장 라이브러리(`mermaid` 11.17.2, 12.x는 ELK·EPL 때문에 제외), §6.2·§6.3·§6.5 스크립트 허용 범위(`IsScriptEnabled=true`, `script-src https://appassets.example`), §11 PoC-9 갱신, §12 상수, §15.2 고지, §17.16 설계·확인 결과·한계.
- 2026-11-22: §17.16 보안 리뷰 반영 — 보안 경계(CSP)와 `strict`의 실제 동작, 재현해 본 지적과 결과, 반영·미반영 항목.
- 2026-11-23: §15.1·§17.14 — 이름 있는 뮤텍스를 열지 못해도 시작이 실패하지 않게 함(`NamedMutex.TryOpen`), 알려진 한계 1건.
- 2026-11-23: §17.17 인쇄, PDF·HTML로 내보내기(F-26) — 항상 밝은 테마(인쇄용 색 + 밝은 그림 사본), 준비 폴링, 그리기 직렬화, HTML 만들기와 CSP, PoC-10 결과, §12 `MaxEmbeddedImageBytes`.
- 2026-11-23: §17.17 — 어두운 테마에서 PDF 여백이 어둡게 찍히던 문제(뷰어 기본 바탕색) 수정.
- 2026-11-23: §13 — 끝나는 중에 난 예외는 알리지 않고 프로세스를 끝낸다(`ShutdownMonitor`). 설치가 멈춘 사례의 원인과 수정.
- 2026-11-24: §17.18 트리에서 파일 관리(F-27) — 이름 규칙, `IFileOperations`, 입력 대화상자, 휴지통 판단과 삭제 순서, §12 `MaxFileNameLength`. §15.1 설치 화면의 탐색기 메뉴 등록 작업과 `Korean.custom.isl`.
- 2026-11-24: §17.19 편집기 서식·바꾸기(F-28) — `MarkdownFormatter`·`TextSearch`, 편집기 키 처리(AvalonEdit 기본 키 확인 결과), 찾기·바꾸기 줄이 `SearchPanel`을 대신함, §12 `MaxHeadingLevel`.
- 2026-11-24: §17.19 찾기의 형광펜 강조 — 편집기 `SearchHighlightRenderer`, 미리보기 CSS Custom Highlight(`IViewerHost.SetTextHighlightAsync`), 토큰 `Find.Highlight`.
- 2026-11-25: 파일 열기(`NavigateToFileAsync`)가 문서 열기와 트리 펼치기를 함께 진행한다 — 폴더 존재는 `MainServices.DirectoryExists`로 먼저 확인. 미리보기 형광펜은 칠할 것도 지울 것도 없으면 스크립트를 보내지 않는다(§17.19). 측정은 05 14-4.
- 2026-11-25: §13 — 창을 닫은 뒤 프로세스가 남는 문제(종료 마지막 단계의 멈춤) 재현과 처리: `ProcessTerminator`, `ShutdownWatchdog`, 시작·종료 로그 보강.
- 2026-11-25: §17.20 그림 붙여넣기(F-29) — `ImageLinks`, `IFileOperations.CopyFile`·`WriteFile`, 붙이기 키를 편집기보다 먼저 받는 이유.
- 2026-11-26: §6.2 첫 문서 준비 — `MarkdownRenderer.WarmUp`, `WebViewHost.PreloadTemplateAsync`, `App.PrepareFirstDocumentAsync`.
- 2026-11-26: §14.3 E2E가 탐색기 메뉴 재등록 확인 창을 미리 거절한다(`AppSession.DeclineShellReregistration`).
- 2026-11-26: §17.1 변경 여부를 알리는 시점 — `AvalonTextBuffer`가 `UndoStack.IsOriginalFile` 변경도 알린다.
- 2026-11-26: §17.21 빠른 열기·폴더 안 내용 검색, §17.22 뒤로·앞으로, §17.23 `Enter`로 목록 이어 쓰기 (01 F-30~F-33).
- 2026-11-26: §17.21 도구 폴더 제외·폴더 수 상한·`SearchScopeFolder`, §17.22 문서 영역 위의 마우스 버튼(`viewer.js` → 탐색 가로채기).
- 2026-11-26: 코드 리뷰 반영 — §17.21 검색 범위 유지·칠의 주인·전환 칸 `Checked`·포커스 줄 `Enter`, §17.22 기록 위치를 옮기는 시점.
- 2026-11-26: §17.21 내용 검색의 실제 모양 — `FolderSearchUpdate`, 찾은 곳 하나가 결과 한 줄, `SearchViewModel.Rows`, 칠을 지우는 시점.
- 2026-11-26: 3차 코드 리뷰 반영 — §17.28 표 넣기가 표·코드 울타리를 피함, 백틱 울타리 판정; §17.27 다시 읽을 때 표시를 이어 감.
- 2026-11-26: §17.26 편집기 → 미리보기 줄 단위 스크롤 동기화(`SyncScrollAsync`, `syncToLine`), §17.27 목차가 읽는 곳을 따라가기(`GetReadingPositionAsync`, `OutlineViewModel.ActiveHeading`), §17.28 표 편집 도우미(`TableEditor`) (01 F-36~F-38). §17.1 스크롤 동기화 고침.
- 2026-11-26: 2차 코드 리뷰 반영 — §17.24 존재 확인과 폴더 훑기를 함께, 여러 창의 기록 잇기, `PathScope`; §17.25 줄 번호 순서를 가정하지 않음.
- 2026-11-26: §17.24 최근 문서·최근 폴더(`RecentList`, `AppSettings.Recent`), §17.25 검색 결과의 줄로 이동(`data-line`, `ScrollToLineAsync`) (01 F-34·F-35).
- 2026-11-26: §17.19 코드 버튼이 여러 줄·빈 줄에서 코드 블록을 넣음(`MarkdownFormatter.Code.cs`, `Apply`의 `newLine` 인수).
- 2026-11-26: §17.29 코드 블록 언어 고르기(F-39), §17.30 편집기 글꼴 크기(F-40), §17.31 단어 단위·정규식 찾기(F-41), §17.32 번호 다시 매기기(F-42). §10 `editor.fontSize`, §12 상수 5개.
- 2026-11-26: §17.19 코드 버튼을 인라인 전용으로(`SpansLines`, `Apply`의 `newLine` 뺌), §17.29 `RemoveCodeBlock`·"코드 블록 풀기".
- 2026-11-26: §17.33 폴더 관리(F-43), 옮기기·복사(F-44), 탭 순서(F-45) — `IFileOperations`에 `IsFolder`·`CreateFolder`·`CopyFolder`, `Rename`·`Delete`가 폴더도 맡음.
- 2026-11-30: §8.5 md 파일 연결(`FileAssociationService`, `IRegistryAccess.DeleteValue`, `ShellChangeNotifier`), §9 `--associate`/`--unassociate`, §12 상수 2개, §14 테스트 표, §15.1 설치 작업 `mdassoc`(기본 꺼짐)과 제거 시 해제 (01 F-46). 리뷰 반영 — 되돌리기 실패를 원래 실패와 묶어 알림, 다시 등록 실패는 되돌리지 않음, 낡은 이전 기본값 지우기.
- 2026-12-04: §17.6 접었다 다시 펼치면 다시 읽기(`MarkNeedsReloadOnExpand`), 탐색 패널 머리의 새로고침 버튼 (01 F-02·F-18).
- 2026-12-04: §15.3 CI와 자동 배포 — PR·main 빌드·Core 테스트, main에서 새 버전이면 설치 파일·매뉴얼을 GitHub Release로 (사용자 결정).
- 2026-12-05: §17.33 감시를 멈춘 채 옮기기·이름 바꾸기·지우기(`TryFileOperationUnwatched`, `SuspendWatchingInside`·`ResumeWatching`) — 리뷰 HIGH, 실제 디스크에서 재현.
- 2026-12-05: §17.33 리뷰 MEDIUM 반영 — 큰 파일 작업을 STA 스레드에서(`RunFileWork`·`StaWorker`·작업 중 막기), 휴지통 보내기를 `ShellRecycleBin`(영구 삭제 경고), 잡아 둔 경로 따라가기. §17.31 정규식 시간 초과 알리기·모두 바꾸기 중단.
- 2026-12-05: §17.11·§17.12 코드 리뷰 반영 — 찾기: 표시 중 다시 찾기 실패를 표시 실패로 번지지 않게(HIGH), 시작 실패 뒤 다시 찾기, 요청 번호, 읽기 시작 때 옛 개수 지움. 목차: 본문 안에서 앵커 먼저 찾기, 다시 읽은 뒤 읽던 절 알림, 자동 링크·글자 없는 제목. LOW 6건 기록.
- 2026-12-05: 트리 자동 스크롤 — 선택을 맞춘 뒤 앱이 한가해질 때 한 번 더 맞춘다(가상화 패널의 늦은 재측정이 고른 행을 화면 밖으로 밀던 간헐 결함, 05 11-8).
- 2026-12-06: §17.34 알림 상자·코드 복사 단추·글자 수·편집 내용 백업(01 F-47~F-50), §12 상수 3개.
- 2026-12-06: §17.34 성능 기준 반영 — 복사 단추 하나를 옮겨 쓰기(본문 DOM을 고치지 않음), 글자 수는 표시 뒤·한 번에 하나, 측정값. 리뷰 반영(종료 순서·대기 상한, 되살린 뒤 즉시 백업, Keep 실패 보존, 빈 세션 정리, innerText). §12 `RecoveryShutdownWait`.
- 2026-12-08: §17.35 탭 이름 바꾸기·탭을 새 창으로(`--new-window`·`--at`)·그림 크게 보기 (01 F-51~F-53), §9 명령줄.
- 2026-12-08: §17.35 코드 리뷰 반영(DWM 창 틀, `Esc` 끌기 취소, 떼어 낸 창 자리, 다시 고르기 범위, 크게 보기 이벤트).
- 2026-12-08: §17.35 크게 보기 확대·축소(transform, 휠·끌기·더블클릭).
- 2026-12-08: §17.36 탭을 오갈 때 보던 곳 유지(01 F-54).
- 2026-12-08: §17.36 코드 리뷰 반영(시간 한도, 마지막 클릭, 한 번 쓰고 지우기, 숨긴 블록, 이분 탐색, 따라가기 정리).
- 2026-12-14: §17.19 보완(여러 문단 서식, `_`·`__`·링크 벗기기, 코드 블록 판정, 같은 번호 목록), §17.37 이름 바꾸기·옮기기 뒤 따라가기와 링크 고치기(01 F-55).
