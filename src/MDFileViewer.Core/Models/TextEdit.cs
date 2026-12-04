namespace MDFileViewer.Core.Models;

/// <summary>
/// 편집기에 적용할 바꾸기 하나 (01 F-28). 문서의 <paramref name="Start"/>부터 <paramref name="Length"/>글자를 <paramref name="Text"/>로 바꾸고,
/// 그 뒤 <paramref name="SelectionStart"/>부터 <paramref name="SelectionLength"/>글자를 선택한다(0이면 커서만 둔다). 위치는 바꾼 뒤의 문서 기준이다.
/// </summary>
public sealed record TextEdit(int Start, int Length, string Text, int SelectionStart, int SelectionLength)
{
    /// <summary>
    /// 글 전체의 앞뒤를 견주어 달라진 가운데 범위만 담은 바꾸기를 만든다 — 여러 곳을 고친 결과를 실행 취소 한 단계로 적용할 때 쓴다(번호 다시 매기기).
    /// 앞뒤가 같은 부분은 건드리지 않으므로 그곳의 커서·표시가 남는다.
    /// </summary>
    public static TextEdit FromChange(string before, string after, int selectionStart, int selectionLength = 0)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        // 같은 머리·꼬리가 그림 글자(서로게이트 쌍)의 가운데에서 끝나면 한 글자 물린다 — 바꾸는 범위가 글자 절반에서 시작하지 않게
        var prefix = before.AsSpan().CommonPrefixLength(after);
        if (prefix > 0 && char.IsHighSurrogate(before[prefix - 1]))
        {
            prefix--;
        }

        var limit = Math.Min(before.Length, after.Length) - prefix;
        var suffix = 0;
        while (suffix < limit && before[^(suffix + 1)] == after[^(suffix + 1)])
        {
            suffix++;
        }

        if (suffix > 0 && char.IsLowSurrogate(before[^suffix]))
        {
            suffix--;
        }

        return new TextEdit(prefix, before.Length - prefix - suffix, after[prefix..(after.Length - suffix)], selectionStart, selectionLength);
    }
}
