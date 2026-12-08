using System.Windows;
using System.Windows.Input;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.ViewModels;
using MDFileViewer.Services;

namespace MDFileViewer.Views;

/// <summary>
/// 탭을 끌어 순서 바꾸기 (01 F-45, 02 §17.33). 어디로 옮길지는 Core <see cref="TabDragOrder"/>가 정하고, 여기서는 포인터 위치와 탭들의 자리를 재어 넘긴다.
/// 창 밖에서 놓으면 그 탭을 새 창으로 옮긴다 (01 F-52, 02 §17.35).
/// </summary>
public partial class MainWindow
{
    // 메뉴로 새 창을 열 때 이 창의 왼쪽 위에서 비켜 두는 거리(DIP). 같은 자리에 겹쳐 뜨면 새 창이 생긴 줄 모른다
    private const double NewWindowOffset = 32;

    private DocumentTabViewModel? _draggedTab;
    private double _tabDragStartX;
    private bool _isDraggingTab;

    // 탭을 누른 자리를 기억한다 — 끌기는 포인터가 기준 거리를 넘게 움직인 뒤에 시작한다(누르기만 한 것은 탭 고르기다)
    private void BeginTabDragCandidate(DocumentTabViewModel tab, MouseButtonEventArgs e)
    {
        _draggedTab = tab;
        _tabDragStartX = e.GetPosition(TabStrip).X;
        _isDraggingTab = false;
    }

    private void OnTabStripPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_draggedTab is not { } tab || _viewModel is not { } viewModel)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndTabDrag();
            return;
        }

        var pointerX = e.GetPosition(TabStrip).X;
        if (!_isDraggingTab)
        {
            if (Math.Abs(pointerX - _tabDragStartX) < SystemParameters.MinimumHorizontalDragDistance)
            {
                return;
            }

            // 포인터가 탭 줄을 벗어나도 끌기가 이어지게 잡아 둔다
            _isDraggingTab = true;
            TabStrip.CaptureMouse();
        }

        // 창 밖으로 끄는 동안은 순서를 그대로 둔다 — 놓으면 새 창으로 가는 탭이 그사이 자리를 바꾸지 않게
        if (IsOutsideWindow(e))
        {
            return;
        }

        var tabs = viewModel.Tabs.Tabs;
        var index = tabs.IndexOf(tab);
        if (index < 0 || MeasureTabs(tabs.Count) is not { } bounds)
        {
            EndTabDrag();
            return;
        }

        viewModel.Tabs.Move(tab, TabDragOrder.TargetIndex(bounds, index, pointerX));
    }

    private void OnTabStripPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var droppedOutside = _isDraggingTab && _draggedTab is not null && IsOutsideWindow(e);
        var tab = _draggedTab;
        EndTabDrag();
        if (droppedOutside && tab is not null && _viewModel is { } viewModel)
        {
            e.Handled = true;
            viewModel.MoveTabToNewWindow(tab, ToScreenPixels(e.GetPosition(this)));
        }
    }

    // 창의 바깥(다른 프로그램·바탕 화면 위)인지. 탭 줄이 포인터를 잡고 있어 창 밖에서도 위치가 온다.
    // 제목 표시줄·테두리도 창 안으로 본다 — 그래서 내용 영역(DIP)이 아니라 보이는 창 사각형(물리 픽셀)과 견준다
    private bool IsOutsideWindow(MouseEventArgs e)
    {
        if (WindowFitter.GetBounds(this) is not { } bounds)
        {
            return false;
        }

        var point = ToScreenPixels(e.GetPosition(this));
        return point.X < bounds.Left || point.Y < bounds.Top || point.X >= bounds.Right || point.Y >= bounds.Bottom;
    }

    private PixelPoint NewWindowPositionFromMenu() => ToScreenPixels(new Point(NewWindowOffset, NewWindowOffset));

    // 이 창 기준 DIP 좌표 → 화면 물리 픽셀(앱이 Per-Monitor V2라 PointToScreen이 물리 픽셀을 준다, 02 §4.2)
    private PixelPoint ToScreenPixels(Point point)
    {
        var screen = PointToScreen(point);
        return new PixelPoint((int)Math.Round(screen.X), (int)Math.Round(screen.Y));
    }

    private bool TryCancelTabDragWithEscape(KeyEventArgs e)
    {
        if (e.Key != Key.Escape || !_isDraggingTab)
        {
            return false;
        }

        EndTabDrag();
        return true;
    }

    private void OnTabStripLostMouseCapture(object sender, MouseEventArgs e)
    {
        _draggedTab = null;
        _isDraggingTab = false;
    }

    private void EndTabDrag()
    {
        _draggedTab = null;
        _isDraggingTab = false;
        if (TabStrip.IsMouseCaptured)
        {
            TabStrip.ReleaseMouseCapture();
        }
    }

    // 탭마다 탭 줄 안에서의 왼쪽 위치와 너비. 아직 화면에 만들어지지 않은 탭이 있으면 null
    private TabBounds[]? MeasureTabs(int count)
    {
        var bounds = new TabBounds[count];
        for (var index = 0; index < count; index++)
        {
            if (TabStrip.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement container)
            {
                return null;
            }

            bounds[index] = new TabBounds(container.TranslatePoint(default, TabStrip).X, container.ActualWidth);
        }

        return bounds;
    }
}
