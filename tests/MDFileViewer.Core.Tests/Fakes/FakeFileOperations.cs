using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Fakes;

/// <summary>
/// 파일 관리 가짜. 만들기·이름 바꾸기(옮기기)·복사·삭제를 가짜 트리와 가짜 코덱에 그대로 반영해, 그 뒤의 트리 다시 읽기와 문서 열기가 실제처럼 보이게 한다.
/// 폴더는 가짜 트리에 등록된 것을 본다.
/// </summary>
internal sealed class FakeFileOperations(FakeFolderTreeService tree, FakeTextFileCodec codec) : IFileOperations
{
    private const string MovedText = "# 옮겨 온 내용";
    private const string CopiedText = "# 복사한 내용";

    // 폴더별 파일 이름(트리에 보이는 순서). 대소문자를 가리지 않는 것은 Windows 파일 시스템과 같다
    private readonly Dictionary<string, List<string>> _folders = new(StringComparer.OrdinalIgnoreCase);

    public bool HasRecycleBin { get; set; } = true;

    /// <summary>다음 작업에서 낼 예외(한 번).</summary>
    public Exception? NextFailure { get; set; }

    /// <summary>이름 바꾸기·옮기기·지우기 직전에 대상 경로로 불린다 — 실제 파일 시스템의 거부(열린 핸들 등)를 흉내 낼 때 쓴다.</summary>
    public Action<string>? BeforeChange { get; set; }

    public List<string> Created { get; } = [];

    public List<string> CreatedFolders { get; } = [];

    public List<(string Path, string NewPath)> Renamed { get; } = [];

    public List<(string Path, bool ToRecycleBin)> Deleted { get; } = [];

    public List<(string Source, string Target)> Copied { get; } = [];

    public List<(string Source, string Target)> CopiedFolders { get; } = [];

    public List<(string Path, byte[] Bytes)> Written { get; } = [];

    // 이만큼 성공한 뒤의 작업에서 낼 예외(여러 파일 가운데 도중에 실패하는 경우)
    private (int Remaining, Exception Failure)? _failureAfter;

    /// <summary>이미 있는 파일을 등록한다.</summary>
    public void AddFile(string path, string text)
    {
        Names(path).Add(Path.GetFileName(path));
        codec.SetFile(path, text);
        Publish(path);
    }

    /// <summary>md가 아닌 파일(그림)을 등록한다 — 트리와 코덱에는 알리지 않는다.</summary>
    public void AddBinaryFile(string path) => Names(path).Add(Path.GetFileName(path));

    /// <summary><paramref name="successes"/>번 성공한 다음 작업에서 <paramref name="failure"/>를 낸다.</summary>
    public void FailAfterSuccesses(int successes, Exception failure) => _failureAfter = (successes, failure);

    public void CopyFile(string sourcePath, string targetPath)
    {
        ThrowIfAsked();
        if (Exists(targetPath))
        {
            throw new IOException("이미 있는 파일");
        }

        Copied.Add((sourcePath, targetPath));
        if (MarkdownPath.HasMarkdownExtension(targetPath))
        {
            AddFile(targetPath, CopiedText);
        }
        else
        {
            AddBinaryFile(targetPath);
        }
    }

    public void CopyFolder(string sourcePath, string targetPath)
    {
        ThrowIfAsked();
        if (Exists(targetPath))
        {
            throw new IOException("이미 있는 폴더");
        }

        CopiedFolders.Add((sourcePath, targetPath));
        tree.CopySubtree(sourcePath, targetPath);
        foreach (var folder in FoldersUnder(sourcePath))
        {
            var copy = PathScope.Rebase(folder, sourcePath, targetPath);
            _folders[copy] = [.. _folders[folder]];
            SetMarkdownFiles(copy, CopiedText);
        }
    }

    public void WriteFile(string path, byte[] bytes)
    {
        ThrowIfAsked();
        if (Exists(path))
        {
            throw new IOException("이미 있는 파일");
        }

        Written.Add((path, bytes));
        AddBinaryFile(path);
    }

    public bool Exists(string path) => HasFile(path) || IsFolder(path);

    public bool IsFolder(string path) => tree.FolderExists(path);

    public void CreateEmptyFile(string path)
    {
        ThrowIfAsked();
        if (Exists(path))
        {
            throw new IOException("이미 있는 파일");
        }

        Created.Add(path);
        AddFile(path, string.Empty);
    }

