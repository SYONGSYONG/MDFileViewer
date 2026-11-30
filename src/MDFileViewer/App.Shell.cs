using System.IO;
using System.Reflection;
using System.Security;
using System.Windows;
using MDFileViewer.Core;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.ViewModels;
using MDFileViewer.Services;
using MDFileViewer.Views;
using Microsoft.Web.WebView2.Core;

namespace MDFileViewer;

/// <summary>
/// 탐색기 메뉴 등록·해제(01 F-13), md 파일 연결 등록·해제(01 F-46), 도움말 창(01 F-12), 릴리즈 노트 창(01 F-24), 정보(03 §3) — 메인 창 툴바·`⋯`·`F1`과 명령줄에서 쓴다.
/// </summary>
public partial class App
{
    // 정보·도움말에 보이는 버전은 major.minor.patch(배포 배치 파일의 버전 형식, 02 §15.1)
    private const int DisplayedVersionFieldCount = 3;
    private const string UnknownVersion = "0.0.0";
    private const string UnknownRuntimeVersion = "-";

    private static readonly BundledDocument HelpBundle =
        new(HelpDocument.DefaultPath, UiText.HelpWindowTitle, "HelpWindow", UiText.HelpContentsName, "도움말");

    private static readonly BundledDocument ReleaseNotesBundle =
        new(ReleaseNotes.DefaultPath, UiText.ReleaseNotesWindowTitle, "ReleaseNotesWindow", UiText.ReleaseNotesContentsName, "릴리즈 노트");

    // 문서마다 창은 하나만 둔다
    private readonly Dictionary<BundledDocument, HelpWindow> _documentWindows = [];

    /// <summary>앱 버전(정보·도움말). 어셈블리 버전의 앞 세 자리.</summary>
    private static string AppVersion => Assembly.GetExecutingAssembly().GetName().Version?.ToString(DisplayedVersionFieldCount) ?? UnknownVersion;

    private static ShellIntegrationService CreateShellIntegration() =>
        new(new RegistryAccess(RegistryAccess.ClassesRoot));

    private void WireWindowRequests(MainWindow window, MainViewModel viewModel, IShellLauncher shell)
    {
        window.RegisterShellRequested += (_, _) => ChangeShellMenu(isRegister: true, window, isSilent: false);
        window.UnregisterShellRequested += (_, _) => ChangeShellMenu(isRegister: false, window, isSilent: false);
        window.AboutRequested += (_, _) => ShowAbout(window);
        window.HelpRequested += (_, _) => ShowBundledDocument(HelpBundle, window, viewModel, shell);
        window.ReleaseNotesRequested += (_, _) => ShowBundledDocument(ReleaseNotesBundle, window, viewModel, shell);
    }

    // 버튼·단축키 처리기에서 시작하므로 기다릴 호출자가 없다(04 §3.2 예외) — 예외는 모두 여기서 잡는다
    private async void ShowBundledDocument(BundledDocument document, Window owner, MainViewModel viewModel, IShellLauncher shell)
    {
        try
        {
            await ShowBundledDocumentAsync(document, owner, viewModel, shell);
        }
        catch (Exception exception)
        {
            _logger.Error($"{document.LogName} 창을 열지 못했습니다.", exception);
            ShowUnexpectedError();
        }
    }

    /// <summary>
    /// 창을 띄우지 않고 끝나는 요청(탐색기 메뉴·md 파일 연결의 등록·해제)이면 처리하고 종료 코드를 돌려준다 (02 §9). 아니면 <c>null</c>.
    /// </summary>
    private int? RunRegistrationRequest(CommandLineParseResult parsed)
    {
        bool? isChanged = parsed.Request switch
        {
            StartupRequest.Register => ChangeShellMenu(isRegister: true, owner: null, parsed.IsSilent),
            StartupRequest.Unregister => ChangeShellMenu(isRegister: false, owner: null, parsed.IsSilent),
            StartupRequest.Associate => ChangeFileAssociation(isRegister: true, parsed.IsSilent),
            StartupRequest.Unassociate => ChangeFileAssociation(isRegister: false, parsed.IsSilent),
            _ => null,
        };
        return isChanged switch
        {
            null => null,
            true => ExitCodeSuccess,
            false => ExitCodeFailure,
        };
    }

