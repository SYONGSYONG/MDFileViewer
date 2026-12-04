using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Fakes;

/// <summary>폴더 구조를 사전으로 정해 두는 가짜. 등록하지 않은 경로는 "없음"(NotFound)이다.</summary>
internal sealed class FakeFolderTreeService : IFolderTreeService
{
    private readonly Dictionary<string, List<string>> _subfolders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> _files = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FolderAccess> _failures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HeldCall<FolderListing>> _heldListings = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HeldCall<bool>> _heldChecks = new(StringComparer.OrdinalIgnoreCase);

    public List<TreeEntry> Drives { get; } = [];

    public List<string> ChildRequests { get; } = [];

    public List<string> HasChildRequests { get; } = [];

    /// <summary>
    /// <paramref name="path"/> 폴더와 그 하위 폴더 이름들을 등록한다(다시 부르면 하위 폴더만 바꾸고 md 파일은 둔다).
    /// 하위 폴더 자체의 목록은 따로 등록한다.
    /// </summary>
    public void AddFolder(string path, params string[] subfolderNames)
    {
        _subfolders[path] = [.. subfolderNames];
        _files.TryAdd(path, []);
        _failures.Remove(path);
    }

    /// <summary>등록한 폴더의 md 파일 이름들을 바꾼다. 목록에서는 하위 폴더 다음에 이 순서로 나온다.</summary>
    public void SetFiles(string path, params string[] fileNames)
    {
        _subfolders.TryAdd(path, []);
        _files[path] = [.. fileNames];
    }

    public void SetFailure(string path, FolderAccess access) => _failures[path] = access;

    /// <summary>등록한 폴더 아래에 빈 하위 폴더를 더한다(이미 있으면 그대로).</summary>
    public void AddSubfolder(string parent, string name)
    {
        _subfolders.TryAdd(parent, []);
        _files.TryAdd(parent, []);
        if (!_subfolders[parent].Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            _subfolders[parent].Add(name);
        }

        var path = Path.Combine(parent, name);
        _subfolders.TryAdd(path, []);
        _files.TryAdd(path, []);
    }

    /// <summary>폴더와 그 아래 등록된 것을 모두 없앤다.</summary>
    public void RemoveSubtree(string path)
    {
        foreach (var folder in Under(path))
        {
            _subfolders.Remove(folder);
            _files.Remove(folder);
        }

        if (Path.GetDirectoryName(path) is { } parent && _subfolders.TryGetValue(parent, out var names))
        {
            names.RemoveAll(name => string.Equals(name, Path.GetFileName(path), StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>폴더와 그 아래 등록된 것을 새 경로로 옮긴다(이름 바꾸기 포함).</summary>
    public void MoveSubtree(string path, string newPath)
    {
        var moved = Under(path).Select(folder => (Folder: folder, Subfolders: _subfolders[folder], Files: _files[folder])).ToList();
        RemoveSubtree(path);
        AddSubfolder(Path.GetDirectoryName(newPath)!, Path.GetFileName(newPath));
        foreach (var (folder, subfolders, files) in moved)
        {
            var target = PathScope.Rebase(folder, path, newPath);
            _subfolders[target] = subfolders;
            _files[target] = files;
        }
    }

    /// <summary>폴더와 그 아래 등록된 것을 새 경로에 복사한다.</summary>
    public void CopySubtree(string path, string newPath)
    {
        var copied = Under(path).Select(folder => (Folder: folder, Subfolders: _subfolders[folder].ToList(), Files: _files[folder].ToList())).ToList();
        AddSubfolder(Path.GetDirectoryName(newPath)!, Path.GetFileName(newPath));
        foreach (var (folder, subfolders, files) in copied)
        {
            var target = PathScope.Rebase(folder, path, newPath);
            _subfolders[target] = subfolders;
            _files[target] = files;
        }
    }

    private List<string> Under(string path) => [.. _subfolders.Keys.Where(folder => PathScope.IsInside(folder, path))];

    /// <summary>이 폴더의 다음 자식 읽기를 테스트가 끝내 줄 때까지 붙잡는다.</summary>
    public HeldCall<FolderListing> HoldListing(string path) => Hold(_heldListings, path);

    /// <summary>이 폴더의 다음 "자식이 있는가" 확인을 테스트가 끝내 줄 때까지 붙잡는다.</summary>
    public HeldCall<bool> HoldChildCheck(string path) => Hold(_heldChecks, path);

    public Task<IReadOnlyList<TreeEntry>> GetDrivesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<TreeEntry>>([.. Drives]);
    }

    public Task<FolderListing> GetChildrenAsync(string folderPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ChildRequests.Add(folderPath);
        if (_heldListings.Remove(folderPath, out var held))
        {
            return held.Enter(cancellationToken);
        }

        return Task.FromResult(Listing(folderPath));
    }

    public Task<bool> HasChildrenAsync(string folderPath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        HasChildRequests.Add(folderPath);
        if (_heldChecks.Remove(folderPath, out var held))
        {
            return held.Enter(cancellationToken);
        }

        var listing = Listing(folderPath);
        return Task.FromResult(listing.Access == FolderAccess.Ok && listing.Entries.Count > 0);
    }

    /// <summary>등록한 폴더인가. 파일 열기가 묻는 "폴더가 있는가"(MainServices.DirectoryExists)에 물려, 트리와 같은 폴더 구성을 보게 한다.</summary>
    public bool FolderExists(string folderPath) => Listing(folderPath).Access != FolderAccess.NotFound;

    /// <summary>테스트가 붙잡은 읽기를 끝낼 때 쓸 목록(지금 등록된 내용).</summary>
    public FolderListing Listing(string folderPath)
    {
        if (_failures.TryGetValue(folderPath, out var access))
        {
            return FolderListing.Failed(access);
        }

        if (!_subfolders.TryGetValue(folderPath, out var subfolders))
        {
            return FolderListing.Failed(FolderAccess.NotFound);
        }

        var entries = subfolders
            .Select(name => new TreeEntry(Path.Combine(folderPath, name), name, TreeNodeKind.Folder))
            .Concat(_files[folderPath].Select(name => new TreeEntry(Path.Combine(folderPath, name), name, TreeNodeKind.MarkdownFile)))
            .ToList();
        return new FolderListing(entries, FolderAccess.Ok);
    }

    private static HeldCall<T> Hold<T>(Dictionary<string, HeldCall<T>> calls, string path)
    {
        var held = new HeldCall<T>(honorsCancellation: false);
        calls[path] = held;
        return held;
    }
}
