using System.Globalization;
using System.Text;
using System.Text.Json;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;

namespace MDFileViewer.Core.Services;

/// <summary>
/// 편집 내용 백업 폴더 (01 F-50, 02 §17.34). <c>root\&lt;세션 GUID&gt;\</c>에 이 실행의 항목을 쓰고, 실행하는 동안 그 폴더의
/// <see cref="LockFileName"/>을 혼자 열어 둔다. 프로세스가 어떻게 끝나든 OS가 잠금을 풀므로, 잠금을 열 수 있는 세션 폴더는 끝난 실행의 것이다.
/// </summary>
public sealed class RecoveryStore : IRecoveryStore, IDisposable
{
    /// <summary>세션 폴더의 잠금 파일 이름.</summary>
    public const string LockFileName = "session.lock";

    private const string TextExtension = ".md";
    private const string MetaExtension = ".json";
    private const string TempExtension = ".tmp";
    private const string KeptFolderName = "되살리지 못한 편집";
    private const string KeptTimestampFormat = "yyyy-MM-dd HHmmss";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly string _root;
    private readonly string _sessionFolder;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();
    private FileStream? _sessionLock;
    private bool _isDisposed;

    public RecoveryStore(string root, TimeProvider time)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        ArgumentNullException.ThrowIfNull(time);
        _root = root;
        _time = time;
        _sessionFolder = Path.Combine(root, Guid.NewGuid().ToString("N"));
        KeptFolder = Path.Combine(root, KeptFolderName);
    }

    public string KeptFolder { get; }

    public void Save(string entryId, string filePath, string text, FileMetadata? knownFile)
    {
        ValidateId(entryId);
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(text);
        lock (_gate)
        {
            EnsureSession();

            // 내용을 먼저, 설명을 나중에 바꿔 끼운다 — 설명(json)이 있으면 내용(md)도 있다
            WriteAtomically(EntryPath(_sessionFolder, entryId, TextExtension), text);
            var meta = new EntryMeta(filePath, _time.GetUtcNow(), knownFile?.SizeBytes, knownFile?.LastWriteTime);
            WriteAtomically(EntryPath(_sessionFolder, entryId, MetaExtension), JsonSerializer.Serialize(meta));
        }
    }

    public void Delete(string entryId)
    {
        ValidateId(entryId);
        lock (_gate)
        {
            if (_sessionLock is null)
            {
                return;
            }

            File.Delete(EntryPath(_sessionFolder, entryId, MetaExtension));
            File.Delete(EntryPath(_sessionFolder, entryId, TextExtension));
        }
    }

    public void DeleteSession()
    {
        lock (_gate)
        {
            if (_sessionLock is not { } held)
            {
                return;
            }

            // 잠금을 쥔 채로 항목을 먼저 지운다 — 잠금을 푼 뒤 폴더를 지우는 사이에 다른 창이 이 폴더를 "끝난 실행"으로 보고
            // 버린 편집을 되살리자고 묻지 않게(리뷰 2026-12-06)
            foreach (var file in Directory.EnumerateFiles(_sessionFolder).Where(file => !IsLockFile(file)))
            {
                File.Delete(file);
            }

            held.Dispose();
            _sessionLock = null;
            Directory.Delete(_sessionFolder, recursive: true);
        }
    }

    public IReadOnlyList<RecoveryEntry> FindLeftovers()
    {
        var newest = new Dictionary<string, RecoveryEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in EnumerateLeftoverEntries())
        {
            if (!newest.TryGetValue(entry.FilePath, out var known) || entry.SavedAt > known.SavedAt)
            {
                newest[entry.FilePath] = entry;
            }
        }

        return [.. newest.Values.OrderBy(entry => entry.SavedAt)];
    }

    public void Discard(IEnumerable<RecoveryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var paths = new HashSet<string>(entries.Select(entry => entry.FilePath), StringComparer.OrdinalIgnoreCase);
        if (paths.Count == 0)
        {
            return;
        }

        // 같은 파일의 옛 항목(FindLeftovers가 돌려주지 않은 것)도 함께 지운다
        foreach (var entry in EnumerateLeftoverEntries().Where(entry => paths.Contains(entry.FilePath)).ToList())
        {
            File.Delete(EntryPath(entry.SessionFolder, entry.Id, MetaExtension));
            File.Delete(EntryPath(entry.SessionFolder, entry.Id, TextExtension));
            if (!Directory.EnumerateFiles(entry.SessionFolder, "*" + MetaExtension).Any())
            {
                Directory.Delete(entry.SessionFolder, recursive: true);
            }
        }
    }

    public string Keep(RecoveryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Directory.CreateDirectory(KeptFolder);
        var stamp = TimeZoneInfo.ConvertTime(entry.SavedAt, _time.LocalTimeZone).ToString(KeptTimestampFormat, CultureInfo.InvariantCulture);
        // 항목의 경로는 디스크에서 읽은 값이다 — 파일 이름에 쓸 수 없는 글자는 바꾼다
        var name = string.Concat(Path.GetFileNameWithoutExtension(entry.FilePath)
            .Select(character => Array.IndexOf(Path.GetInvalidFileNameChars(), character) >= 0 ? '_' : character));
        var baseName = $"{name} ({stamp})";
        var target = Path.Combine(KeptFolder, baseName + TextExtension);
        for (var number = 2; File.Exists(target); number++)
        {
            target = Path.Combine(KeptFolder, $"{baseName} {number}{TextExtension}");
        }

        File.WriteAllText(target, entry.Text, Utf8NoBom);
        return target;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _isDisposed = true;
            _sessionLock?.Dispose();
            _sessionLock = null;
        }
    }

    // 잠금을 먼저 쥔 뒤 항목을 쓴다 — 다른 실행이 잠금 없는 이 폴더를 남은 것으로 보지 않게
    private void EnsureSession()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (_sessionLock is not null)
        {
            return;
        }

        Directory.CreateDirectory(_sessionFolder);
        _sessionLock = new FileStream(Path.Combine(_sessionFolder, LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    private IEnumerable<RecoveryEntry> EnumerateLeftoverEntries()
    {
        if (!Directory.Exists(_root))
        {
            yield break;
        }

        foreach (var folder in Directory.EnumerateDirectories(_root))
        {
            if (string.Equals(folder, _sessionFolder, StringComparison.OrdinalIgnoreCase)
                || string.Equals(folder, KeptFolder, StringComparison.OrdinalIgnoreCase)
                || !IsFinishedSession(folder))
            {
                continue;
            }

            var found = 0;
            foreach (var meta in Directory.EnumerateFiles(folder, "*" + MetaExtension).ToList())
            {
                if (TryReadEntry(folder, meta) is { } entry)
                {
                    found++;
                    yield return entry;
                }
            }

            // 되살릴 것이 없는 끝난 세션(백업 없이 끝났거나 깨진 항목뿐)은 치운다 — 남겨 두면 실행할 때마다 다시 훑는다
            if (found == 0)
            {
                TryDeleteFolder(folder);
            }
        }
    }

    private static bool IsLockFile(string path) => string.Equals(Path.GetFileName(path), LockFileName, StringComparison.OrdinalIgnoreCase);

    private static void TryDeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // 다른 창이 같은 때에 치우고 있거나 잠겨 있다 — 다음 실행 때 다시 본다
        }
    }

    private static bool IsFinishedSession(string folder)
    {
        var lockPath = Path.Combine(folder, LockFileName);
        try
        {
            using var probe = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
        catch (IOException)
        {
            // 실행 중인 다른 창이 쥐고 있다
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    // 깨진 항목(쓰다 끊긴 것, 사람이 고친 것)은 건너뛴다 — 되살릴 수 없을 뿐 다른 항목을 막지 않는다
    private static RecoveryEntry? TryReadEntry(string folder, string metaPath)
    {
        try
        {
            var id = Path.GetFileNameWithoutExtension(metaPath);
            var meta = JsonSerializer.Deserialize<EntryMeta>(File.ReadAllText(metaPath));
            if (meta is not { Path: { Length: > 0 } path })
            {
                return null;
            }

            var text = File.ReadAllText(EntryPath(folder, id, TextExtension), Utf8NoBom);
            var known = meta is { FileSize: { } size, FileLastWrite: { } lastWrite } ? new FileMetadata(size, lastWrite) : null;
            return new RecoveryEntry(id, path, text, meta.SavedAt, known, folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static void WriteAtomically(string path, string content)
    {
        var temp = path + TempExtension;
        File.WriteAllText(temp, content, Utf8NoBom);
        File.Move(temp, path, overwrite: true);
    }

    private static string EntryPath(string folder, string entryId, string extension) => Path.Combine(folder, entryId + extension);

    // 항목 이름은 앱이 만든 GUID다. 경로 글자가 섞이면 세션 폴더 밖에 쓰게 된다
    private static void ValidateId(string entryId)
    {
        ArgumentException.ThrowIfNullOrEmpty(entryId);
        if (entryId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || entryId.Contains("..", StringComparison.Ordinal))
        {
            throw new ArgumentException("항목 이름에 쓸 수 없는 글자가 있습니다.", nameof(entryId));
        }
    }

    private sealed record EntryMeta(string Path, DateTimeOffset SavedAt, long? FileSize, DateTimeOffset? FileLastWrite);
}
