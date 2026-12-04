# 04. 규칙 — 어떤 규칙으로 만드는가

## 1. 폴더 구조

아래 구조는 Phase 1에서 만든다. 구조를 바꿔야 하면 사용자 승인을 먼저 받는다.

```
MDFileViewer/
├── .claude/                        # 프로젝트 문서 (00~05, History.txt)
├── src/
│   ├── MDFileViewer/               # WPF 앱 → MDFileViewer.exe
│   │   ├── App.xaml(.cs)           # 구성 루트, 인수 처리, 전역 예외 처리, 설정 읽기·저장
│   │   ├── App.Shell.cs            # 탐색기 메뉴·md 파일 연결 등록·해제, 도움말 창, 정보
│   │   ├── Properties/PublishProfiles/  # 발행 프로필 win-x64-singlefile(포터블)·win-x64-folder(설치 파일)
│   │   ├── AppPaths.cs             # %LOCALAPPDATA% 아래 로그·WebView2 폴더, 리소스 폴더 경로
│   │   ├── app.manifest            # 모니터별 DPI(Per-Monitor V2), 실행 수준 asInvoker (02 §4.2)
│   │   ├── Views/                  # MainWindow(.Editing·.Formatting·.Replace·.Menus·.Drop·.Find·.Outline 부분 파일), HelpWindow, 대화상자(MessageDialog, TextInputDialog)
│   │   ├── Controls/               # MarkdownView(WebView2 래퍼), 변환기. 편집기(AvalonEdit)는 MainWindow에 직접 둔다
│   │   ├── Services/               # ThemeService, SystemThemeSource, DialogService, ShellLauncher, WebViewHost(.Find·.Output 부분 파일), WindowFitter,
│   │   │                           # AvalonTextBuffer(탭 편집 버퍼), MarkdownHighlighting(xshd 읽기), ShellChangeNotifier(파일 연결 변경 알림)
│   │   ├── Themes/                 # Light.xaml, Dark.xaml(색상 토큰), Controls.xaml(공통 스타일)
│   │   ├── Highlighting/           # Markdown-Light.xshd, Markdown-Dark.xshd
│   │   └── Assets/                 # 앱 아이콘
│   └── MDFileViewer.Core/
│       ├── Abstractions/           # IViewerHost, IDialogService, IShellLauncher, IRegistryAccess …
│       ├── Models/                 # record 모델
│       ├── Mvvm/                   # ObservableObject, RelayCommand, AsyncRelayCommand
│       ├── Services/               # 파일·렌더링·설정·셸 통합·로그
│       ├── ViewModels/
│       ├── Resources/              # viewer.html, viewer.css, help.md (출력 폴더로 복사)
│       ├── AppConstants.cs         # 이름 있는 상수 (02 §12)
│       ├── UiText.cs               # 화면 문구 (03 §10). E2E도 같은 상수로 비교한다
│       └── DisplayFormat.cs        # 크기·시각·인코딩·줄 끝 표기
├── tests/
│   ├── MDFileViewer.Core.Tests/    # src/MDFileViewer.Core 폴더 구조를 그대로 따른다
│   └── MDFileViewer.E2ETests/      # FlaUI(UIA3) UI 자동화 E2E
├── docs/
│   └── manual.md                   # 사용법 매뉴얼(사용자용, 2026-11-18). 개발 문서는 .claude/에 둔다
├── .github/workflows/ci.yml        # CI·자동 배포 (02 §15.3, 2026-12-04 사용자 요청으로 추가)
├── installer/
│   ├── setup.iss                   # Inno Setup 설치 파일 스크립트 (02 §15.1). ASCII만
│   └── Korean.custom.isl           # 스크립트가 더하는 한글 문구 [CustomMessages]. UTF-8 BOM (02 §15.1)
├── publish-portable.bat            # 포터블 exe 만들기 → ReleasePortable\ (커밋 제외)
├── publish-setup.bat               # 설치 파일 만들기 → ReleaseSetup\ (커밋 제외)
├── Directory.Build.props           # 공통 빌드 속성, 버전(<Version>, 02 §15.1)
├── .editorconfig
├── .gitignore
├── MDFileViewer.slnx                # 솔루션 (.NET 10 SDK 기본 형식)
├── LICENSE                       # MIT 라이선스 원문 (02 §15.2, 2026-11-18)
├── THIRD-PARTY-NOTICES.txt       # 배포본에 들어가는 제3자 구성 요소의 라이선스 원문 (02 §15.2)
└── README.md                     # 소개·설치·빌드 방법 (GitHub 첫 화면)
```

