using System.Runtime.InteropServices;

namespace MDFileViewer.Services;

/// <summary>
/// 파일 연결을 바꿨다고 Windows 셸에 알린다 (02 §8.5). 알리지 않으면 탐색기가 다시 로그인하거나 재시작할 때까지 옛 아이콘과
/// 옛 연결을 보여 줄 수 있다(Microsoft "File Types" 문서).
/// </summary>
internal static class ShellChangeNotifier
{
    // SHCNE_ASSOCCHANGED — 파일 형식 연결이 바뀌었다
    private const int AssociationChangedEvent = 0x08000000;

    // SHCNF_IDLIST — 이 이벤트는 항목을 넘기지 않으며 이 플래그와 함께 두 항목을 모두 비워야 한다
    private const uint ItemIdListFlag = 0x0000;

    public static void NotifyAssociationsChanged() => SHChangeNotify(AssociationChangedEvent, ItemIdListFlag, 0, 0);

    // 프로젝트의 다른 P/Invoke(WindowFitter)와 같은 DllImport 방식을 쓴다
    [DllImport("shell32.dll")]
    private static extern void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);
}
