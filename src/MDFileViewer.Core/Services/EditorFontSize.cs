namespace MDFileViewer.Core.Services;

/// <summary>
/// 편집기 글꼴 크기의 단계 (01 F-40, 02 §17.30). 크게·작게는 <see cref="AppConstants.EditorFontSizes"/>에서 지금보다 크거나 작은
/// 가장 가까운 단계로 간다(뷰어 줌과 같은 방식).
/// </summary>
public static class EditorFontSize
{
    private static readonly double Smallest = AppConstants.EditorFontSizes[0];
    private static readonly double Largest = AppConstants.EditorFontSizes[^1];

    public static double Larger(double current) => AppConstants.EditorFontSizes.FirstOrDefault(step => step > current, Largest);

    public static double Smaller(double current) => AppConstants.EditorFontSizes.LastOrDefault(step => step < current, Smallest);

    /// <summary>설정 파일에서 읽은 값을 쓸 수 있는 크기로 맞춘다. 범위 밖이거나 수가 아니면 기본 크기다.</summary>
    public static double Normalize(double value) =>
        double.IsFinite(value) && value >= Smallest && value <= Largest ? value : AppConstants.DefaultEditorFontSize;
}