- `Resources/`의 파일은 `CopyToOutputDirectory`로 출력 폴더에 복사하고, WebView2 가상 호스트(`appassets.example`)로 매핑한다.

## 2. 명명 규칙 (C#)

.NET 표준 명명 관례를 따른다. 전역 공통 규칙은 상수를 `UPPER_SNAKE_CASE`로 쓰라고 하지만,
C# 규칙(`rules/ecc/csharp`)이 ".NET 관례를 따른다"고 정하고 있고 언어별 규칙이 우선하므로 상수도 PascalCase로 쓴다.

| 대상 | 규칙 | 예 |
|------|------|----|
| 타입, 메서드, 속성, 이벤트 | PascalCase | `FolderTreeService`, `GetChildrenAsync`, `IsDirty` |
| 인터페이스 | `I` + PascalCase | `IViewerHost` |
| 비동기 메서드 | `Async` 접미사 | `SaveAsync` |
| private 필드 | `_camelCase` | `_settingsStore` |
| 지역 변수, 매개변수 | camelCase | `cancellationToken` |
| 상수, `static readonly` | PascalCase | `PreviewDebounceMilliseconds` |
| bool | `Is`/`Has`/`Can`/`Should` 접두 | `HasSubfolders`, `CanSave` |
| ViewModel | `<이름>ViewModel` | `DocumentViewModel` |
| XAML `x:Name` | PascalCase, 역할이 드러나게 | `FolderTree`, `DocumentView` |
| 색상 리소스 키 | `Color.` / `Brush.` + 03의 토큰 이름 | `Brush.Surface.Chrome` |
| 테스트 클래스 | `<대상>Tests` | `LinkClassifierTests` |
| 테스트 메서드 | `메서드_조건_기대결과` (영어) | `Classify_RelativeMarkdownLink_ReturnsMarkdownFile` |

- 파일 하나에는 주 타입 하나를 두고, 파일 이름을 타입 이름과 같게 한다.

## 3. 코드 스타일

### 3.1 프로젝트 설정 (`Directory.Build.props`)

