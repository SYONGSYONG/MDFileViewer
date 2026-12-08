using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// 탭을 새 창으로 옮기기 (01 F-52, 02 §17.35). 탭 우클릭 "새 창으로 열기"와 탭을 창 밖에 끌어 놓기가 함께 쓴다 — 자리는 창이 재어 넘긴다.
/// </summary>
public sealed partial class MainViewModel
{
    /// <summary>
    /// 그 탭의 파일을 새 창에서 열고, 띄웠으면 이 창에서는 탭을 닫는다(옮기기). 저장하지 않은 변경이 있으면 옮기지 않는다 —
    /// 편집 내용과 실행 취소 기록은 창(프로세스) 사이로 넘기지 못한다.
    /// </summary>
    /// <param name="position">새 창의 왼쪽 위(화면 물리 픽셀).</param>
    public void MoveTabToNewWindow(DocumentTabViewModel tab, PixelPoint position)
    {
        ArgumentNullException.ThrowIfNull(tab);
        Track(MoveTabToNewWindowAsync(tab, position));
    }

    private async Task MoveTabToNewWindowAsync(DocumentTabViewModel tab, PixelPoint position)
    {
        if (tab.IsDirty)
        {
            _dialogs.ShowInfo(UiText.NewWindowTitle, UiText.NewWindowUnsavedMessage);
            return;
        }

        try
        {
            _shell.OpenInNewWindow(tab.FilePath, position);
        }
        catch (Exception exception)
        {
            // 경로는 문서 이름이라 로그에 쓰지 않는다 (02 §13)
            _logger.Warn("새 창을 열지 못했습니다.", exception);
            ShowStatus(UiText.NewWindowFailed);
            return;
        }

        // 새 창이 뜬 뒤에 닫는다 — 띄우지 못했는데 먼저 닫으면 보던 문서만 사라진다. 변경이 없으니 묻지 않는다
        await RemoveTabAsync(tab);
    }
}