    /// <returns>바꿨으면 <c>true</c>. 결과는 <paramref name="isSilent"/>가 아니면 대화상자로 알린다 (03 §10.2).</returns>
    private bool ChangeShellMenu(bool isRegister, Window? owner, bool isSilent)
    {
        var isChanged = TryChangeRegistry(
            () =>
            {
                var shell = CreateShellIntegration();
                if (isRegister)
                {
                    shell.Register(CurrentExePath());
                }
                else
                {
                    shell.Unregister();
                }
            },
            isRegister ? "탐색기 메뉴를 등록했습니다." : "탐색기 메뉴를 해제했습니다.",
            "탐색기 메뉴를 바꾸지 못했습니다.");

        if (!isSilent)
        {
            var message = !isChanged ? UiText.ShellChangeFailed : isRegister ? UiText.ShellRegistered : UiText.ShellUnregistered;
            MessageDialog.Show(owner, UiText.ShellMenuTitle, message, UiText.OkButton, secondaryButtonText: null);
        }

        return isChanged;
    }

    /// <summary>
    /// md 파일을 두 번 눌렀을 때 이 앱으로 열리게 등록·해제한다 (01 F-46, 02 §8.5). 명령줄(<c>--associate</c>/<c>--unassociate</c>)로만 온다 —
    /// 설치 파일이 체크 항목을 켰을 때와 제거할 때 부른다.
    /// </summary>
    /// <returns>바꿨으면 <c>true</c>. 결과는 <paramref name="isSilent"/>가 아니면 대화상자로 알린다 (03 §10.2).</returns>
    private bool ChangeFileAssociation(bool isRegister, bool isSilent)
    {
        var isChanged = TryChangeRegistry(
            () =>
            {
                var association = new FileAssociationService(new RegistryAccess(RegistryAccess.ClassesRoot));
                if (isRegister)
                {
                    association.Register(CurrentExePath());
                }
                else
                {
                    association.Unregister();
                }

                // 알리지 않으면 탐색기가 다시 로그인할 때까지 옛 연결·아이콘을 보여 줄 수 있다
                ShellChangeNotifier.NotifyAssociationsChanged();
            },
            isRegister ? "md 파일 연결을 등록했습니다." : "md 파일 연결을 해제했습니다.",
            "md 파일 연결을 바꾸지 못했습니다.");

        if (!isSilent)
        {
            var message = !isChanged ? UiText.FileAssociationChangeFailed
                : isRegister ? UiText.FileAssociationRegistered
                : UiText.FileAssociationUnregistered;
            MessageDialog.Show(owner: null, UiText.FileAssociationTitle, message, UiText.OkButton, secondaryButtonText: null);
        }

        return isChanged;
    }

    // 레지스트리를 바꾸다 날 수 있는 예상한 실패(권한·정책·입출력)는 로그로 남기고 실패로 돌려준다 — 부른 쪽이 사용자에게 알린다
    private bool TryChangeRegistry(Action change, string doneLog, string failedLog)
    {
        try
        {
            change();
            _logger.Info(doneLog);
            return true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException or InvalidOperationException)
        {
            _logger.Error(failedLog, exception);
            return false;
        }
    }

    private static string CurrentExePath() =>
        Environment.ProcessPath ?? throw new InvalidOperationException("실행 파일 경로를 알 수 없습니다.");

