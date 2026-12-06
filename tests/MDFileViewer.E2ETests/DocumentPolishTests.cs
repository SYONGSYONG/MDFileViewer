using System.ComponentModel;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using MDFileViewer.Core;
using MDFileViewer.Core.Services;
using static MDFileViewer.E2ETests.EditorActions;

namespace MDFileViewer.E2ETests;

/// <summary>코드 복사 단추·글자 수·편집 내용 되살리기 E2E (01 F-48~F-50, 05 Phase 27).</summary>
public sealed class DocumentPolishTests : IDisposable
{
    private const string CodeFileName = "code.md";
    private const string CodeHeading = "코드 문서";
    // 마우스를 올릴 줄. 구문 색상이 코드를 낱말 조각으로 나누므로, 색을 입힌 뒤에도 한 조각으로 남는 주석 줄을 쓴다(CodeHighlightTests와 같다)
    private const string CodeLastLine = "// 복사 확인 줄";
    private const string CodeText = "var answer = 42;\n" + CodeLastLine;
    private const string CopyButtonName = "코드 복사";
    private const string RecoveredText = "되살릴 편집 ";

    // 백업은 마지막 입력 뒤 RecoveryBackupDelay에 쓴다 — 넉넉히 기다린 뒤 강제로 끝낸다
    private static readonly TimeSpan BackupSettleTime = AppConstants.RecoveryBackupDelay + TimeSpan.FromSeconds(2);

    private readonly SampleDocuments _samples = new();

    public void Dispose() => _samples.Dispose();

    [Fact]
    public void CodeBlockCopyButton_PutsCodeOnClipboard()
    {
        // Arrange — 01 F-48 수용 기준
        var path = Path.Combine(_samples.FolderPath, CodeFileName);
        File.WriteAllText(path, $"# {CodeHeading}\n\n```csharp\n{CodeText}\n```\n");
        using var session = AppSession.Launch(path);
        session.FindByName(CodeHeading);
        Assert.True(session.BringToForeground(), SafeInput.NotForegroundMessage);
        SetClipboardText("이전 클립보드");

        // Act — 단추는 코드 블록에 마우스를 올려야 생긴다. 실제 클릭이어야 클립보드 쓰기가 허용된다
        var codeLine = FindTextContaining(session, CodeLastLine);
        var overCode = SafeInput.CenterOf(codeLine.BoundingRectangle);
        SafeInput.EnsureCanSendAt(session, overCode);
        Mouse.MoveTo(overCode);
        var button = session.FindByName(CopyButtonName);
        var point = SafeInput.CenterOf(button.BoundingRectangle);
        SafeInput.EnsureCanSendAt(session, point);
        Mouse.Click(point);

        // Assert — 보이는 글자 그대로, 끝 줄바꿈은 뺀다 (01 F-48). WebView2는 Windows 클립보드에 줄바꿈을 CRLF로 쓴다
        AppSession.WaitUntil(
            () => ReadClipboardText()?.ReplaceLineEndings("\n") == CodeText,
            "클립보드에 코드 블록의 글자가 들어가지 않았습니다.");
    }

    [Fact]
    public void StatusBar_ShowsCharacterCountAndReadingTime()
    {
        // Arrange — 01 F-49
        var path = _samples.PathOf(SampleDocuments.OtherFileName);
        var expected = TextStatistics.Measure(File.ReadAllText(path)).Format();

        // Act
        using var session = AppSession.Launch(path);
        session.FindByName(SampleDocuments.OtherHeading);

        // Assert
        AppSession.WaitUntil(() => session.FindById("StatisticsText").Name == expected, $"상태 표시줄 글자 수가 {expected}가 아닙니다.");
    }

