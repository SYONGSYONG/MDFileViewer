namespace MDFileViewer.Core.Services;

/// <summary>탭 줄에서 탭 하나가 차지한 가로 범위.</summary>
public readonly record struct TabBounds(double Left, double Width)
{
    public double Middle => Left + (Width / 2);
}

/// <summary>
/// 탭을 끌어 순서를 바꿀 때 끄는 탭이 갈 자리를 정한다 (01 F-45, 02 §17.33). 화면 부품을 모르는 순수 함수다.
/// </summary>
public static class TabDragOrder
{
    /// <summary>
    /// 포인터가 옆 탭의 가운데를 넘어간 데까지 옮긴다. 넘지 않았으면 제자리(<paramref name="dragged"/>)다.
    /// 가운데를 기준으로 삼아야 너비가 다른 탭과 자리를 바꾼 직후 같은 포인터 위치에서 되돌아가지 않는다(탭이 떨지 않는다).
    /// </summary>
    public static int TargetIndex(IReadOnlyList<TabBounds> tabs, int dragged, double pointerX)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentOutOfRangeException.ThrowIfNegative(dragged);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(dragged, tabs.Count);

        var target = dragged;
        for (var index = dragged + 1; index < tabs.Count && pointerX > tabs[index].Middle; index++)
        {
            target = index;
        }

        for (var index = dragged - 1; index >= 0 && pointerX < tabs[index].Middle; index--)
        {
            target = index;
        }

        return target;
    }
}
