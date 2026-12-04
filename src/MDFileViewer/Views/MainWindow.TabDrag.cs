using System.Windows;
using System.Windows.Input;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Views;

/// <summary>
/// 탭을 끌어 순서 바꾸기 (01 F-45, 02 §17.33). 어디로 옮길지는 Core <see cref="TabDragOrder"/>가 정하고, 여기서는 포인터 위치와 탭들의 자리를 재어 넘긴다.
/// </summary>
public partial class MainWindow
{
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

        var tabs = viewModel.Tabs.Tabs;
        var index = tabs.IndexOf(tab);
        if (index < 0 || MeasureTabs(tabs.Count) is not { } bounds)
        {
            EndTabDrag();
            return;
        }

        viewModel.Tabs.Move(tab, TabDragOrder.TargetIndex(bounds, index, pointerX));
    }

    private void OnTabStripPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) => EndTabDrag();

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
