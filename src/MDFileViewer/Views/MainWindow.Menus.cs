using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MDFileViewer.Core;
using MDFileViewer.Core.ViewModels;

namespace MDFileViewer.Views;

/// <summary>
/// 트리·탭 우클릭 메뉴, 트리 더블클릭, 탭 클릭·가운데 버튼·휠 (01 F-02·F-16·F-17). 메뉴 항목은 노드 종류·즐겨찾기 여부에 따라 달라
/// 열 때마다 만든다. 동작은 모두 MainViewModel 명령이다.
/// </summary>
public partial class MainWindow
{
    // 메뉴 오른쪽에 보이는 키 이름. 키 자체는 OnTreePreviewKeyDown이 처리한다
    private const string RenameGesture = "F2";
    private const string DeleteGesture = "Del";
    private const string CutGesture = "Ctrl+X";
    private const string CopyGesture = "Ctrl+C";
    private const string PasteGesture = "Ctrl+V";

    private void OnTreeItemMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // 이벤트는 바깥 항목까지 올라가므로 실제로 누른 가장 안쪽 항목에서만 처리한다
        if (_viewModel is null || sender is not TreeViewItem item || !ReferenceEquals(FindItem(e.OriginalSource), item)
            || item.DataContext is not TreeNodeViewModel { IsMarkdownFile: true } node)
        {
            return;
        }

