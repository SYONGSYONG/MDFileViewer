namespace MDFileViewer.Core.Models;

/// <summary>
/// 문서 안의 링크 주소 하나를 바꾸는 것 (01 F-55, 02 §17.37). 글의 <paramref name="Start"/>부터 <paramref name="Length"/>글자(주소 부분,
/// `&lt;…&gt;`로 감쌌으면 꺾쇠까지)를 <paramref name="Url"/>로 바꾼다.
/// </summary>
public sealed record LinkFix(int Start, int Length, string Url);