    public void CreateFolder(string path)
    {
        ThrowIfAsked();
        if (Exists(path))
        {
            throw new IOException("이미 있는 이름");
        }

        CreatedFolders.Add(path);
        tree.AddSubfolder(Path.GetDirectoryName(path)!, Path.GetFileName(path));
    }

    public void Rename(string path, string newPath)
    {
        ThrowIfAsked();
        BeforeChange?.Invoke(path);
        var isSame = string.Equals(path, newPath, StringComparison.OrdinalIgnoreCase);
        if (IsFolder(path))
        {
            RenameFolder(path, newPath, isSame);
            return;
        }

        var names = Names(path);
        var index = names.FindIndex(name => string.Equals(name, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            throw new FileNotFoundException("없는 파일", path);
        }

        if (!isSame && Exists(newPath))
        {
            throw new IOException("이미 있는 파일");
        }

        Renamed.Add((path, newPath));
        if (ReferenceEquals(names, Names(newPath)))
        {
            names[index] = Path.GetFileName(newPath);
        }
        else
        {
            names.RemoveAt(index);
            Names(newPath).Add(Path.GetFileName(newPath));
        }

        MoveContent(path, newPath);
        Publish(path);
        Publish(newPath);
    }

    public bool UsesRecycleBin(string path) => HasRecycleBin;

    public void Delete(string path, bool toRecycleBin)
    {
        ThrowIfAsked();
        BeforeChange?.Invoke(path);
        Deleted.Add((path, toRecycleBin));
        if (IsFolder(path))
        {
            foreach (var folder in FoldersUnder(path))
            {
                DeleteMarkdownFiles(folder);
                _folders.Remove(folder);
            }

            tree.RemoveSubtree(path);
            return;
        }

        Names(path).RemoveAll(name => string.Equals(name, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase));
        codec.Delete(path);
        Publish(path);
    }

    private void RenameFolder(string path, string newPath, bool isSame)
    {
        if (!isSame && Exists(newPath))
        {
            throw new IOException("이미 있는 이름");
        }

        Renamed.Add((path, newPath));
        var moved = FoldersUnder(path).Select(folder => (Old: folder, Names: _folders[folder])).ToList();
        foreach (var (old, _) in moved)
        {
            _folders.Remove(old);
        }

        tree.MoveSubtree(path, newPath);
        foreach (var (old, names) in moved)
        {
            var folder = PathScope.Rebase(old, path, newPath);
            _folders[folder] = names;
            foreach (var name in names.Where(name => MarkdownPath.HasMarkdownExtension(name)))
            {
                MoveContent(Path.Combine(old, name), Path.Combine(folder, name));
            }
        }
    }

    // 옮긴 md 파일은 내용을 가지고 간다(링크 고치기가 읽는다, 01 F-55). 코덱에 없던 파일이면 정해 둔 내용을 둔다
    private void MoveContent(string path, string newPath)
    {
        if (!codec.Move(path, newPath))
        {
            codec.SetFile(newPath, MovedText);
        }
    }

    private List<string> FoldersUnder(string path) => [.. _folders.Keys.Where(folder => PathScope.IsInside(folder, path))];

    private void SetMarkdownFiles(string folder, string text)
    {
        foreach (var name in _folders[folder].Where(name => MarkdownPath.HasMarkdownExtension(name)))
        {
            codec.SetFile(Path.Combine(folder, name), text);
        }
    }

    private void DeleteMarkdownFiles(string folder)
    {
        foreach (var name in _folders[folder])
        {
            codec.Delete(Path.Combine(folder, name));
        }
    }

    private bool HasFile(string path) =>
        Path.GetDirectoryName(path) is { } folder && _folders.TryGetValue(folder, out var names)
        && names.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

    private List<string> Names(string path)
    {
        var folder = Path.GetDirectoryName(path)!;
        if (!_folders.TryGetValue(folder, out var names))
        {
            names = [];
            _folders[folder] = names;
        }

        return names;
    }

    // 트리에는 md 파일만 보인다
    private void Publish(string path) =>
        tree.SetFiles(Path.GetDirectoryName(path)!, [.. Names(path).Where(name => MarkdownPath.HasMarkdownExtension(name))]);

    private void ThrowIfAsked()
    {
        if (NextFailure is { } failure)
        {
            NextFailure = null;
            throw failure;
        }

        if (_failureAfter is var (remaining, later))
        {
            _failureAfter = remaining > 0 ? (remaining - 1, later) : null;
            if (remaining == 0)
            {
                throw later;
            }
        }
    }
}
