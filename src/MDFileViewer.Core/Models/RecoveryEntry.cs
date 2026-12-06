namespace MDFileViewer.Core.Models;

/// <summary>
/// 지난 실행이 남긴 편집 내용 백업 하나 (01 F-50, 02 §17.34).
/// </summary>
/// <param name="Id">항목 이름(GUID). 지우거나 옮길 때 쓴다.</param>
/// <param name="FilePath">편집하던 원래 파일.</param>
/// <param name="Text">저장하지 않은 편집 내용.</param>
/// <param name="SavedAt">백업한 때.</param>
/// <param name="KnownFile">백업 때 탭이 알던 파일 상태. 되살린 뒤 저장할 때 그사이 바뀐 파일인지 가린다. 모르면 <c>null</c>.</param>
/// <param name="SessionFolder">이 항목이 든 세션 폴더.</param>
public sealed record RecoveryEntry(
    string Id,
    string FilePath,
    string Text,
    DateTimeOffset SavedAt,
    FileMetadata? KnownFile,
    string SessionFolder);
