using System.Collections.ObjectModel;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Mvvm;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// "내 PC"를 뿌리로 하는 탐색기 트리 — 폴더와 md 파일을 함께 보여 준다 (01 F-02·F-03). UI 스레드에서 쓴다 — 서비스 호출 뒤 이어지는
/// 코드가 UI 스레드로 돌아와 컬렉션을 바꾼다.
/// </summary>
public sealed class FolderTreeViewModel : ObservableObject
{
    private const char PathSeparator = '\\';
    private const string UncPrefix = @"\\";

    private readonly IFolderTreeService _service;
    private readonly IAppLogger _logger;
    private readonly FavoritesList _favorites;
    private readonly IFolderWatcher _watcher;
    private readonly TimeProvider _time;

    // 감시 알림은 파일 시스템 스레드에서 온다. 다시 읽기는 컬렉션을 바꾸므로 만든 스레드(UI)로 넘긴다.
    private readonly SynchronizationContext? _uiContext;
    private TreeNodeViewModel? _selectedNode;

    /// <summary>즐겨찾기 없이, 자동 새로고침 없이 쓴다(감시 없는 트리).</summary>
    public FolderTreeViewModel(IFolderTreeService service, IAppLogger logger)
        : this(service, logger, new FavoritesList([]), NullFolderWatcher.Instance, TimeProvider.System)
    {
    }

    public FolderTreeViewModel(IFolderTreeService service, IAppLogger logger, FavoritesList favorites, IFolderWatcher watcher, TimeProvider time)
    {
        _service = service;
        _logger = logger;
        _favorites = favorites;
        _watcher = watcher;
        _time = time;
        _uiContext = SynchronizationContext.Current;
        Favorites = new TreeNodeViewModel(this, parent: null, new TreeEntry(string.Empty, UiText.Favorites, TreeNodeKind.Favorites));
        ThisPc = new TreeNodeViewModel(this, parent: null, new TreeEntry(string.Empty, UiText.ThisPc, TreeNodeKind.ThisPc));
        Roots = new ReadOnlyObservableCollection<TreeNodeViewModel>([Favorites, ThisPc]);
        _favorites.Changed += (_, _) => Observe(Favorites.ReloadChildrenAsync(), "즐겨찾기를 다시 읽지 못했습니다.");
    }

    /// <summary>선택한 노드(폴더·md 파일)가 바뀌었다. 사용자가 고른 경우와 코드로 고른 경우 모두 알린다.</summary>
    public event EventHandler<TreeNodeViewModel>? SelectionChanged;

    /// <summary>
    /// 자동 새로고침(01 F-18)이 고른 노드가 있는 폴더의 자식을 바꿨다 — 화면 트리가 그 선택을 풀었으므로 앱이 이 노드를 다시 고른다
    /// (F5의 <see cref="RefreshSelectedAsync"/>와 같은 이유, 02 §17.6). 고른 파일이 없어졌으면 그 폴더다.
    /// </summary>
    public event EventHandler<TreeNodeViewModel>? SelectionRestoreRequested;

    public ReadOnlyObservableCollection<TreeNodeViewModel> Roots { get; }

    /// <summary>트리 맨 위 "즐겨찾기" (01 F-16). 자식은 <see cref="FavoritesList"/> 순서를 따른다.</summary>
    public TreeNodeViewModel Favorites { get; }

    /// <summary>트리가 보여 주는 즐겨찾기 목록. 우클릭 메뉴가 바꾸고 App이 설정에 저장한다.</summary>
    public FavoritesList FavoriteFolders => _favorites;

    public TreeNodeViewModel ThisPc { get; }

    /// <summary>잘라내 둔 항목의 경로 (01 F-44). 그 경로의 노드는 다시 만들어져도 흐리게 보인다.</summary>
    public string? CutPath { get; private set; }

    /// <summary>잘라내 둔 항목을 바꾼다(<c>null</c>이면 없음). 앞뒤 경로를 보여 주는 노드에 알린다.</summary>
    public void SetCutPath(string? path)
    {
        var previous = CutPath;
        CutPath = path;
        foreach (var node in new[] { previous, path }.OfType<string>().SelectMany(FindLoadedNodes))
        {
            node.NotifyCutChanged();
        }
    }

