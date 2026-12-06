using System.Globalization;

namespace MDFileViewer.Core.Services;

/// <summary>편집 내용 되살리기 대화상자 문구 (01 F-50, 03 §10.2).</summary>
public static class RecoveryMessages
{
    /// <summary>"지난번에 저장하지 않은 편집 내용이 n개 남아 있습니다." + 파일 이름(넘치면 "…외 n개") + "되살릴까요?"</summary>
    public static string Question(IReadOnlyList<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        var shown = string.Join(", ", fileNames.Take(AppConstants.RecoveryListLimit));
        var rest = fileNames.Count - AppConstants.RecoveryListLimit;
        if (rest > 0)
        {
            shown += " " + string.Format(CultureInfo.InvariantCulture, UiText.RecoveryMoreFormat, rest);
        }

        return string.Format(CultureInfo.InvariantCulture, UiText.RecoveryQuestionFormat, fileNames.Count, shown);
    }
}
