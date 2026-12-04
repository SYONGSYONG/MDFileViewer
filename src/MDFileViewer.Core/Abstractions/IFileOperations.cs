namespace MDFileViewer.Core.Abstractions;

/// <summary>
/// 트리에서 하는 파일·폴더 관리 — 새 문서·새 폴더, 이름 바꾸기, 옮기기·복사, 삭제 (01 F-27·F-43·F-44, 02 §17.18·§17.33) — 와 그림 저장
/// (01 F-29, 02 §17.20). 어떤 것도 이미 있는 것을 덮거나 합치지 않는다. 실패는 <see cref="IOException"/>이나
/// <see cref="UnauthorizedAccessException"/>으로 알린다.
/// </summary>
public interface IFileOperations
{
    /// <summary>그 경로에 파일이나 폴더가 있는지.</summary>
    bool Exists(string path);

    /// <summary>빈 파일을 만든다. 이미 있으면 덮지 않고 <see cref="IOException"/>을 던진다.</summary>
    void CreateEmptyFile(string path);

    /// <summary>그 경로가 폴더인지.</summary>
    bool IsFolder(string path);

    /// <summary>빈 폴더를 만든다. 같은 이름의 파일이나 폴더가 이미 있으면 <see cref="IOException"/>을 던진다.</summary>
    void CreateFolder(string path);

    /// <summary>
    /// 파일이나 폴더의 이름을 바꾸거나 다른 폴더로 옮긴다. 대소문자만 바꾸는 것도 된다. 새 경로가 이미 있으면 덮거나 합치지 않고 실패한다.
    /// </summary>
    void Rename(string path, string newPath);

    /// <summary>
    /// 그 위치에서 지운 파일이 휴지통으로 가는지. 네트워크 드라이브·이동식 드라이브처럼 휴지통이 없는 곳은 <c>false</c> —
    /// 지우면 되살릴 수 없으므로 호출자가 그렇게 알리고 묻는다.
    /// </summary>
    bool UsesRecycleBin(string path);

    /// <summary>파일을 지운다. 폴더면 그 안의 것까지 지운다. <paramref name="toRecycleBin"/>이면 휴지통으로 보낸다.</summary>
    void Delete(string path, bool toRecycleBin);

    /// <summary>파일을 복사한다. 대상 폴더가 없으면 만든다. 대상이 이미 있으면 덮지 않고 <see cref="IOException"/>을 던진다.</summary>
    void CopyFile(string sourcePath, string targetPath);

    /// <summary>폴더를 안의 것까지 복사한다. 대상이 이미 있으면 덮거나 합치지 않고 <see cref="IOException"/>을 던진다.</summary>
    void CopyFolder(string sourcePath, string targetPath);

    /// <summary>새 파일에 바이트를 쓴다. 폴더가 없으면 만든다. 이미 있으면 덮지 않고 <see cref="IOException"/>을 던진다.</summary>
    void WriteFile(string path, byte[] bytes);
}
