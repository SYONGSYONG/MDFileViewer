using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Services;

/// <summary>
/// 시작 창을 창이 놓인 모니터의 작업 영역 안에 맞춘다 (03 §2.1, 02 §4.2). WPF의 창 위치·크기 속성은 DIP라 배율이 다른 모니터에 걸칠 때
/// 어느 배율로 바뀌는지 따져야 하므로, 물리 픽셀을 주고받는 Win32로 읽고 옮긴다(앱이 Per-Monitor V2라 Win32 좌표가 물리 픽셀이다).
/// </summary>
internal static class WindowFitter
{
    // MonitorFromWindow — 창이 어느 모니터에도 걸치지 않으면 가장 가까운 모니터를 고른다
    private const uint MonitorDefaultToNearest = 2;

    // SetWindowPos — Z 순서와 활성 창은 바꾸지 않는다(창은 아직 보이지 않는다)
    private const uint SetWindowPosNoSize = 0x0001;
    private const uint SetWindowPosNoZOrder = 0x0004;
    private const uint SetWindowPosNoActivate = 0x0010;

    // DwmGetWindowAttribute — DWMWA_EXTENDED_FRAME_BOUNDS(보이는 창 틀)
    private const int DwmExtendedFrameBounds = 9;

    // 배율 100%의 DPI
    private const double DefaultDpi = 96;

    /// <summary>창 핸들이 만들어진 뒤, 창이 보이기 전(<see cref="Window.SourceInitialized"/>)에 부른다.</summary>
    /// <returns>실패하면 실패한 Win32 함수 이름, 성공하면(맞출 필요가 없던 경우 포함) null.</returns>
    public static string? FitToWorkArea(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (!GetWindowRect(handle, out var windowRect))
        {
            return FailureWithCode(nameof(GetWindowRect));
        }

        var monitorInfo = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(handle, MonitorDefaultToNearest), ref monitorInfo))
        {
            return nameof(GetMonitorInfo);
        }

        var dpi = GetDpiForWindow(handle);
        if (dpi == 0)
        {
            return nameof(GetDpiForWindow);
        }

        var scale = dpi / DefaultDpi;
        var minimum = new PixelSize((int)Math.Ceiling(window.MinWidth * scale), (int)Math.Ceiling(window.MinHeight * scale));
        var current = windowRect.ToPixelRect();
        var fitted = WindowPlacement.FitToWorkArea(current, minimum, monitorInfo.Work.ToPixelRect());
        if (fitted == current)
        {
            return null;
        }

        var flags = SetWindowPosNoZOrder | SetWindowPosNoActivate;
        return SetWindowPos(handle, 0, fitted.Left, fitted.Top, fitted.Width, fitted.Height, flags)
            ? null
            : FailureWithCode(nameof(SetWindowPos));
    }

    /// <summary>
    /// 창의 왼쪽 위를 화면의 그 점(물리 픽셀)으로 옮긴다 — 탭을 끌어 놓은 자리에 새 창을 띄울 때(01 F-52). 크기는 그대로 둔다.
    /// <see cref="FitToWorkArea"/>보다 먼저 불러 모니터 밖으로 나간 부분을 그쪽이 맞추게 한다.
    /// </summary>
    /// <returns>실패하면 실패한 Win32 함수 이름, 성공하면 null.</returns>
    public static string? MoveTo(Window window, PixelPoint topLeft)
    {
        var handle = new WindowInteropHelper(window).Handle;
        var flags = SetWindowPosNoSize | SetWindowPosNoZOrder | SetWindowPosNoActivate;
        return SetWindowPos(handle, 0, topLeft.X, topLeft.Y, 0, 0, flags) ? null : FailureWithCode(nameof(SetWindowPos));
    }

    /// <summary>
    /// 보이는 창(제목 표시줄·테두리 포함)의 화면 사각형(물리 픽셀). 읽지 못하면 null. GetWindowRect는 Windows 10·11에서 보이지 않는
    /// 크기 조절 테두리(7~8px)까지 넣는다 — 창 바로 바깥에 놓은 것을 창 안으로 보지 않게 DWM의 보이는 틀을 먼저 쓴다.
    /// </summary>
    public static PixelRect? GetBounds(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (DwmGetWindowAttribute(handle, DwmExtendedFrameBounds, out var frame, Marshal.SizeOf<NativeRect>()) == 0)
        {
            return frame.ToPixelRect();
        }

        return GetWindowRect(handle, out var rect) ? rect.ToPixelRect() : null;
    }

    private static string FailureWithCode(string function) => $"{function} (오류 {Marshal.GetLastPInvokeError()})";

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeRect
    {
        public readonly int Left;
        public readonly int Top;
        public readonly int Right;
        public readonly int Bottom;

        public PixelRect ToPixelRect() => new(Left, Top, Right - Left, Bottom - Top);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(nint windowHandle, out NativeRect rect);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(nint windowHandle, int attribute, out NativeRect value, int size);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint windowHandle, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint windowHandle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint windowHandle, nint insertAfter, int x, int y, int width, int height, uint flags);
}