    [Fact]
    public void EditingThenCrash_RestartOffersRecoveryAndRestoresText()
    {
        // Arrange — 01 F-50 수용 기준: 두 실행이 같은 설정(그 옆의 백업 폴더)을 쓴다
        var settingsFolder = AppSession.NewSettingsFolder();
        var environment = new Dictionary<string, string> { [AppSession.SettingsVariableName] = Path.Combine(settingsFolder, "settings.json") };
        var path = _samples.PathOf(SampleDocuments.OtherFileName);
        var original = File.ReadAllText(path);
        try
        {
            using (var first = AppSession.Launch([path], environment))
            {
                first.FindByName(SampleDocuments.OtherHeading);
                EnterEditMode(first);
                Press(first, VirtualKeyShort.CONTROL, VirtualKeyShort.HOME);
                Keyboard.Type(RecoveredText);
                WaitForUnsavedMark(first, SampleDocuments.OtherFileName);
                Thread.Sleep(BackupSettleTime);

                // Act — 저장하지 않은 채 프로세스를 강제로 끝낸다
                first.Application.Kill();
                AppSession.WaitUntil(() => first.Application.HasExited, "앱 프로세스가 끝나지 않았습니다.");
            }

            Assert.Equal(original, File.ReadAllText(path));
            using var second = AppSession.Launch([], environment);
            var dialog = second.WaitForModalWindow(UiText.RecoveryTitle);
            Assert.Equal(RecoveryMessages.Question([SampleDocuments.OtherFileName]), AppSession.FindIn(dialog, "DialogMessage").Name);
            AppSession.FindIn(dialog, "DialogPrimaryButton").AsButton().Invoke();

            // Assert — 변경 있음 상태의 편집 탭으로 되살아나고, 파일은 그대로다
            WaitForUnsavedMark(second, SampleDocuments.OtherFileName);
            var editor = second.FindById("Editor");
            AppSession.WaitUntil(
                () => editor.Patterns.Value.Pattern.Value.Value.StartsWith(RecoveredText, StringComparison.Ordinal),
                "편집기에 되살린 글이 없습니다.");
            Assert.Equal(original, File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(settingsFolder))
            {
                Directory.Delete(settingsFolder, recursive: true);
            }
        }
    }

    // 색을 입히기 전에는 코드 블록 전체가 한 요소다 — 이름이 그 줄을 품은 가장 작은 요소를 찾는다
    private static AutomationElement FindTextContaining(AppSession session, string text)
    {
        AutomationElement? found = null;
        AppSession.WaitUntil(
            () =>
            {
                found = session.MainWindow.FindAllDescendants()
                    .Where(element => element.Properties.Name.ValueOrDefault?.Contains(text, StringComparison.Ordinal) == true)
                    .OrderBy(element => element.BoundingRectangle.Width * element.BoundingRectangle.Height)
                    .FirstOrDefault();
                return found is not null;
            },
            $"문서에서 '{text}'를 찾지 못했습니다.");
        return found!;
    }

    // E2E는 WPF·WinForms를 참조하지 않는다 — 클립보드는 Win32로 직접 읽고 쓴다
    private const uint UnicodeTextFormat = 13;
    private const uint MovableMemory = 0x0002;
    private static readonly TimeSpan ClipboardRetryInterval = TimeSpan.FromMilliseconds(50);
    private const int ClipboardOpenAttempts = 20;

    private static string? ReadClipboardText()
    {
        OpenClipboardWithRetry();
        try
        {
            var handle = GetClipboardData(UnicodeTextFormat);
            if (handle == 0)
            {
                return null;
            }

            var pointer = GlobalLock(handle);
            try
            {
                return Marshal.PtrToStringUni(pointer);
            }
            finally
            {
                GlobalUnlock(handle);
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static void SetClipboardText(string text)
    {
        OpenClipboardWithRetry();
        try
        {
            EmptyClipboard();
            var bytes = (text.Length + 1) * sizeof(char);
            var handle = GlobalAlloc(MovableMemory, (nuint)bytes);
            var pointer = GlobalLock(handle);
            Marshal.Copy((text + "\0").ToCharArray(), 0, pointer, text.Length + 1);
            GlobalUnlock(handle);
            if (SetClipboardData(UnicodeTextFormat, handle) == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    // 다른 프로그램(앱 포함)이 잠깐 열고 있을 수 있다
    private static void OpenClipboardWithRetry()
    {
        for (var attempt = 0; attempt < ClipboardOpenAttempts; attempt++)
        {
            if (OpenClipboard(0))
            {
                return;
            }

            Thread.Sleep(ClipboardRetryInterval);
        }

        throw new Win32Exception(Marshal.GetLastWin32Error(), "클립보드를 열지 못했습니다.");
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(nint owner);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    private static extern nint GetClipboardData(uint format);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetClipboardData(uint format, nint memory);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalAlloc(uint flags, nuint bytes);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint memory);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(nint memory);
}
