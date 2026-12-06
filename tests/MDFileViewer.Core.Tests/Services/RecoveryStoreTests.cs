using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>편집 내용 백업 폴더 (01 F-50, 02 §17.34). 실행 하나를 <see cref="RecoveryStore"/> 하나로 흉내 낸다 — Dispose만 하면 비정상 종료다.</summary>
public sealed class RecoveryStoreTests : IDisposable
{
    private const string Guide = @"C:\Docs\guide.md";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 1, 2, 3, TimeSpan.Zero);
    private static readonly FileMetadata Known = new(42, new DateTimeOffset(2026, 12, 5, 0, 0, 0, TimeSpan.Zero));

    private readonly TempDirectory _temp = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly List<RecoveryStore> _stores = [];

    public void Dispose()
    {
        foreach (var store in _stores)
        {
            store.Dispose();
        }

        _temp.Dispose();
    }

    [Fact]
    public void FindLeftovers_CrashedSession_ReturnsSavedEntry()
    {
        // Arrange — 앞 실행이 쓰고 정리하지 않은 채 끝났다
        var crashed = CreateStore();
        crashed.Save("a", Guide, "편집 내용", Known);
        crashed.Dispose();

        // Act
        var leftovers = CreateStore().FindLeftovers();

        // Assert
        var entry = Assert.Single(leftovers);
        Assert.Equal("a", entry.Id);
        Assert.Equal(Guide, entry.FilePath);
        Assert.Equal("편집 내용", entry.Text);
        Assert.Equal(Now, entry.SavedAt);
        Assert.Equal(Known, entry.KnownFile);
    }

    [Fact]
    public void FindLeftovers_RunningSession_IsNotLeftover()
    {
        // Arrange — 다른 창이 아직 실행 중이다(잠금을 쥐고 있다)
        var running = CreateStore();
        running.Save("a", Guide, "편집 중", knownFile: null);

        // Act
        var leftovers = CreateStore().FindLeftovers();

        // Assert
        Assert.Empty(leftovers);
    }

    [Fact]
    public void FindLeftovers_OwnSession_IsNotLeftover()
    {
        // Arrange
        var store = CreateStore();
        store.Save("a", Guide, "편집 중", knownFile: null);

        // Act & Assert
        Assert.Empty(store.FindLeftovers());
    }

    [Fact]
    public void Save_Twice_KeepsLatestText()
    {
        // Arrange
        var crashed = CreateStore();
        crashed.Save("a", Guide, "처음", knownFile: null);
        crashed.Save("a", Guide, "나중", knownFile: null);
        crashed.Dispose();

        // Act
        var entry = Assert.Single(CreateStore().FindLeftovers());

        // Assert
        Assert.Equal("나중", entry.Text);
        Assert.Null(entry.KnownFile);
    }

    [Fact]
    public void Delete_RemovesEntry()
    {
        // Arrange
        var crashed = CreateStore();
        crashed.Save("a", Guide, "저장함", knownFile: null);
        crashed.Save("b", @"C:\Docs\other.md", "남음", knownFile: null);

        // Act
        crashed.Delete("a");
        crashed.Delete("없는 항목");
        crashed.Dispose();

        // Assert
        var entry = Assert.Single(CreateStore().FindLeftovers());
        Assert.Equal("b", entry.Id);
    }

    [Fact]
    public void DeleteSession_NormalExit_LeavesNothing()
    {
        // Arrange
        var store = CreateStore();
        store.Save("a", Guide, "편집", knownFile: null);

        // Act
        store.DeleteSession();
        store.Dispose();

        // Assert
        Assert.Empty(CreateStore().FindLeftovers());
        Assert.Empty(Directory.EnumerateFileSystemEntries(_temp.Root));
    }

    [Fact]
    public void DeleteSession_WithoutAnyBackup_DoesNothing()
    {
        // Act
        var store = CreateStore();
        store.DeleteSession();

        // Assert — 백업을 쓴 적 없는 실행은 폴더를 만들지 않는다
        Assert.Empty(Directory.EnumerateFileSystemEntries(_temp.Root));
    }

    [Fact]
    public void FindLeftovers_SameFileInTwoSessions_ReturnsNewestAndDiscardRemovesBoth()
    {
        // Arrange
        var first = CreateStore();
        first.Save("a", Guide, "옛 편집", knownFile: null);
        first.Dispose();
        _time.Advance(TimeSpan.FromMinutes(5));
        var second = CreateStore();
        second.Save("b", Guide.ToUpperInvariant(), "새 편집", knownFile: null);
        second.Dispose();
        var store = CreateStore();

        // Act
        var entry = Assert.Single(store.FindLeftovers());
        store.Discard([entry]);

        // Assert
        Assert.Equal("새 편집", entry.Text);
        Assert.Empty(store.FindLeftovers());
        Assert.Empty(Directory.EnumerateFileSystemEntries(_temp.Root));
    }

    [Fact]
    public void FindLeftovers_SessionFolderWithoutLock_IsLeftover()
    {
        // Arrange — 잠금 파일이 지워진 채 항목만 남았다
        var crashed = CreateStore();
        crashed.Save("a", Guide, "편집", knownFile: null);
        crashed.Dispose();
        foreach (var lockFile in Directory.EnumerateFiles(_temp.Root, RecoveryStore.LockFileName, SearchOption.AllDirectories))
        {
            File.Delete(lockFile);
        }

        // Act & Assert
        Assert.Single(CreateStore().FindLeftovers());
    }

    [Fact]
    public void FindLeftovers_BrokenEntry_IsSkipped()
    {
        // Arrange
        var crashed = CreateStore();
        crashed.Save("a", Guide, "편집", knownFile: null);
        crashed.Save("b", @"C:\Docs\other.md", "편집", knownFile: null);
        crashed.Dispose();
        var json = Directory.EnumerateFiles(_temp.Root, "b.json", SearchOption.AllDirectories).Single();
        File.WriteAllText(json, "{ 깨짐");

        // Act
        var entry = Assert.Single(CreateStore().FindLeftovers());

        // Assert
        Assert.Equal("a", entry.Id);
    }

    [Fact]
    public void FindLeftovers_NoRootFolder_ReturnsEmpty()
    {
        // Act
        var store = new RecoveryStore(_temp.Combine("없음"), _time);
        _stores.Add(store);

        // Assert
        Assert.Empty(store.FindLeftovers());
    }

    [Fact]
    public void Keep_WritesTextUnderKeptFolderWithTimestampedName()
    {
        // Arrange
        var crashed = CreateStore();
        crashed.Save("a", Guide, "되살리지 못한 편집", knownFile: null);
        crashed.Dispose();
        var store = CreateStore();
        var entry = Assert.Single(store.FindLeftovers());

        // Act
        var kept = store.Keep(entry);
        var again = store.Keep(entry);

        // Assert — 이름이 겹치면 번호를 붙인다
        Assert.Equal(Path.Combine(store.KeptFolder, "guide (2026-12-06 010203).md"), kept);
        Assert.Equal(Path.Combine(store.KeptFolder, "guide (2026-12-06 010203) 2.md"), again);
        Assert.Equal("되살리지 못한 편집", File.ReadAllText(kept));

        // 되살리지 못한 편집 폴더는 남은 세션으로 보지 않는다
        store.Discard([entry]);
        Assert.Empty(store.FindLeftovers());
        Assert.True(File.Exists(kept));
    }

    [Fact]
    public void FindLeftovers_FinishedSessionWithoutEntries_IsCleanedUp()
    {
        // Arrange — 백업을 지운 뒤(저장함) 비정상으로 끝나 잠금 파일만 남았다
        var crashed = CreateStore();
        crashed.Save("a", Guide, "편집", knownFile: null);
        crashed.Delete("a");
        crashed.Dispose();

        // Act
        var leftovers = CreateStore().FindLeftovers();

        // Assert
        Assert.Empty(leftovers);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_temp.Root));
    }

    [Fact]
    public void Keep_ReplacesCharactersNotAllowedInFileNames()
    {
        // Arrange — 항목의 경로는 디스크에서 읽은 값이라 이상한 글자가 들어 있을 수 있다
        var store = CreateStore();
        var entry = new RecoveryEntry("a", "C:" + Path.DirectorySeparatorChar + "a" + '"' + "b.md", "x", Now, null, _temp.Root);

        // Act
        var kept = store.Keep(entry);

        // Assert
        Assert.Equal("a_b (2026-12-06 010203).md", Path.GetFileName(kept));
    }

    private RecoveryStore CreateStore()
    {
        var store = new RecoveryStore(_temp.Root, _time);
        _stores.Add(store);
        return store;
    }
}
