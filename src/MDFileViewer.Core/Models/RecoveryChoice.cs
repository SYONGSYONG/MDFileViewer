namespace MDFileViewer.Core.Models;

/// <summary>편집 내용 되살리기 대화상자의 답 (01 F-50, 03 §10.2).</summary>
public enum RecoveryChoice
{
    Restore,
    Discard,

    /// <summary>그대로 두고 다음 실행 때 다시 묻는다. 대화상자를 닫거나 `Esc`를 눌러도 이것이다.</summary>
    Later,
}
