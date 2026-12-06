using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Tests.Fakes;

/// <summary>편집 내용 백업 가짜 (01 F-50). 이 실행의 항목과 지난 실행이 남긴 항목을 따로 둔다.</summary>
internal sealed class FakeRecoveryStore : IRecoveryStore
{
    private readonly Lock _gate = new();

    public Dictionary<string, (string Path, string Text, FileMetadata? Known)> Saved { get; } = [];

    public List<RecoveryEntry> Leftovers { get; } = [];

    public List<RecoveryEntry> Discarded { get; } = [];

    public List<RecoveryEntry> Kept { get; } = [];

    public int SaveCalls { get; private set; }

    public bool IsSessionDeleted { get; private set; }

    public string KeptFolder => @"C:\Recovery\되살리지 못한 편집";

    public void Save(string entryId, string filePath, string text, FileMetadata? knownFile)
    {
        lock (_gate)
        {
            SaveCalls++;
            Saved[entryId] = (filePath, text, knownFile);
        }
    }

    public void Delete(string entryId)
    {
        lock (_gate)
        {
            Saved.Remove(entryId);
        }
    }

    public void DeleteSession()
    {
        lock (_gate)
        {
            Saved.Clear();
            IsSessionDeleted = true;
        }
    }

    public IReadOnlyList<RecoveryEntry> FindLeftovers() => [.. Leftovers];

    public void Discard(IEnumerable<RecoveryEntry> entries)
    {
        foreach (var entry in entries.ToList())
        {
            Leftovers.Remove(entry);
            Discarded.Add(entry);
        }
    }

    /// <summary>옮겨 두기가 실패하게 한다(디스크 가득 등).</summary>
    public bool FailKeep { get; set; }

    public string Keep(RecoveryEntry entry)
    {
        if (FailKeep)
        {
            throw new IOException("디스크가 가득 찼습니다.");
        }

        Kept.Add(entry);
        return Path.Combine(KeptFolder, Path.GetFileName(entry.FilePath));
    }

    public static RecoveryEntry Entry(string path, string text, FileMetadata? known = null) =>
        new(Guid.NewGuid().ToString("N"), path, text, new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero), known, @"C:\Recovery\old");
}