- `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- 커밋 전에 `dotnet format`으로 정리한다.

### 3.2 작성 규칙

- 네임스페이스는 파일 범위(`namespace X;`)로 쓴다. 공개·내부 API에는 접근 한정자를 명시한다.
- 상속을 위해 만든 클래스가 아니면 `sealed`로 둔다.
- **불변성:** 모델은 `record`와 `init`으로 만들고, 컬렉션은 `IReadOnlyList<T>`로 내보낸다. 입력 객체를 그 자리에서 바꾸지 않고 `with`로 새 값을 만든다.
- **비동기:** `.Result`·`.Wait()`를 쓰지 않는다. 공개 비동기 API는 `CancellationToken`을 받는다.
  `async void`는 이벤트 처리기에서만 쓰고, 안에서 예외를 잡아 로그와 사용자 알림으로 넘긴다.
  예외: `AsyncRelayCommand.Execute`(`ICommand`는 void만 허용)는 작업을 `async void` 도우미로 기다린다. 작업 안의 예외는 생성자로 받은
  오류 처리기로 넘기고, 오류 처리기 자신이 던진 예외만 호출한 UI 스레드에서 다시 던져 전역 예외 처리(4-8)로 가게 한다.
  `AsyncRelayCommand`의 `IsRunning`·`Cancel`은 UI 스레드에서만 쓴다.
  예외: Debug 빌드의 E2E 강제 예외 도우미(`App.ForceUnobservedTaskCollection`)는 기다릴 호출자가 없는 디스패처 작업이라 `async void`를 쓴다.
- **디스패처:** 결과를 기다리지 않고 UI 스레드에 일을 넘길 때는 `Dispatcher.BeginInvoke`를 쓴다. `InvokeAsync`는 안에서 난 예외를
  돌려준 작업에 담아, 아무도 그 작업을 기다리지 않으면 전역 예외 처리(로그·오류 창)를 건너뛴다(2026-11-17 확인, 02 §13).
  결과나 완료를 `await`할 때만 `InvokeAsync`를 쓴다.
- **늦게 끝난 요청:** 새 요청이 이전 요청을 취소하는 흐름에서는 `catch (OperationCanceledException) when (token.IsCancellationRequested)` 다음에
  `catch (Exception) when (token.IsCancellationRequested)`를 두어, 취소에 반응하지 않고 늦게 실패한 이전 요청이 새 결과를 덮지 않게 한다
  (정보 로그만 남긴다, 02 §13).
- **App의 `using`:** WPF 프로젝트의 암시적 using에는 `System.IO`가 없다(`System.Windows.Shapes.Path`와 이름이 겹치기 때문). 파일 경로를 쓰는
  App 코드는 `using System.IO;`를 명시한다.
- **UI 스레드:** 파일·레지스트리 접근과 렌더링 준비는 UI 스레드 밖에서 하고, ViewModel 속성 갱신은 UI 스레드에서 한다.
- **크기:** 함수는 50줄 이하, 파일은 800줄 이하(보통 200~400줄), 중첩은 4단계 이하. 조건이 쌓이면 이른 반환을 쓴다.
- **매직 넘버 금지:** 의미 있는 값은 `AppConstants`(02 §12)에 이름 있는 상수로 둔다.
- **오류 처리:** 예외를 조용히 삼키지 않는다. 예상한 실패는 사용자 문구로 바꾸고, 예상 못 한 실패는 로그와 오류 대화상자로 넘긴다.
- **디버그 출력:** `Debug.WriteLine`·`Console.WriteLine`을 남기지 않는다. 기록이 필요하면 `IAppLogger`를 쓴다.
- **시크릿:** 소스에 키·토큰·비밀번호를 넣지 않는다(이 앱은 시크릿이 없다).

### 3.3 주석

- 주석은 한국어로 "왜"를 적는다. 코드가 하는 일을 되풀이하지 않는다.
  - 좋음: `// %1은 폴더 배경에서 비어 들어오므로 %V를 쓴다`
  - 나쁨: `// 경로를 설정한다`
- Core의 공개 API에는 XML 문서 주석(`///`)을 단다.

## 4. 인코딩과 줄 끝

| 파일 | 인코딩 | 줄 끝 |
|------|--------|-------|
| `.cs`, `.xaml`, `.csproj`, `.props`, `.xshd`, `.json`, `.html`, `.css` | UTF-8 (BOM 없음) | CRLF |
| 문서 `.md`, `History.txt` | UTF-8 (BOM 없음) | 규칙 없음 |
| `.manifest`, `.pubxml` | UTF-8 (BOM 없음) | CRLF |
| `.bat`, `.cmd` | CP949(ANSI) | CRLF, 주석은 영어. 화면 문구(`echo`)는 한국어 — `chcp 949`로 맞춘다 |
| `.iss` (Inno Setup) | ASCII만 (주석도 영어) | CRLF — Inno Setup은 BOM 없는 파일을 ANSI로 읽으므로 한글을 넣지 않는다. 한국어 설치 화면은 `Korean.isl`이 맡는다 |

