using System.Globalization;

namespace MDFileViewer.Core.Models;

/// <summary>
/// 탭을 떠날 때 뷰어에서 보던 곳 (01 F-54, 02 §17.36). 픽셀 위치만 기억하면 그림·다이어그램이 늦게 그려질 때 어긋나므로
/// 화면 맨 위에 걸친 블록의 원본 줄과 그 블록 안으로 내려간 거리로 기억한다.
/// </summary>
/// <param name="Line">화면 맨 위에 걸친 블록의 원본 줄(1부터). 0이면 맨 위이거나 줄을 단 블록이 없다 — <paramref name="Ratio"/>로 맞춘다.</param>
/// <param name="Offset">그 블록의 위쪽 끝에서 화면 맨 위까지(px, 0 이상).</param>
/// <param name="Ratio">세로 스크롤 비율(0~1). 1이면 맨 아래 — 되돌릴 때도 맨 아래로 간다.</param>
public sealed record ViewerScrollPosition(int Line, double Offset, double Ratio)
{
    private const char Separator = '\n';
    private const int PartCount = 3;

    /// <summary>뷰어 스크립트의 답("줄\n거리\n비율")을 읽는다. 뷰어 스크립트가 없거나 답이 이상하면 <c>null</c>.</summary>
    public static ViewerScrollPosition? TryParse(string? answer)
    {
        var parts = answer?.Split(Separator);
        if (parts is not { Length: PartCount }
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var line)
            || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var offset) || !double.IsFinite(offset)
            || !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio) || !double.IsFinite(ratio))
        {
            return null;
        }

        return new ViewerScrollPosition(line, Math.Max(0, offset), Math.Clamp(ratio, 0, 1));
    }
}
