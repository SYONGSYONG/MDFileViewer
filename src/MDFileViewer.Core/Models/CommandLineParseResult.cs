namespace MDFileViewer.Core.Models;

/// <summary>시작 요청과, 쓰지 않고 넘긴 인수(로그에 남긴다).</summary>
/// <param name="IsSilent">`--silent` — 등록·해제 결과 창을 띄우지 않는다(설치 파일 제거 단계, 01 F-01).</param>
/// <param name="IsNewWindow">`--new-window` — 창 하나로 열기(01 F-23)가 켜져 있어도 넘기지 않고 자기 창을 띄운다(01 F-52).</param>
/// <param name="WindowPosition">`--at=X,Y` — 새 창의 왼쪽 위(물리 픽셀). 없으면 지난 창 위치.</param>
public sealed record CommandLineParseResult(
    StartupRequest Request,
    IReadOnlyList<string> IgnoredArguments,
    bool IsSilent = false,
    bool IsNewWindow = false,
    PixelPoint? WindowPosition = null);