    /// <summary>
    /// 그 경로를 보여 주는, 이미 읽어 둔 노드들 — 같은 폴더가 내 PC 아래와 즐겨찾기 아래에 함께 있을 수 있다. 읽지 않은 폴더를 펼치지 않는다.
    /// </summary>
    public IReadOnlyList<TreeNodeViewModel> FindLoadedNodes(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var found = new List<TreeNodeViewModel>();
        CollectLoadedNodes(Roots, path, found);
        return found;
    }

    // 그 경로를 품지 않는 가지는 내려가지 않는다 — 읽어 둔 노드가 수만 개여도 경로의 깊이만큼만 본다
    private static void CollectLoadedNodes(IEnumerable<TreeNodeViewModel> nodes, string path, List<TreeNodeViewModel> found)
    {
        foreach (var node in nodes.Where(node => !node.IsPlaceholder))
        {
            if (node.FullPath.Length == 0)
            {
                CollectLoadedNodes(node.Children, path, found);
            }
            else if (IsSamePath(node.FullPath, path))
            {
                found.Add(node);
            }
            else if (!node.IsMarkdownFile && PathScope.IsInside(path, node.FullPath))
            {
                CollectLoadedNodes(node.Children, path, found);
            }
        }
    }

    /// <summary>
    /// 그 폴더와 그 안에서 펼쳐 둔 폴더의 경로 (01 F-43 보완). 이름을 바꾸거나 옮긴 뒤 <see cref="ExpandFoldersAsync"/>로 같은 모양을 되살린다 —
    /// 전에는 바꾼 폴더가 접힌 채로 다시 나타났다.
    /// </summary>
    internal IReadOnlyList<string> ExpandedFoldersInside(string folderPath)
    {
        var expanded = new List<string>();
        var pending = new Stack<TreeNodeViewModel>(FindLoadedNodes(folderPath));
        while (pending.TryPop(out var node))
        {
            if (!node.IsExpanded || node.IsMarkdownFile || node.IsPlaceholder)
            {
                continue;
            }

            if (!expanded.Contains(node.FullPath, StringComparer.OrdinalIgnoreCase))
            {
                expanded.Add(node.FullPath);
            }

            foreach (var child in node.Children)
            {
                pending.Push(child);
            }
        }

        return expanded;
    }

    /// <summary>폴더들을 펼친다(가는 길의 폴더도). 없어진 폴더는 건너뛴다. 선택은 바꾸지 않는다.</summary>
    internal async Task ExpandFoldersAsync(IEnumerable<string> folderPaths, CancellationToken cancellationToken)
    {
        foreach (var path in folderPaths.OrderBy(path => path.Length))
        {
            await ExpandToFolderAsync(path, cancellationToken);
        }
    }

    private static bool IsSamePath(string first, string second) =>
        string.Equals(Path.TrimEndingDirectorySeparator(first), Path.TrimEndingDirectorySeparator(second), StringComparison.OrdinalIgnoreCase);

