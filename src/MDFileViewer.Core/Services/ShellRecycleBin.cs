using System.Runtime.InteropServices;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 셸로 휴지통에 보낸다 (01 F-27·F-43, 02 §17.33). .NET의 <c>FileSystem.DeleteDirectory</c>(VisualBasic)는 셸의 확인을 끄면
/// "휴지통보다 커서 영구 삭제" 경고까지 꺼서, 큰 폴더를 묻지 않고 영구 삭제할 수 있었다(리뷰 2026-12-05). 그래서 셸 함수를 직접 불러
/// 확인은 끄고(앱이 이미 받았다) 그 경고(<see cref="WantNukeWarning"/>)는 남긴다. STA 스레드에서 불러야 한다(<see cref="StaWorker"/>).
/// </summary>
internal static class ShellRecycleBin
{
    internal const ushort Silent = 0x0004;
    internal const ushort NoConfirmation = 0x0010;
    internal const ushort AllowUndo = 0x0040;
    internal const ushort NoErrorUi = 0x0400;
    internal const ushort WantNukeWarning = 0x4000;

    private const uint DeleteOperation = 0x0003;

    /// <param name="showProgress">셸의 진행 창(취소 단추가 있다)을 보인다. 끄면 진행 창 없이 한다.</param>
    internal static ushort GetFlags(bool showProgress)
    {
        // 셸의 오류 창은 띄우지 않는다 — 앱이 자기 오류 창으로 알린다(같은 실패를 두 번 알리지 않는다)
        var flags = (ushort)(AllowUndo | NoConfirmation | WantNukeWarning | NoErrorUi);
        return showProgress ? flags : (ushort)(flags | Silent);
    }

    /// <exception cref="OperationCanceledException">진행 창이나 영구 삭제 경고에서 사용자가 그만두었다.</exception>
    /// <exception cref="IOException">셸이 지우지 못했다.</exception>
    internal static void Send(string path, bool showProgress) => Delete(path, GetFlags(showProgress));

    /// <summary>셸의 지우기를 그 플래그로 부른다. 테스트는 휴지통 없이(영구 삭제) 불러 호출 구조가 맞는지 본다.</summary>
    internal static void Delete(string path, ushort flags)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var operation = new ShFileOpStruct
        {
            Function = DeleteOperation,

            // 여러 경로를 받는 목록이라 끝을 널 문자 두 개로 알린다(마샬러가 하나를 붙인다)
            From = Path.GetFullPath(path) + "\0",
            Flags = flags,
        };
        var result = SHFileOperation(ref operation);
        if (operation.AnyOperationsAborted)
        {
            throw new OperationCanceledException("휴지통으로 보내기를 그만두었습니다.");
        }

        if (result != 0)
        {
            throw new IOException($"휴지통으로 보내지 못했습니다(셸 결과 0x{result:X}).");
        }
    }

    // 프로젝트의 다른 P/Invoke(WindowFitter)와 같은 DllImport 방식을 쓴다. 64비트 배치 그대로다(앱은 win-x64)
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStruct
    {
        public nint Window;
        public uint Function;
        public string From;
        public string? To;
        public ushort Flags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool AnyOperationsAborted;
        public nint NameMappings;
        public string? ProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref ShFileOpStruct operation);
}
