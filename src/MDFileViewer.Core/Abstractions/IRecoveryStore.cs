using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Abstractions;

/// <summary>
/// 저장하지 않은 편집 내용의 백업 (01 F-50, 02 §17.34). 이 실행의 세션 폴더에 쓰고, 끝난 실행이 남긴 세션 폴더를 찾는다.
/// 어느 스레드에서 불러도 된다 — 같은 항목을 동시에 쓰지 않는 것은 부르는 쪽(탭마다 하나의 대기 타이머)이 지킨다.
/// </summary>
public interface IRecoveryStore
{
    /// <summary>항목 하나를 쓰거나 덮어쓴다. 실패하면 예외를 낸다.</summary>
    void Save(string entryId, string filePath, string text, FileMetadata? knownFile);

    /// <summary>이 실행의 항목 하나를 지운다. 없으면 아무것도 하지 않는다.</summary>
    void Delete(string entryId);

    /// <summary>정상 종료 — 이 실행의 세션 폴더를 지운다.</summary>
    void DeleteSession();

    /// <summary>
    /// 끝난 실행이 남긴 항목. 실행 중인 다른 창의 것은 빼고, 같은 파일의 항목이 여러 개면 가장 늦게 쓴 것만 준다(나머지는 <see cref="Discard"/>로 함께 지워진다).
    /// </summary>
    IReadOnlyList<RecoveryEntry> FindLeftovers();

    /// <summary>찾은 항목들이 든 세션 폴더를 통째로 지운다.</summary>
    void Discard(IEnumerable<RecoveryEntry> entries);

    /// <summary>원래 파일이 없어 되살리지 못한 항목을 "되살리지 못한 편집" 폴더에 md 파일로 옮긴다. 옮긴 파일 경로를 돌려준다.</summary>
    string Keep(RecoveryEntry entry);

    /// <summary><see cref="Keep"/>이 옮겨 두는 폴더.</summary>
    string KeptFolder { get; }
}

/// <summary>백업하지 않는다 — 테스트와 백업 폴더를 정하지 않은 실행.</summary>
public sealed class NullRecoveryStore : IRecoveryStore
{
    public static readonly NullRecoveryStore Instance = new();

    private NullRecoveryStore()
    {
    }

    public string KeptFolder => string.Empty;

    public void Save(string entryId, string filePath, string text, FileMetadata? knownFile)
    {
    }

    public void Delete(string entryId)
    {
    }

    public void DeleteSession()
    {
    }

    public IReadOnlyList<RecoveryEntry> FindLeftovers() => [];

    public void Discard(IEnumerable<RecoveryEntry> entries)
    {
    }

    public string Keep(RecoveryEntry entry) => throw new InvalidOperationException("백업 폴더가 없습니다.");
}