    // 다른 위치의 exe로 등록돼 있으면(앱 폴더를 옮겼을 때) 다시 등록할지 묻는다. 등록하지 않았으면 묻지 않는다 (01 F-13 P1).
    // "나중에"를 누른 exe 위치에서는 다시 묻지 않는다 — 설치본과 포터블을 함께 쓰면 시작할 때마다 막혔다(2026-11-18 사용자 결정).
    // 이 exe로 등록했는데 키 일부만 없으면 묻지 않고 다시 채운다.
    private void OfferShellReregistration(Window owner)
    {
        if (Environment.ProcessPath is not { } exePath)
        {
            return;
        }

        ShellRegistrationStatus status;
        try
        {
            status = CreateShellIntegration().GetStatus(exePath);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException or IOException)
        {
            _logger.Warn("탐색기 메뉴 등록 상태를 읽지 못했습니다.", exception);
            return;
        }

        switch (status)
        {
            case ShellRegistrationStatus.Incomplete:
                ChangeShellMenu(isRegister: true, owner, isSilent: true);
                break;
            case ShellRegistrationStatus.RegisteredElsewhere elsewhere
                when !string.Equals(_settings.DeclinedShellReregistrationExe, exePath, StringComparison.OrdinalIgnoreCase):
                if (MessageDialog.Show(owner, UiText.ShellMenuTitle, string.Format(UiText.ShellReregisterFormat, elsewhere.ExePath), UiText.ReregisterButton, UiText.LaterButton))
                {
                    ChangeShellMenu(isRegister: true, owner, isSilent: false);
                }
                else
                {
                    RememberDeclinedReregistration(exePath);
                }

                break;
        }
    }

    private void RememberDeclinedReregistration(string exePath)
    {
        _settings = _settings with { DeclinedShellReregistrationExe = exePath };
        if (_settingsStore?.Save(_settings) == false)
        {
            _logger.Warn("재등록 거절을 설정에 남기지 못했습니다 — 다음 시작에 다시 묻습니다.");
        }
    }

    // 문서마다 창은 하나만 둔다. 이미 있으면 앞으로 가져온다 (01 F-12·F-24). 테마·줌은 메인 창과 같다.
    private async Task ShowBundledDocumentAsync(BundledDocument document, Window owner, MainViewModel viewModel, IShellLauncher shell)
    {
        if (_documentWindows.TryGetValue(document, out var existing))
        {
            if (existing.WindowState == WindowState.Minimized)
            {
                existing.WindowState = WindowState.Normal;
            }

            existing.Activate();
            return;
        }

        WebViewHost? helpViewer = null;
        var window = new HelpWindow(
            view => helpViewer = new WebViewHost(view, _logger, AppPaths.WebViewDataFolder, AppPaths.ResourcesFolder),
            shell,
            _logger,
            document.Path,
            document.Title,
            document.AutomationId,
            document.ContentsName)
        {
            Owner = owner,
        };
        _documentWindows[document] = window;
        EventHandler<double> followZoom = (_, factor) => window.Viewer.SetZoomFactor(factor);
        viewModel.Zoom.FactorChanged += followZoom;
        window.Closed += (_, _) =>
        {
            viewModel.Zoom.FactorChanged -= followZoom;
            _documentWindows.Remove(document);
        };
        window.Viewer.SetZoomFactor(viewModel.Zoom.Factor);
        _themeService?.Register(window, window.Viewer);
        window.Show();
        await helpViewer!.InitializeAsync();
        await window.ShowHelpAsync(AppVersion);
    }

    /// <summary>앱에 내장한 문서와 그 창의 겉모습. <paramref name="LogName"/>은 실패 로그에 쓰는 이름이다.</summary>
    private sealed record BundledDocument(string Path, string Title, string AutomationId, string ContentsName, string LogName);

    private void ShowAbout(Window owner)
    {
        string runtimeVersion;
        try
        {
            runtimeVersion = CoreWebView2Environment.GetAvailableBrowserVersionString();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            runtimeVersion = UnknownRuntimeVersion;
        }

        MessageDialog.Show(owner, UiText.AboutTitle, string.Format(UiText.AboutFormat, AppVersion, runtimeVersion, AppPaths.LogFolder), UiText.OkButton, null);
    }
}