- `.editorconfig`에 위 규칙과 들여쓰기(C#·XAML 공백 4칸, 프로젝트 파일·XML·JSON·HTML·CSS 2칸)를 적는다.
- 파일 쓰기 도구로 C# 문자열에 ` ` 같은 유니코드 이스케이프를 쓰면 실제 문자로 저장될 수 있다(2026-11-17, U+2028이 컴파일 오류를 냄).
  보이지 않는 문자·줄 구분 문자는 `char.ConvertFromUtf32(0x2028)`처럼 코드 값으로 만든다.
- `dotnet new` 템플릿은 BOM이 붙은 파일을 만들므로, 템플릿으로 만든 파일은 BOM을 지우고 CRLF로 맞춘다.
- 파일 쓰기 도구로 새로 만든 파일은 LF로 저장될 수 있다(2026-11-17 확인). 새 파일을 만든 뒤 CRLF·BOM 없음을 확인한다.
- CRLF 파일을 셸의 한 줄 치환(perl·sed·인라인 python)으로 고치면 역슬래시·따옴표가 든 줄에서 조용히 실패하거나 역슬래시가 사라졌다
  (2026-11-17, `@"하위\sub.md"`가 `@"하위sub.md"`로 바뀜). 경로·이스케이프가 든 줄은 편집 도구로 고치고, 고친 뒤 해당 줄을 다시 확인한다.

## 5. Git

- **현재 상태:** 2026-11-17 `git init`, 기본 브랜치 `main`(첫 커밋 `739459f`). 원격 저장소 `origin` =
  `https://github.com/SYONGSYONG/MDFileViewer`(공개, 2026-11-18 연결). 공개 저장소이므로 문서·로그·테스트에 개인 경로·계정·이메일을 적지 않는다.
- **브랜치:** `main`은 항상 빌드·테스트가 통과하는 상태를 유지한다. 작업은 `feature/<요약>`, `fix/<요약>`에서 한다.
- **커밋 메시지:** `<type>: <설명>` — type은 `feat`, `fix`, `refactor`, `docs`, `test`, `chore`, `perf`, `ci`. 설명은 한국어로 쓴다.
- **커밋·푸시:** 사용자가 요청할 때만 한다.
- **배포(2026-12-04):** main에 버전을 올린 커밋이 들어가면 CI가 GitHub Release를 만든다(02 §15.3). 버전을 올릴 때는 `Directory.Build.props`의 `<Version>`과
  `release-notes.md`의 `## <버전>` 절을 같은 커밋에 넣는다. 버전을 올리지 않은 머지는 배포하지 않는다.
- **`.gitignore`:** `bin/`, `obj/`, `publish/`, `.vs/`, `*.user`, `TestResults/`, 커버리지 보고서, `.claude/settings.local.json`,
  배포 산출물 `ReleasePortable/`·`ReleaseSetup/`. 템플릿이 `*.pubxml`을 제외하므로 앱의 발행 프로필만 예외로 넣는다.
  `.claude/` 안의 문서(00~05, History.txt)는 커밋한다.

## 6. 테스트 작성 규칙

- `tests/` 구조는 `src/`를 그대로 따른다.
- 테스트 본문은 Arrange-Act-Assert 순서로 쓰고 `// Arrange`, `// Act`, `// Assert` 주석으로 나눈다.
- 테스트 이름은 구현이 아니라 동작을 말한다.
- 파일 시스템 테스트는 테스트마다 임시 폴더(`TempDirectory`, `%TEMP%\MDFileViewer.Tests\`)를 만들고 `Dispose`에서 지운다.
  정리 실패는 삼키지 않고 테스트 실패로 드러낸다(남은 폴더가 다음 실행을 오염시키지 않게). 정션은 비재귀로 먼저 지운다(02 §14.2).
- 접근 거부 테스트는 `FolderAccessDenial`로 거부 ACL을 걸고 끝나면 되돌린다. 이 도우미는 먼저 프로세스의 백업·복원 권한을 끈다
  (Git Bash에서 실행하면 켜져 있어 ACL이 무시된다, 02 §14.2). 테스트는 Git Bash와 PowerShell 양쪽에서 통과해야 한다.
- 시험 프로젝트에 넣는 표본(손상 바이트, 플랫폼 동작)은 추측하지 말고 실제로 실행해 확인한 뒤 확인 날짜를 주석에 적는다.
- 레지스트리 테스트는 테스트 전용 루트(02 §8.4)만 쓰고 끝나면 지운다.
- 실제 사용자 설정(`%APPDATA%\MDFileViewer`)과 실제 탐색기 메뉴 키는 테스트에서 건드리지 않는다. 경로와 루트는 생성자로 주입한다.
- 테스트끼리 상태를 공유하지 않는다. 실제 시간이 지나기를 기다리는 단언을 쓰지 않는다.
  디바운스처럼 시간에 기대는 코드는 BCL의 `TimeProvider`를 주입받고, 테스트에서는 직접 만든 가짜 `TimeProvider`로 시간을 흘려보낸다.
- 테스트용 가짜 구현은 테스트 프로젝트의 `Fakes/`에 둔다.
- 늦게 끝나는 호출은 `HeldCall<T>`로 재현하고(취소에 반응할지 고른다), 호출이 실제로 시작된 뒤(`WaitUntilStartedAsync`) 다음 요청을 보낸다(02 §14.2).
  가짜의 전역 관문을 걸었다가 바로 푸는 방식은 앞에 `Task.Run`이 있으면 관문이 적용되지 않는다(2026-11-17 리뷰 지적).
- 새 요청에 밀린 늦은 실패는 `AppLoggerExtensions.LogSupersededFailure`로 남긴다(입출력·권한은 정보, 그 밖은 예외째 경고).
- **E2E 입력 안전(02 §14.3):** 입력을 보내기 전에 앱 창을 맨 앞으로 올리고(`BringToForeground`), 클릭 직전에 다시 맨 앞인지·누를 점이
  앱 창 안인지·그 점을 다른 창이 덮지 않았는지(`IsPointOnApp`) 확인한다. 아니면 입력을 보내지 않고 실패시킨다. 입력 없이 되는 조작은 UIA 패턴으로 한다.
  입력 E2E는 PC를 쓰지 않을 때 돌린다 — 쓰는 중이면 안전 장치 때문에 실패한다.
  UIA 좌표는 물리 픽셀이다 — 요소 안의 거리를 DIP로 정했으면 `AppSession.DpiScale`을 곱하고, 행을 누르기 전에는 `ScrollIntoView`로 화면 안에 들인다(02 §14.3).
  대화상자는 `OwnedWindows`, 문서 링크는 `FindLink`로 찾는다. 테스트가 끝내는 프로세스는 앱의 자식(`ProcessTree`)으로만 좁힌다.
- **잘못된 이유로 통과하지 않는지 확인:** 화면 결과(그림 표시 등)를 보는 E2E와 경합을 재현하는 단위 테스트는, 처음 쓸 때 고친 코드를 잠시
  되돌리거나 일부러 깨서 테스트가 실패하는지 한 번 확인한다(2026-11-17, 같은 드라이브 관리 공유로는 루트 전환 검사가 실패하지 않아 다른 드라이브로 바꿈).
- Debug 빌드 전용 시험 장치(예: `MDFILEVIEWER_E2E_FAULT`)는 `[Conditional("DEBUG")]`나 `#if DEBUG`로 Release 빌드에서 빠지게 한다.

## 7. 의존성 추가 절차

1. 02 §2 표에 패키지·용도·대안을 "승인 요청"으로 적는다.
2. 사용자 승인을 받는다.
3. 설치하고 버전을 고정한 뒤 표의 상태를 "승인"으로 바꾼다.

## 8. 문서 규칙

- 모든 문서는 한국어로 쓴다. 코드 식별자, 경로, 명령어, 고유명사는 원형을 유지한다.
- 코드와 같은 변경에서 관련 문서를 고치고, 그 문서 아래 "변경 이력"에 날짜와 한 줄 요약을 남긴다.
- 작업 이력은 `.claude/History.txt`에 `[YYYY-MM-DD HH:MM] / Q: / A:` 형식으로 남긴다.
- `05-tasks.md`의 ✅는 검증이 실제로 통과한 뒤에만 표시한다.

## 변경 이력

- 2026-11-17: 최초 작성 — 폴더 구조, C# 명명·스타일, 인코딩, Git, 테스트·의존성·문서 규칙.
- 2026-11-17: Phase 1 반영 — 솔루션 파일 `MDFileViewer.slnx`, E2E 폴더 확정, XAML 들여쓰기·템플릿 BOM 처리 규칙.
- 2026-11-17: Phase 2 반영 — `AsyncRelayCommand`의 `async void` 예외(§3.2), Git 현재 상태(§5), 임시 폴더 정리·접근 거부 테스트·표본 확인 규칙(§6).
- 2026-11-17: Phase 3 반영 — `.html`·`.css` 인코딩·줄 끝·들여쓰기, 유니코드 이스케이프 주의(§4).
- 2026-11-17: Phase 4 리뷰 반영 — `HeldCall` 취소 반응 선택·전역 관문 주의·늦은 실패 로그 도우미, E2E 클릭 지점 가림 확인·PC 사용 중 실행 금지(§6).
- 2026-11-17: Phase 4 반영 — 폴더 구조에 `AppPaths`·`UiText`·`DisplayFormat`·`MessageDialog`(§1), E2E 도우미 `async void` 예외·`BeginInvoke` 규칙·늦은 실패 처리·App의 `using System.IO`(§3.2), 새 파일 줄 끝·셸 치환 주의(§4), `HeldCall`·E2E 입력 안전·일부러 깨서 확인·Debug 전용 시험 장치(§6).
- 2026-11-17: 트리 통합 반영 — 명명 표의 예시를 지운 타입(`MarkdownFileFinder`·`FileListViewModel`) 대신 남은 타입으로 바꿈.
- 2026-11-17: 폴더 구조에 `app.manifest`, App `Services/`에 `WindowFitter` 추가(§1).
- 2026-11-17: 사용자 결정 — 배포 스크립트 구조(`publish-*.bat`, `installer/setup.iss`, 발행 프로필) 추가(§1), `.manifest`·`.pubxml`·`.iss` 인코딩과 배치 파일 화면 문구(§4), 배포 산출물 `.gitignore`(§5).
- 2026-11-18: E2E 좌표 규칙 — DIP 거리에 배율, 누르기 전 `ScrollIntoView`(§6).
- 2026-11-18: 폴더 구조에 `docs/manual.md`(사용자 결정)·README 설명(§1), 원격 저장소와 공개 저장소 주의(§5).
- 2026-11-18: 사용자 결정 — 폴더 구조에 `LICENSE`·`THIRD-PARTY-NOTICES.txt` 추가(§1).
- 2026-11-18: §1 폴더 구조에 Phase 5~10 파일 반영(App.Shell.cs, MainWindow 부분 파일, 편집기는 MainWindow에 직접, App Services 추가분).
- 2026-11-22: §1 폴더 구조에 찾기 부분 파일(`MainWindow.Find.cs`, `WebViewHost.Find.cs`) 반영.
- 2026-11-22: §1 폴더 구조에 `MainWindow.Outline.cs` 반영.
- 2026-11-23: §1 폴더 구조에 `WebViewHost.Output.cs` 반영.
- 2026-11-24: §1 폴더 구조에 `TextInputDialog`, `installer/Korean.custom.isl`(UTF-8 BOM — `setup.iss`의 ASCII 규칙을 지키기 위한 한글 문구 파일) 반영.
- 2026-11-24: §1 폴더 구조에 `MainWindow.Formatting.cs`·`MainWindow.Replace.cs` 반영.

- 2026-11-30: §1 폴더 구조에 `ShellChangeNotifier`, `App.Shell.cs` 설명에 md 파일 연결 반영 (01 F-46).
- 2026-12-04: §1 `.github/workflows/ci.yml`, §5 배포 규칙(버전을 올린 커밋이 배포 신호) 추가.
