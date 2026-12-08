using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit.Document;
using MDFileViewer.Core;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.ViewModels;
using MDFileViewer.Services;

// 창의 EditorFontSize 속성과 이름이 겹친다 — 여기서는 Core의 글꼴 크기 단계를 가리킨다
using FontSizeSteps = MDFileViewer.Core.Services.EditorFontSize;

namespace MDFileViewer.Views;

/// <summary>
/// 편집 모드 레이아웃(편집기 | 미리보기, 탐색 패널 접기)과 편집기 (01 F-07~F-09, 02 §17.1, 03 §2.2).
/// </summary>
public partial class MainWindow
{
    // 03 §2.2: 구분선 6px, 접힌 탐색 패널 줄 24px (MainWindow.xaml의 처음 열 너비와 같다)
    private const double SplitterWidth = 6;
    private const double CollapsedNavigationWidth = 24;

    private double _treePanelWidth = AppConstants.DefaultTreePanelWidth;
    private double _editorSplitRatio = AppConstants.DefaultEditorSplitRatio;

    // 스크롤은 초당 수십 번 오는데 뷰어 스크립트는 비동기라 쌓인다 — 진행 중이면 마지막 위치만 기억했다가 한 번 더 맞춘다
    private bool _isSyncingScroll;
    private ScrollSyncPosition? _pendingScrollSync;

    // 편집 중인 탭마다 커서·스크롤 위치 (01 F-54). 편집기 하나를 탭들이 돌려 쓰므로 문서를 바꾸기 전에 기억했다가 돌아오면 되돌린다.
    // 문서(탭의 편집 버퍼)가 사라지면 함께 사라지게 약한 표로 둔다
    private readonly ConditionalWeakTable<TextDocument, EditorViewState> _editorViewStates = new();

    /// <summary>트리 패널 너비(DIP). 설정에 저장한다 (01 F-14). 접혀 있으면 접기 전 너비.</summary>
    public double TreePanelWidth
    {
        get => TreeColumn.ActualWidth > 0 ? TreeColumn.ActualWidth : _treePanelWidth;
        set
        {
            _treePanelWidth = Math.Max(value, AppConstants.MinTreePanelWidth);
            if (_viewModel?.IsNavigationPanelVisible ?? true)
            {
                TreeColumn.Width = new GridLength(_treePanelWidth);
            }
        }
    }

    /// <summary>편집기 : 미리보기 비율(편집기 몫). 설정에 저장한다.</summary>
    public double EditorSplitRatio
    {
        get => CurrentEditorRatio() ?? _editorSplitRatio;
        set => _editorSplitRatio = Math.Clamp(value, AppConstants.MinEditorSplitRatio, AppConstants.MaxEditorSplitRatio);
    }

    public bool ShowLineNumbers
    {
        get => Editor.ShowLineNumbers;
        set => Editor.ShowLineNumbers = value;
    }

    public bool WordWrap
    {
        get => Editor.WordWrap;
        set => Editor.WordWrap = value;
    }

    /// <summary>편집기 글꼴 크기(DIP). 설정에 저장한다 (01 F-40). 뷰어의 줌과 따로다.</summary>
    public double EditorFontSize
    {
        get => Editor.FontSize;
        set => Editor.FontSize = FontSizeSteps.Normalize(value);
    }

    /// <summary>편집기 구문 강조·선택색을 테마에 맞춘다 (03 §7).</summary>
    public void ApplyEditorTheme(EffectiveTheme theme)
    {
        Editor.SyntaxHighlighting = MarkdownHighlighting.For(theme);
        Editor.TextArea.SelectionBrush = (Brush)FindResource("Surface.Selected");
        Editor.TextArea.SelectionForeground = null;
        Editor.TextArea.TextView.CurrentLineBackground = (Brush)FindResource("Surface.Hover");
        Editor.TextArea.TextView.CurrentLineBorder = new Pen(Brushes.Transparent, 0);
        _searchHighlight.Brush = (Brush)FindResource("Find.Highlight");
        Editor.TextArea.TextView.InvalidateLayer(_searchHighlight.Layer);
    }

    // 탭 키는 공백 4칸(01 F-08), 커서 위치(01 F-15), 미리보기 스크롤 동기화(01 F-09), 서식 단축키·찾기·바꾸기(01 F-28).
    // 편집기 부품의 찾기 창(SearchPanel)은 바꾸기가 없어 설치하지 않는다 — 앱의 찾기·바꾸기 줄이 대신한다(02 §17.19)
    private void InitializeEditor()
    {
        Editor.Options.ConvertTabsToSpaces = true;
        Editor.Options.IndentationSize = AppConstants.EditorTabSize;
        Editor.Options.HighlightCurrentLine = true;
        InitializeFormatting();
        InitializeSearchHighlight();
        Editor.TextArea.Caret.PositionChanged += (_, _) => UpdateCursorPosition();
        Editor.TextArea.TextView.ScrollOffsetChanged += (_, _) => SyncPreviewScroll();

        // 편집기 위의 Ctrl+휠은 편집기 글꼴 크기다(01 F-40). 터널링에서 받아 편집기가 스크롤하지 않게 한다
        Editor.PreviewMouseWheel += OnEditorPreviewMouseWheel;
    }