    public TreeNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        private set => SetProperty(ref _selectedNode, value);
    }

    /// <summary>즐겨찾기와 드라이브를 읽고 둘 다 펼친다.</summary>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (!Favorites.HasStartedLoading)
        {
            await Favorites.EnsureChildrenLoadedAsync();
            Favorites.IsExpanded = true;
        }

        await ThisPc.EnsureChildrenLoadedAsync();
        cancellationToken.ThrowIfCancellationRequested();
        ThisPc.IsExpanded = true;
    }

    /// <summary>
    /// 경로의 각 단계를 차례로 펼치고 마지막 폴더도 펼쳐 그 안의 md 파일을 보여 준 뒤 그 폴더를 선택한다 (01 F-01·F-02 시작 폴더 자동 펼침).
    /// 목록에 없지만 실제로 있는 폴더(숨김 폴더, 드라이브 목록에 없는 UNC 공유)는 노드를 만들어 넣는다. 폴더가 없으면 <c>null</c>이고 선택은 그대로다.
    /// </summary>
    public async Task<TreeNodeViewModel?> RevealAsync(string folderPath, CancellationToken cancellationToken)
    {
        var node = await ExpandToFolderAsync(folderPath, cancellationToken);
        if (node is not null)
        {
            node.IsSelected = true;
        }

        return node;
    }

    /// <summary>
    /// md 파일이 있는 폴더까지 펼치고 그 파일 노드를 돌려준다. **선택하지 않는다** — 호출자가 앵커와 함께 한 번만 열도록 직접 고른다.
    /// 목록에 없는 파일(숨김 파일, 트리를 읽은 뒤 생긴 파일)은 노드를 만들어 넣는다. 호출자(명령줄 해석·링크 분류)가 파일이 있는지 이미
    /// 확인했으므로 다시 확인하지 않는다. 폴더가 없으면 <c>null</c>.
    /// </summary>
    public async Task<TreeNodeViewModel?> ExpandToFileAsync(string filePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(filePath);
        if (Path.GetDirectoryName(fullPath) is not { } folderPath
            || await ExpandToFolderAsync(folderPath, cancellationToken) is not { } folder)
        {
            return null;
        }

        if (FindChildByPath(folder, fullPath) is { } existing)
        {
            return existing;
        }

        var node = CreateNode(folder, new TreeEntry(fullPath, Path.GetFileName(fullPath), TreeNodeKind.MarkdownFile));
        folder.InsertChildInOrder(node);
        return node;
    }

    /// <summary>
    /// `F5`: 선택한 폴더(md 파일을 골랐으면 그 파일이 있는 폴더)의 자식을 다시 읽는다. 다시 읽은 뒤 선택해야 할 노드를 돌려준다 —
    /// 같은 md 파일 노드, 그 파일이 없어졌으면 그 폴더. 고르는 일은 호출자가 한다(파일을 다시 열지 않도록).
    /// 다시 읽는 사이 사용자가 다른 노드를 골랐으면 <c>null</c>이다 — 그 선택을 되돌리지 않는다.
    /// </summary>
    public async Task<TreeNodeViewModel?> RefreshSelectedAsync(CancellationToken cancellationToken)
    {
        if (SelectedNode is not { } selected)
        {
            return null;
        }

        var folder = selected.IsMarkdownFile ? selected.Parent ?? selected : selected;
        await folder.ReloadChildrenAsync();
        cancellationToken.ThrowIfCancellationRequested();
        await folder.ExpanderCheckCompleted;

        // 자식 컬렉션이 통째로 바뀌면 화면 트리가 선택을 다시 읽은 폴더로 옮기므로, 선택이 원래 노드나 그 폴더에 있으면 앱이 다시 고른다.
        // 사용자가 바로 그 폴더를 고른 경우와는 구별하지 못한다 — 그때는 파일이 다시 선택된다.
        if (SelectedNode is { } current && !ReferenceEquals(current, selected) && !ReferenceEquals(current, folder))
        {
            return null;
        }

        if (!selected.IsMarkdownFile || folder.Children.Contains(selected))
        {
            return selected;
        }

        // 대소문자만 바뀐 이름은 새 노드로 바뀐다
        return FindChildByPath(folder, selected.FullPath) ?? folder;
    }

    /// <summary>
    /// 화면에 그려지는 순서(펼친 노드의 자식만 따라 내려감)로 센 행 번호(0부터). 조상 중 접힌 노드가 있어 보이지 않으면 <c>null</c>.
    /// 가상화한 트리에서 노드 위치로 바로 스크롤하는 데 쓴다 — 컨테이너를 앞에서부터 만들며 찾으면 형제가 많을 때(981개에 0.57초,
    /// 3만 개에 2초 이상) UI가 멈췄다(2026-11-17 측정).
    /// </summary>
    public int? GetVisibleRowIndex(TreeNodeViewModel node)
    {
        var path = new List<TreeNodeViewModel>();
        for (var current = node; current is not null; current = current.Parent)
        {
            path.Insert(0, current);
        }

        var row = 0;
        IReadOnlyList<TreeNodeViewModel> siblings = Roots;
        for (var level = 0; level < path.Count; level++)
        {
            var index = IndexOf(siblings, path[level]);
            if (index < 0)
            {
                return null;
            }

            for (var preceding = 0; preceding < index; preceding++)
            {
                row += CountVisibleRows(siblings[preceding]);
            }

            if (level == path.Count - 1)
            {
                return row;
            }

            if (!path[level].IsExpanded)
            {
                return null;
            }

            row++; // 조상 자신의 행
            siblings = path[level].Children;
        }

        return null;
    }

    // 기다리지 않는 작업의 예외는 버려지면 GC 때에야 보고된다 — 실패하면 바로 로그에 남긴다(리뷰 2026-11-18).
    // 읽기 실패 자체는 LoadChildrenAsync가 노드 상태로 보여 주므로 여기 오는 것은 예상하지 못한 결함뿐이다.
    private void Observe(Task task, string failureMessage) =>
        task.ContinueWith(failed => _logger.Error(failureMessage, failed.Exception!), CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

    internal void OnNodeExpanded(TreeNodeViewModel node)
    {
        LoadOnExpand(node);
        if (node.IsFolderLike)
        {
            StartWatching(node);
        }

        // 접을 때 멈춘, 아래로 펼쳐 둔 채인 폴더들의 감시를 이어 가고 그사이의 변경을 다시 읽는다.
        // 부모 다시 읽기를 기다리지 않는다 — 부모가 빼낸 노드의 읽기는 버려질 뿐이다(감시 알림이 부모·자식에 함께 올 때와 같다)
        foreach (var descendant in ExpandedDescendants(node).ToList())
        {
            LoadOnExpand(descendant);
            StartWatching(descendant);
        }
    }

    // 접어 둔 사이에 바뀌었을 수 있는 폴더는 자동 새로고침과 같이 다시 읽고(선택 유지 포함), 그 밖에는 처음 한 번만 읽는다 (01 F-18, 2026-12-04)
    private void LoadOnExpand(TreeNodeViewModel node)
    {
        var loading = node.TakeNeedsReloadOnExpand() ? AutoRefreshAsync(node) : node.EnsureChildrenLoadedAsync();
        Observe(loading, $"폴더를 펼치지 못했습니다: {node.FullPath}");
    }

    private static IEnumerable<TreeNodeViewModel> ExpandedDescendants(TreeNodeViewModel node)
    {
        foreach (var child in node.Children.Where(child => child is { IsExpanded: true, IsFolderLike: true }))
        {
            yield return child;
            foreach (var descendant in ExpandedDescendants(child))
            {
                yield return descendant;
            }
        }
    }

    // 펼친 폴더 하나만(하위 폴더 제외) 감시한다. 알림이 몰려도 AutoRefreshDelay 뒤 한 번만 다시 읽는다.
    // 감시를 시작하지 못하는 위치(일부 네트워크 공유)는 F5로만 다시 읽는다 — 감시기가 실패를 로그에 남긴다.
    private void StartWatching(TreeNodeViewModel node)
    {
        var debouncer = new Debouncer(_time, AppConstants.AutoRefreshDelay, () => Observe(AutoRefreshAsync(node), $"폴더를 자동으로 다시 읽지 못했습니다: {node.FullPath}"), _uiContext);
        var subscription = _watcher.Watch(node.FullPath, fileName: null, debouncer.Trigger);
        if (subscription is null)
        {
            debouncer.Dispose();
            node.StartWatching(null);
            return;
        }

        node.StartWatching(new CompositeDisposable(subscription, debouncer));
    }

    private async Task AutoRefreshAsync(TreeNodeViewModel folder)
    {
        if (!folder.IsExpanded)
        {
            return;
        }

        var selected = SelectedNode;
        var before = folder.Children.ToList();
        await folder.ReloadChildrenAsync();
        var changed = before.Count != folder.Children.Count || before.Where((child, index) => !ReferenceEquals(child, folder.Children[index])).Any();

        // 다시 펼칠 때는 부모와 펼쳐 둔 하위 폴더를 함께 다시 읽는다 — 부모가 먼저 끝나 이 폴더를 트리에서 뺐으면 선택 복원은 부모 몫이다(리뷰 2026-12-04)
        if (!changed || selected is null || !IsDescendantOf(selected, folder) || !IsAttached(folder))
        {
            return;
        }

        // 자식 컬렉션이 통째로 바뀌면 화면 트리가 선택을 다시 읽은 폴더로 옮긴다(F5의 RefreshSelectedAsync와 같다). 선택이 그 폴더에 가 있어도
        // 다시 고른다 — 원래 노드일 때만 고르면 실제 화면에서는 늘 건너뛰어, 고른 파일 대신 폴더가 선택되고 트리가 그 폴더 행으로 튀었다
        // (형제가 많은 폴더에서 드러남, 2026-11-22). 다시 읽는 사이 사용자가 바로 그 폴더를 고른 경우와는 구별하지 못한다.
        if (SelectedNode is { } current && !ReferenceEquals(current, selected) && !ReferenceEquals(current, folder))
        {
            return;
        }

        SelectionRestoreRequested?.Invoke(this, FindRestoreTarget(selected, folder));
    }

    // 고른 노드가 아직 트리에 붙어 있으면 그 노드, 바로 아래 파일이 이름 대소문자만 바뀌었으면 새 노드, 없어졌으면 그 폴더
    private static TreeNodeViewModel FindRestoreTarget(TreeNodeViewModel selected, TreeNodeViewModel folder)
    {
        for (var current = selected; !ReferenceEquals(current, folder); current = current.Parent!)
        {
            if (!current.Parent!.Children.Contains(current))
            {
                return ReferenceEquals(current, selected) ? FindChildByPath(folder, selected.FullPath) ?? folder : folder;
            }
        }

        return selected;
    }

    /// <summary>
    /// 그 경로 안(그 경로 자신 포함)을 감시하는 노드들의 감시를 멈추고 그 노드들을 돌려준다. 같은 폴더가 즐겨찾기 아래에 있어도 찾는다.
    /// Windows는 하위 폴더에 감시 핸들이 열려 있으면 위 폴더의 이름 바꾸기·옮기기를 "접근 거부"로 막는다(2026-12-05 실제 디스크에서 재현).
    /// </summary>
    internal IReadOnlyList<TreeNodeViewModel> SuspendWatchingInside(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        var suspended = new List<TreeNodeViewModel>();
        CollectWatchedInside(Roots, path, suspended);
        foreach (var node in suspended)
        {
            node.StopWatching();
        }

        return suspended;
    }

    /// <summary>작업이 실패해 그 자리에 남은 노드들의 감시를 다시 건다 — 그사이 접혔거나 트리에서 빠진 노드는 건너뛴다.</summary>
    internal void ResumeWatching(IEnumerable<TreeNodeViewModel> nodes)
    {
        foreach (var node in nodes.Where(node => node is { IsExpanded: true, Watch: null } && IsAttached(node)))
        {
            StartWatching(node);
        }
    }

    // 감시는 펼친 폴더에만 있다 — 접힌 가지는 내려가지 않는다
    private static void CollectWatchedInside(IEnumerable<TreeNodeViewModel> nodes, string path, List<TreeNodeViewModel> found)
    {
        foreach (var node in nodes.Where(node => node is { IsPlaceholder: false, IsExpanded: true }))
        {
            if (node.Watch is not null && node.FullPath.Length > 0 && PathScope.IsInside(node.FullPath, path))
            {
                found.Add(node);
            }

            CollectWatchedInside(node.Children, path, found);
        }
    }

    private static bool IsAttached(TreeNodeViewModel node)
    {
        for (var current = node; current.Parent is { } parent; current = parent)
        {
            if (!parent.Children.Contains(current))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsDescendantOf(TreeNodeViewModel node, TreeNodeViewModel ancestor)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    internal void OnNodeSelected(TreeNodeViewModel node)
    {
        if (ReferenceEquals(SelectedNode, node))
        {
            return;
        }

        // TreeView는 스스로 이전 선택을 풀지만, RevealAsync처럼 코드로 고를 때는 직접 풀어야 한다
        if (SelectedNode is { } previous)
        {
            previous.IsSelected = false;
        }

        SelectedNode = node;
        SelectionChanged?.Invoke(this, node);
    }

    /// <summary>
    /// 노드의 자식(하위 폴더와 md 파일)을 읽는다. 예외를 내지 않는다 — 실패는 노드의 <see cref="TreeNodeViewModel.Access"/>와 로그로 남긴다.
    /// 같은 노드의 더 새 읽기가 시작됐으면 이 읽기의 결과는 버린다.
    /// </summary>
    internal async Task LoadChildrenAsync(TreeNodeViewModel node)
    {
        var version = node.BeginLoad();
        node.IsLoading = true;
        try
        {
            var load = node.Kind switch
            {
                TreeNodeKind.Favorites => LoadFavoritesAsync(node, version),
                TreeNodeKind.ThisPc => LoadDrivesAsync(node, version),
                _ => LoadFolderAsync(node, version),
            };
            await load;
        }
        catch (Exception exception) when (!node.IsCurrentLoad(version))
        {
            _logger.LogSupersededFailure($"새 읽기에 밀린 폴더 읽기가 늦게 실패했습니다: {node.FullPath}", exception);
        }
        catch (Exception exception)
        {
            _logger.Error($"폴더 목록을 읽지 못했습니다: {node.FullPath}", exception);
            node.Access = FolderAccess.Unavailable;
            node.ReplaceChildren([]);
        }
        finally
        {
            if (node.IsCurrentLoad(version))
            {
                node.IsLoading = false;
            }
        }
    }

    private Task LoadFavoritesAsync(TreeNodeViewModel node, int version)
    {
        var favorites = node.ReuseOrCreateChildren(_favorites.Paths.Select(CreateFavoriteEntry), entry => CreateNode(node, entry));
        node.ReplaceChildren(favorites);
        node.ExpanderCheckCompleted = RemoveEmptyExpandersAsync(node, version, favorites);
        return Task.CompletedTask;
    }

    private async Task LoadDrivesAsync(TreeNodeViewModel node, int version)
    {
        var drives = await _service.GetDrivesAsync(CancellationToken.None);
        if (node.IsCurrentLoad(version))
        {
            node.ReplaceChildren(node.ReuseOrCreateChildren(drives, drive => CreateNode(node, drive)));
        }
    }

    private async Task LoadFolderAsync(TreeNodeViewModel node, int version)
    {
        var listing = await _service.GetChildrenAsync(node.FullPath, CancellationToken.None);
        if (!node.IsCurrentLoad(version))
        {
            return;
        }

        node.Access = listing.Access;
        var children = node.ReuseOrCreateChildren(listing.Entries, entry => CreateNode(node, entry));
        node.ReplaceChildren(children);
        node.ExpanderCheckCompleted = RemoveEmptyExpandersAsync(node, version, children);
    }

    // 목록을 먼저 보여 주고 화살표는 뒤에서 하나씩 정리한다. 하위 폴더가 많은 폴더(System32 등)에서도 펼치자마자 목록이 보이게 한다.
    // 부모를 다시 읽기 시작하면 멈춘다 — 새 읽기가 같은 확인을 처음부터 다시 하므로, 계속하면 디스크를 두 번 읽는다.
    // 확인 결과를 쓰기 전에도 다시 본다: 새 읽기가 다시 쓰는 접힌 노드에 자리 표시를 되돌려 놓았는데 옛 확인이 그것을 지우면 안 된다.
    private async Task RemoveEmptyExpandersAsync(TreeNodeViewModel parent, int version, IReadOnlyList<TreeNodeViewModel> children)
    {
        foreach (var child in children)
        {
            if (!parent.IsCurrentLoad(version))
            {
                return;
            }

            if (child.HasStartedLoading || child.IsMarkdownFile)
            {
                continue;
            }

            try
            {
                var hasChildren = await _service.HasChildrenAsync(child.FullPath, CancellationToken.None);
                if (!hasChildren && parent.IsCurrentLoad(version))
                {
                    child.RemoveLoadingPlaceholderIfNotLoaded();
                }
            }
            catch (Exception exception)
            {
                _logger.Warn($"하위 항목이 있는지 확인하지 못했습니다: {child.FullPath}", exception);
            }
        }
    }

    // 경로의 각 단계를 펼치고 마지막 폴더도 읽어 펼친다. 폴더가 없으면 null.
    private async Task<TreeNodeViewModel?> ExpandToFolderAsync(string folderPath, CancellationToken cancellationToken)
    {
        var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
        var root = EnsureTrailingSeparator(Path.GetPathRoot(fullPath) ?? string.Empty);
        await InitializeAsync(cancellationToken);

        var node = await FindOrAddRootAsync(root, cancellationToken);
        var segments = fullPath.Length > root.Length
            ? fullPath[root.Length..].Split(PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            : [];
        foreach (var segment in segments)
        {
            if (node is null)
            {
                return null;
            }

            await ExpandAsync(node, cancellationToken);
            node = FindChild(node, segment) ?? await AddExistingChildAsync(node, segment, cancellationToken);
        }

        if (node is not null)
        {
            await ExpandAsync(node, cancellationToken);
        }

        return node;
    }

    private static async Task ExpandAsync(TreeNodeViewModel node, CancellationToken cancellationToken)
    {
        // 접어 둔 사이에 바뀌었을 수 있으면 다시 읽은 목록에서 다음 단계를 찾는다. 선택은 이 경로를 부른 쪽이 정한다
        await (node.TakeNeedsReloadOnExpand() ? node.ReloadChildrenAsync() : node.EnsureChildrenLoadedAsync());
        cancellationToken.ThrowIfCancellationRequested();
        node.IsExpanded = true;
    }

    private async Task<TreeNodeViewModel?> FindOrAddRootAsync(string root, CancellationToken cancellationToken)
    {
        if (FindChildByPath(ThisPc, root) is { } existing)
        {
            return existing;
        }

        var listing = await _service.GetChildrenAsync(root, cancellationToken);
        if (listing.Access == FolderAccess.NotFound)
        {
            return null;
        }

        // 읽는 사이 겹친 다른 이동(시작 인수와 링크 등)이 같은 노드를 먼저 넣었을 수 있다
        if (FindChildByPath(ThisPc, root) is { } addedMeanwhile)
        {
            return addedMeanwhile;
        }

        var isUnc = root.StartsWith(UncPrefix, StringComparison.Ordinal);
        var entry = new TreeEntry(root, Path.TrimEndingDirectorySeparator(root), isUnc ? TreeNodeKind.NetworkDrive : TreeNodeKind.LocalDrive);
        var node = CreateNode(ThisPc, entry, hasChildren: listing.Entries.Count > 0);
        ThisPc.AppendChild(node);
        return node;
    }

    private async Task<TreeNodeViewModel?> AddExistingChildAsync(TreeNodeViewModel parent, string name, CancellationToken cancellationToken)
    {
        var path = Path.Combine(parent.FullPath, name);
        var listing = await _service.GetChildrenAsync(path, cancellationToken);
        if (listing.Access == FolderAccess.NotFound)
        {
            return null;
        }

        // 읽는 사이 겹친 다른 이동이나 부모 다시 읽기가 같은 노드를 먼저 넣었을 수 있다
        if (FindChildByPath(parent, path) is { } addedMeanwhile)
        {
            return addedMeanwhile;
        }

        var node = CreateNode(parent, new TreeEntry(path, name, TreeNodeKind.Folder), hasChildren: listing.Entries.Count > 0);
        parent.InsertChildInOrder(node);
        return node;
    }

    // 폴더·드라이브는 자식이 있다고 보고 자리 표시를 둔다(화살표 확인이 뒤에서 정리한다). md 파일은 자식이 없다.
    private TreeNodeViewModel CreateNode(TreeNodeViewModel parent, TreeEntry entry, bool hasChildren = true)
    {
        var node = new TreeNodeViewModel(this, parent, entry);
        if (hasChildren && entry.Kind != TreeNodeKind.MarkdownFile)
        {
            node.AddLoadingPlaceholder();
        }

        return node;
    }

    // 드라이브 루트(`C:\`)는 이름이 없어 경로를 그대로 보여 주고 드라이브 아이콘을 쓴다. 등록할 때 있는지 확인했으므로 종류만 정한다.
    private static TreeEntry CreateFavoriteEntry(string path)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        if (name.Length > 0)
        {
            return new TreeEntry(path, name, TreeNodeKind.Folder);
        }

        var kind = path.StartsWith(UncPrefix, StringComparison.Ordinal) ? TreeNodeKind.NetworkDrive : TreeNodeKind.LocalDrive;
        return new TreeEntry(path, path, kind);
    }

    private static TreeNodeViewModel? FindChild(TreeNodeViewModel parent, string name) =>
        FindChildByPath(parent, Path.Combine(parent.FullPath, name));

    private static TreeNodeViewModel? FindChildByPath(TreeNodeViewModel parent, string path) =>
        parent.Children.FirstOrDefault(child =>
            !child.IsPlaceholder && string.Equals(child.FullPath, path, StringComparison.OrdinalIgnoreCase));

    private static string EnsureTrailingSeparator(string path) =>
        path.Length == 0 || Path.EndsInDirectorySeparator(path) ? path : path + Path.DirectorySeparatorChar;

    // 같은 경로의 노드가 둘일 수 없지만 인스턴스로 찾는다 — 화면 행은 인스턴스마다 그려진다
    private static int IndexOf(IReadOnlyList<TreeNodeViewModel> nodes, TreeNodeViewModel node)
    {
        for (var index = 0; index < nodes.Count; index++)
        {
            if (ReferenceEquals(nodes[index], node))
            {
                return index;
            }
        }

        return -1;
    }

    // 자기 행 + 펼쳐져 있으면 자식들의 행("불러오는 중…" 자리 표시도 한 행으로 그려진다)
    private static int CountVisibleRows(TreeNodeViewModel node)
    {
        var rows = 1;
        if (node.IsExpanded)
        {
            foreach (var child in node.Children)
            {
                rows += CountVisibleRows(child);
            }
        }

        return rows;
    }
}