        e.Handled = true;
        _viewModel.OpenInNewTabCommand.Execute(node);
    }

    private void OnTreeItemContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        e.Handled = true;
        if (_viewModel is null || sender is not TreeViewItem item || !ReferenceEquals(FindItem(e.OriginalSource), item)
            || item.DataContext is not TreeNodeViewModel node)
        {
            return;
        }

        var menu = new ContextMenu();
        if (node.IsMarkdownFile)
        {
            Add(menu, UiText.OpenInNewTab, _viewModel.OpenInNewTabCommand, node);
            Add(menu, UiText.OpenForEdit, _viewModel.OpenForEditCommand, node);
            menu.Items.Add(new Separator());
            Add(menu, UiText.RevealInExplorer, _viewModel.OpenInExplorerCommand, node);
            Add(menu, UiText.CopyPath, _viewModel.CopyPathCommand, node);
            menu.Items.Add(new Separator());
            AddTransferItems(menu, _viewModel, node);
            menu.Items.Add(new Separator());
            Add(menu, UiText.RenameMenu, _viewModel.RenameFileCommand, node, RenameGesture);
            Add(menu, UiText.DeleteMenu, _viewModel.DeleteFileCommand, node, DeleteGesture);
        }
        else if (node.IsFolderLike)
        {
            Add(menu, UiText.NewDocumentMenu, _viewModel.NewDocumentCommand, node);
            Add(menu, UiText.NewFolderMenu, _viewModel.NewFolderCommand, node);
            menu.Items.Add(new Separator());
            Add(menu, UiText.OpenInExplorer, _viewModel.OpenInExplorerCommand, node);
            Add(menu, UiText.CopyPath, _viewModel.CopyPathCommand, node);
            menu.Items.Add(new Separator());
            AddTransferItems(menu, _viewModel, node);
            menu.Items.Add(new Separator());
            Add(menu, _viewModel.IsFavorite(node) ? UiText.RemoveFavorite : UiText.AddFavorite, _viewModel.ToggleFavoriteCommand, node);
            if (node.IsFavoriteEntry)
            {
                Add(menu, UiText.MoveUp, _viewModel.MoveFavoriteUpCommand, node);
                Add(menu, UiText.MoveDown, _viewModel.MoveFavoriteDownCommand, node);
            }

            // 드라이브와 즐겨찾기 항목은 이름을 바꾸거나 지우지 않는다 (01 F-43)
            if (node.IsPlainFolder)
            {
                menu.Items.Add(new Separator());
                Add(menu, UiText.RenameMenu, _viewModel.RenameFolderCommand, node, RenameGesture);
                Add(menu, UiText.DeleteMenu, _viewModel.DeleteFolderCommand, node, DeleteGesture);
            }
        }
        else
        {
            return;
        }

        Open(menu, item);
    }

    // 잘라내기·복사·붙여넣기 (01 F-44). 옮길 수 없는 노드(드라이브·즐겨찾기 항목)에는 붙여넣기만 둔다
    private static void AddTransferItems(ContextMenu menu, MainViewModel viewModel, TreeNodeViewModel node)
    {
        if (viewModel.CutCommand.CanExecute(node))
        {
            Add(menu, UiText.CutMenu, viewModel.CutCommand, node, CutGesture);
            Add(menu, UiText.CopyMenu, viewModel.CopyCommand, node, CopyGesture);
        }

        Add(menu, UiText.PasteMenu, viewModel.PasteCommand, node, PasteGesture);
    }

    // 최근 폴더 메뉴 (01 F-34, 03 §3). 목록이 그때그때 달라 열 때마다 만든다. 경로의 밑줄이 단축 글자로 먹지 않게 두 번 쓴다
    private void OnRecentFoldersClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel is not { } viewModel)
        {
            return;
        }

        var menu = new ContextMenu();
        var folders = viewModel.RecentFolders.Paths;
        foreach (var folder in folders)
        {
            menu.Items.Add(new MenuItem
            {
                Header = folder.Replace("_", "__", StringComparison.Ordinal),
                Command = viewModel.OpenRecentFolderCommand,
                CommandParameter = folder,
            });
        }

        if (folders.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = UiText.RecentFoldersEmpty, IsEnabled = false });
        }

        menu.Items.Add(new Separator());
        menu.Items.Add(new MenuItem { Header = UiText.ClearRecentMenu, Command = viewModel.ClearRecentCommand });
        menu.PlacementTarget = RecentFoldersButton;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private void OnTabContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        e.Handled = true;
        if (_viewModel is null || sender is not FrameworkElement { DataContext: DocumentTabViewModel tab } element)
        {
            return;
        }

        var menu = new ContextMenu();
        Add(menu, UiText.CloseButton, _viewModel.CloseTabCommand, tab);
        Add(menu, UiText.CloseOtherTabs, _viewModel.CloseOtherTabsCommand, tab);
        if (tab.IsPreview)
        {
            Add(menu, UiText.PinTab, _viewModel.PinTabCommand, tab);
        }

        // 끌지 않고 순서를 바꾸는 길 (01 F-45). 끝에 있는 탭에서는 그쪽 항목이 꺼진다
        menu.Items.Add(new Separator());
        Add(menu, UiText.MoveTabLeft, _viewModel.MoveTabLeftCommand, tab);
        Add(menu, UiText.MoveTabRight, _viewModel.MoveTabRightCommand, tab);
        menu.Items.Add(new Separator());

        // 새 창의 자리는 이 창에서 조금 비켜 둔다 — 같은 자리에 겹쳐 뜨면 새 창이 생긴 줄 모른다 (01 F-52)
        var openInNewWindow = new MenuItem { Header = UiText.OpenInNewWindow };
        openInNewWindow.Click += (_, _) => _viewModel?.MoveTabToNewWindow(tab, NewWindowPositionFromMenu());
        menu.Items.Add(openInNewWindow);
        menu.Items.Add(new Separator());
        Add(menu, UiText.CopyPath, _viewModel.CopyTabPathCommand, tab);
        Add(menu, UiText.RevealInExplorer, _viewModel.RevealTabCommand, tab);

        // 트리 메뉴처럼 이름 바꾸기는 맨 아래에 둔다 (03 §2.1, 01 F-51)
        menu.Items.Add(new Separator());
        Add(menu, UiText.RenameMenu, _viewModel.RenameTabCommand, tab);
        Open(menu, element);
    }

    // 클릭은 그 탭으로, 더블클릭은 고정 (01 F-17)
    private void OnTabMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel is null || sender is not FrameworkElement { DataContext: DocumentTabViewModel tab } || IsInsideButton(e.OriginalSource))
        {
            return;
        }

        e.Handled = true;
        if (e.ClickCount == 2)
        {
            _viewModel.PinTabCommand.Execute(tab);
            return;
        }

        _viewModel.ActivateTabCommand.Execute(tab);
        BeginTabDragCandidate(tab, e);
    }

    // 가운데 버튼으로 닫기 (01 F-17)
    private void OnTabMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || _viewModel is null || sender is not FrameworkElement { DataContext: DocumentTabViewModel tab })
        {
            return;
        }

        e.Handled = true;
        _viewModel.CloseTabCommand.Execute(tab);
    }

    // 탭이 줄을 넘으면 휠로 가로 스크롤한다 (01 F-17)
    private void OnTabStripMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        TabScroller.ScrollToHorizontalOffset(TabScroller.HorizontalOffset - e.Delta);
    }

    // 활성 탭이 바뀌면 탭 줄에서 보이게 한다(Ctrl+Tab·탭 복원으로 화면 밖 탭이 활성이 될 수 있다)
    private void OnTabsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DocumentTabsViewModel.ActiveTab) || _viewModel?.Tabs.ActiveTab is not { } active)
        {
            return;
        }

        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
        {
            if (TabStrip.ItemContainerGenerator.ContainerFromItem(active) is FrameworkElement container)
            {
                container.BringIntoView();
            }
        }));
    }

    // 트리에 포커스가 있을 때 F2는 이름 바꾸기, Delete는 삭제 (01 F-27·F-43), Ctrl+X·C·V는 잘라내기·복사·붙여넣기 (01 F-44).
    // 고른 노드에 쓸 수 없는 명령(드라이브의 삭제, 복사해 둔 것이 없는 붙여넣기)이면 키를 가로채지 않는다
    private void OnTreePreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_viewModel is not { } viewModel || viewModel.Tree.SelectedNode is not { } node)
        {
            return;
        }

        var command = (Keyboard.Modifiers, e.Key) switch
        {
            (ModifierKeys.None, Key.F2) => node.IsMarkdownFile ? viewModel.RenameFileCommand : viewModel.RenameFolderCommand,
            (ModifierKeys.None, Key.Delete) => node.IsMarkdownFile ? viewModel.DeleteFileCommand : viewModel.DeleteFolderCommand,
            (ModifierKeys.Control, Key.X) => viewModel.CutCommand,
            (ModifierKeys.Control, Key.C) => viewModel.CopyCommand,
            (ModifierKeys.Control, Key.V) => viewModel.PasteCommand,
            _ => null,
        };
        if (command is null || !command.CanExecute(node))
        {
            return;
        }

        e.Handled = true;
        command.Execute(node);
    }

    private static void Add<T>(ContextMenu menu, string header, Core.Mvvm.RelayCommand<T> command, T parameter, string? gesture = null) =>
        menu.Items.Add(new MenuItem { Header = header, Command = command, CommandParameter = parameter, InputGestureText = gesture ?? string.Empty });

    private static void Open(ContextMenu menu, FrameworkElement target)
    {
        menu.PlacementTarget = target;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    private static TreeViewItem? FindItem(object source)
    {
        for (var current = source as DependencyObject; current is not null; current = ParentOf(current))
        {
            if (current is TreeViewItem item)
            {
                return item;
            }
        }

        return null;
    }

    // 글자 조각(Run 등)은 화면 트리에 없어 논리 트리로 올라간다
    private static DependencyObject? ParentOf(DependencyObject element) =>
        element is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);

    private static bool IsInsideButton(object source)
    {
        for (var current = source as DependencyObject; current is not null; current = ParentOf(current))
        {
            if (current is Button)
            {
                return true;
            }
        }

        return false;
    }
}
