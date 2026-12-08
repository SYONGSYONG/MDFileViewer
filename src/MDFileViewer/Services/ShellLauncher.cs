using System.Diagnostics;
using System.IO;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Services;

/// <summary>
/// 외부 브라우저·메일 앱·탐색기를 연다 (01 F-05, 02 §6.5). 로컬 파일은 실행하지 않는다. 허용 규칙은 Core의
/// <see cref="ExternalLaunchPolicy"/>에 있고 단위 테스트로 확인한다 — 여기는 프로세스 실행만 한다.
/// </summary>
public sealed class ShellLauncher : IShellLauncher
{
    private const string ExplorerFileName = "explorer.exe";
    private const string RelativeUriLabel = "(상대 주소)";

    public void OpenExternal(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!ExternalLaunchPolicy.IsAllowedExternalUri(uri))
        {
            var scheme = uri.IsAbsoluteUri ? uri.Scheme : RelativeUriLabel;
            throw new ArgumentException($"열 수 없는 주소 형식입니다: {scheme}", nameof(uri));
        }

        // AbsoluteUri는 공백·한글을 퍼센트 인코딩한 형태라 셸이 인수를 다르게 나누지 않는다
        using var process = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    public void RevealInExplorer(string path)
    {
        if (!ExternalLaunchPolicy.TryBuildExplorerSelectArguments(path, out var arguments))
        {
            throw new ArgumentException("탐색기에서 열 수 없는 경로입니다.", nameof(path));
        }

        // PATH에 있는 다른 explorer.exe가 실행되지 않도록 Windows 폴더의 것을 직접 지정한다
        var explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), ExplorerFileName);
        using var process = Process.Start(new ProcessStartInfo(explorerPath, arguments) { UseShellExecute = false });
    }

    // 폴더 경로를 셸에 그대로 넘기면 기본 폴더 처리기(탐색기)가 연다. 인수 문자열을 만들지 않아 따옴표 해석 차이가 없다.
    public void OpenFolder(string folderPath)
    {
        if (!ExternalLaunchPolicy.IsOpenableFolderPath(folderPath) || !Directory.Exists(folderPath))
        {
            throw new ArgumentException("탐색기에서 열 수 없는 폴더입니다.", nameof(folderPath));
        }

        using var process = Process.Start(new ProcessStartInfo(folderPath) { UseShellExecute = true });
    }

    // 클립보드는 다른 프로그램이 잠깐 잡고 있으면 실패한다(COMException) — 호출자(RunShell)가 상태 표시줄로 알린다
    public void CopyToClipboard(string text) => System.Windows.Clipboard.SetText(text);

    // 이 exe를 다시 실행한다(01 F-52). 인수는 목록으로 넘겨 경로의 공백·따옴표를 셸이 다르게 나누지 않게 한다.
    // md 파일의 절대 경로만 받는다 — 옵션처럼 보이는 글자(`--register`)가 경로 자리에 들어가 다른 동작을 하지 않게
    public void OpenInNewWindow(string filePath, PixelPoint position)
    {
        // 없어진 파일이면 새 창이 빈 채로 뜨고 이 창의 탭만 닫힌다 — 띄우기 전에 막는다
        if (!Path.IsPathFullyQualified(filePath) || !MarkdownPath.HasMarkdownExtension(filePath) || !File.Exists(filePath))
        {
            throw new ArgumentException("새 창으로 열 수 없는 경로입니다.", nameof(filePath));
        }

        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("실행 파일 경로를 알 수 없습니다.");
        var startInfo = new ProcessStartInfo(executable) { UseShellExecute = false };
        foreach (var argument in CommandLineParser.BuildNewWindowArguments(filePath, position))
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo);
    }
}