    private void OnEditorPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || e.Delta == 0)
        {
            return;
        }

        e.Handled = true;
        SetEditorFontSize(e.Delta > 0 ? FontSizeSteps.Larger(Editor.FontSize) : FontSizeSteps.Smaller(Editor.FontSize));
    }

    private void SetEditorFontSize(double size)
    {
        Editor.FontSize = size;
        _viewModel?.ShowStatus(string.Format(UiText.EditorFontSizeFormat, size));
    }

    /// <returns>키를 처리했으면 <c>true</c>. 편집기에 포커스가 있을 때의 Ctrl+=·Ctrl+-·Ctrl+0 — 그 밖에서는 뷰어 줌이다(01 F-06).</returns>
    private bool TryHandleFontSizeKey(Key key, ModifierKeys modifiers)
    {
        // `Ctrl++`는 자판에 따라 Shift가 함께 눌린다
        var isControl = modifiers == ModifierKeys.Control;
        var isControlShift = modifiers == (ModifierKeys.Control | ModifierKeys.Shift);
        double? size = key switch
        {
            Key.OemPlus when isControl || isControlShift => FontSizeSteps.Larger(Editor.FontSize),
            Key.Add when isControl => FontSizeSteps.Larger(Editor.FontSize),
            Key.OemMinus or Key.Subtract when isControl => FontSizeSteps.Smaller(Editor.FontSize),
            Key.D0 or Key.NumPad0 when isControl => AppConstants.DefaultEditorFontSize,
            _ => null,
        };
        if (size is null)
        {
            return false;
        }

        SetEditorFontSize(size.Value);
        return true;
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DocumentViewModel.IsEditing) or nameof(DocumentViewModel.ActiveTab))
        {
            ApplyEditLayout();
        }
    }

    private void ApplyEditLayout()
    {
        if (_viewModel?.Document is not { } document)
        {
            return;
        }

        var buffer = document.IsEditing ? document.ActiveTab?.Buffer as AvalonTextBuffer : null;
        if (buffer is null)
        {
            if (Editor.Visibility == Visibility.Visible)
            {
                _editorSplitRatio = CurrentEditorRatio() ?? _editorSplitRatio;
                RememberEditorViewState();
            }

            EditorColumn.Width = new GridLength(0);
            EditorSplitterColumn.Width = new GridLength(0);
            Editor.Visibility = Visibility.Collapsed;
            EditorPane.Visibility = Visibility.Collapsed;
            EditorSplitter.Visibility = Visibility.Collapsed;

            // 보기 모드의 문서에 편집기 찾기의 형광펜이 남지 않게 한다. 찾기 줄은 열린 채로 두어, 편집으로 돌아오면 다시 칠한다
            ClearMatchHighlights();
            CursorPositionText.Text = string.Empty;
            return;
        }

        // 읽기 전용·손상된 파일도 편집은 된다(저장만 막는다, 01 F-07) — 고친 내용을 다른 곳에 옮겨 붙일 수 있게
        var isSwapped = !ReferenceEquals(Editor.Document, buffer.Document);
        if (isSwapped)
        {
            if (Editor.Visibility == Visibility.Visible)
            {
                RememberEditorViewState();
            }

            Editor.Document = buffer.Document;
            Editor.IsReadOnly = false;
            RestoreEditorViewState(buffer.Document);
        }

        if (Editor.Visibility != Visibility.Visible)
        {
            EditorColumn.Width = new GridLength(_editorSplitRatio, GridUnitType.Star);
            EditorSplitterColumn.Width = new GridLength(SplitterWidth);
            ViewerColumn.Width = new GridLength(1 - _editorSplitRatio, GridUnitType.Star);
            Editor.Visibility = Visibility.Visible;
            EditorPane.Visibility = Visibility.Visible;
            EditorSplitter.Visibility = Visibility.Visible;

            // 편집 탭 → 보기 탭 → 같은 편집 탭: 문서는 그대로라 위에서 되돌리지 않았다. 접혀 있던 편집기는 스크롤을 잃을 수 있어 다시 맞춘다(리뷰 2026-12-08)
            if (!isSwapped)
            {
                RestoreEditorViewState(buffer.Document);
            }
        }

        UpdateCursorPosition();
        UpdateHeadingButton();
        RefreshMatches();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => Editor.Focus()));
    }

    private void RememberEditorViewState()
    {
        if (Editor.Document is { } document)
        {
            _editorViewStates.AddOrUpdate(
                document, new EditorViewState(Editor.CaretOffset, Editor.TextArea.TextView.VerticalOffset, Editor.TextArea.TextView.HorizontalOffset));
        }
    }

    // 커서는 바로 두고, 스크롤은 편집기가 새 문서의 줄을 잰 뒤에 맞춘다 — 그 전에는 문서 높이를 몰라 맨 위로 잘린다
    private void RestoreEditorViewState(TextDocument document)
    {
        if (!_editorViewStates.TryGetValue(document, out var state))
        {
            return;
        }

        Editor.CaretOffset = Math.Clamp(state.CaretOffset, 0, document.TextLength);
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (ReferenceEquals(Editor.Document, document))
            {
                Editor.ScrollToVerticalOffset(state.VerticalOffset);
                Editor.ScrollToHorizontalOffset(state.HorizontalOffset);
            }
        }));
    }

    // 편집기 한 문서의 커서 위치(글자 오프셋)와 스크롤 위치(DIP)
    private sealed record EditorViewState(int CaretOffset, double VerticalOffset, double HorizontalOffset);

    private double? CurrentEditorRatio()
    {
        var editor = EditorColumn.ActualWidth;
        var viewer = ViewerColumn.ActualWidth;
        return editor > 0 && viewer > 0 ? Math.Clamp(editor / (editor + viewer), AppConstants.MinEditorSplitRatio, AppConstants.MaxEditorSplitRatio) : null;
    }

    // 접을 때 너비를 기억해 두고 펼 때 되돌린다. 애니메이션 없이 바로 바꾼다(03 §8 모션).
    private void ApplyNavigationPanel(bool isVisible)
    {
        if (isVisible)
        {
            TreeColumn.MinWidth = AppConstants.MinTreePanelWidth;
            TreeColumn.Width = new GridLength(_treePanelWidth);
            TreeSplitterColumn.Width = new GridLength(SplitterWidth);
            CollapsedNavigationColumn.Width = new GridLength(0);
            NavigationPanel.Visibility = Visibility.Visible;
            TreeSplitter.Visibility = Visibility.Visible;
            return;
        }

        if (TreeColumn.ActualWidth > 0)
        {
            _treePanelWidth = TreeColumn.ActualWidth;
        }

        TreeColumn.MinWidth = 0;
        TreeColumn.Width = new GridLength(0);
        TreeSplitterColumn.Width = new GridLength(0);
        CollapsedNavigationColumn.Width = new GridLength(CollapsedNavigationWidth);
        NavigationPanel.Visibility = Visibility.Collapsed;
        TreeSplitter.Visibility = Visibility.Collapsed;
    }

    private void UpdateCursorPosition()
    {
        var caret = Editor.TextArea.Caret;
        CursorPositionText.Text = string.Format(UiText.CursorPositionFormat, caret.Line, caret.Column);
    }

    private void SyncPreviewScroll()
    {
        if (_viewModel is null || Editor.Visibility != Visibility.Visible)
        {
            return;
        }

        _pendingScrollSync = ReadScrollSyncPosition();
        if (!_isSyncingScroll)
        {
            // SyncPreviewScrollAsync는 실패를 안에서 로그로 남기고 던지지 않는다
            _ = DrainScrollSyncAsync(_viewModel.Document);
        }
    }

    // 편집기 맨 위에 걸린 원본 줄과 그 줄이 지나간 정도(소수) — 자동 줄 바꿈으로 여러 줄이 된 문단 안에서도 미리보기가 따라온다 (01 F-36)
    private ScrollSyncPosition ReadScrollSyncPosition()
    {
        var textView = Editor.TextArea.TextView;
        var scrollable = textView.DocumentHeight - textView.ActualHeight;
        var ratio = scrollable > 0 ? Math.Clamp(textView.VerticalOffset / scrollable, 0, 1) : 0;
        if (textView.Document is not { } document)
        {
            return new ScrollSyncPosition(1, 1, ratio);
        }

        var topLine = textView.GetDocumentLineByVisualTop(textView.VerticalOffset);
        var top = textView.GetVisualTopByDocumentLine(topLine.LineNumber);
        var bottom = topLine.LineNumber < document.LineCount ? textView.GetVisualTopByDocumentLine(topLine.LineNumber + 1) : textView.DocumentHeight;
        var passed = bottom > top ? Math.Clamp((textView.VerticalOffset - top) / (bottom - top), 0, 1) : 0;
        return new ScrollSyncPosition(topLine.LineNumber + passed, document.LineCount, ratio);
    }

    private async Task DrainScrollSyncAsync(DocumentViewModel document)
    {
        _isSyncingScroll = true;
        try
        {
            while (_pendingScrollSync is { } position)
            {
                _pendingScrollSync = null;
                await document.SyncPreviewScrollAsync(position.Line, position.TotalLines, position.Ratio);
            }
        }
        finally
        {
            _isSyncingScroll = false;
        }
    }

    /// <param name="Line">편집기 맨 위의 원본 줄(1부터, 소수는 줄 안의 위치).</param>
    /// <param name="Ratio">편집기의 세로 위치 비율(0~1).</param>
    private readonly record struct ScrollSyncPosition(double Line, int TotalLines, double Ratio);
}
