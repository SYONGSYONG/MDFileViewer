namespace MDFileViewer.Core.Models;

/// <summary>화면 좌표의 점(물리 픽셀). 새 창을 띄울 자리처럼 프로세스 사이로 넘기는 좌표에 쓴다 (02 §4.2·§17.35).</summary>
public readonly record struct PixelPoint(int X, int Y);
