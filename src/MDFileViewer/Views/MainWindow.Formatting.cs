using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ICSharpCode.AvalonEdit.Editing;
using MDFileViewer.Core;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Views;

/// <summary>
/// 편집기 서식 — 단축키, 서식 도구 모음, 제목 단계 드롭다운 (01 F-28, 02 §17.19, 03 §2.2).
/// 무엇을 어떻게 바꿀지는 Core <see cref="MarkdownFormatter"/>가 정하고, 여기서는 키·버튼을 서식에 잇고 결과를 편집기에 적용한다.
/// </summary>
public partial class MainWindow
{
    private void InitializeFormatting()
    {
        // 터널링 단계에서 받는다 — 창의 단축키(Ctrl+B 탐색 패널, Ctrl+F 문서 안 찾기)와 편집기 부품의 기본 키(Ctrl+I)보다 먼저 온다.
        // 편집기에 포커스가 없으면 불리지 않으므로 창 단축키는 그대로다
        Editor.PreviewKeyDown += OnEditorPreviewKeyDown;
        Editor.TextArea.Caret.PositionChanged += (_, _) => UpdateHeadingButton();
    }

    private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // Alt가 눌린 조합은 Key.System으로, 한글 입력 중에는 Key.ImeProcessed로 온다 — 실제 키를 꺼낸다
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key,
        };
        if (ResolveFormat(key, Keyboard.Modifiers) is { } format)
        {
            e.Handled = true;
            ApplyFormat(format);
            return;
        }

        // 표 안의 Tab은 다음 칸으로, Shift+Tab은 이전 칸으로 간다(01 F-38). 한글을 조합하는 중의 Tab은 Key.ImeProcessed로 와서 여기 걸리지 않는다
        if (e.Key == Key.Tab && (Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift) && TryMoveInTable(Keyboard.Modifiers == ModifierKeys.Shift))
        {
            e.Handled = true;
            return;
        }

        if (key == Key.T && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            e.Handled = true;
            InsertTable();
            return;
        }

        // 번호 목록 번호 다시 매기기(01 F-42) — 번호 목록(Ctrl+Shift+7)과 같은 숫자 키
        if (key == Key.D7 && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Alt))
        {
            e.Handled = true;
            RenumberList();
            return;
        }

        // 편집기 글꼴 크기(01 F-40). 한글을 조합하는 중의 키는 입력기의 것이다
        if (e.Key != Key.ImeProcessed && TryHandleFontSizeKey(key, Keyboard.Modifiers))
        {
            e.Handled = true;
            return;
        }

        // 목록·인용 줄의 Enter는 다음 항목 기호를 넣는다(01 F-33). 한글을 조합하는 중의 Enter는 Key.ImeProcessed로 와서 여기 걸리지 않는다
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None && TryContinueList())
        {
            e.Handled = true;
            return;
        }

        // 클립보드가 그림이면 그림으로 붙인다(01 F-29). 한글을 조합하는 중의 키는 입력기의 것이다
        if (e.Key != Key.ImeProcessed && TryHandleImagePaste(key, Keyboard.Modifiers))
        {
            e.Handled = true;
            return;
        }

        // 한글을 조합하는 중의 Esc·F3은 입력기의 것이다(조합 취소 등) — 찾기 줄의 키로 가로채지 않는다
        e.Handled = e.Key != Key.ImeProcessed && TryHandleReplaceKey(key, Keyboard.Modifiers);
    }

    // 01 F-28의 단축키 표와 같아야 한다(GitHub·Google Docs 기준)
    private static MarkdownFormat? ResolveFormat(Key key, ModifierKeys modifiers) => (modifiers, key) switch
    {
        (ModifierKeys.Control, Key.B) => MarkdownFormat.Bold,
        (ModifierKeys.Control, Key.I) => MarkdownFormat.Italic,
        (ModifierKeys.Control, Key.K) => MarkdownFormat.Link,
        (ModifierKeys.Control, Key.OemTilde) => MarkdownFormat.Code,
        (ModifierKeys.Control | ModifierKeys.Shift, Key.X) => MarkdownFormat.Strikethrough,
        (ModifierKeys.Control | ModifierKeys.Shift, Key.D7) => MarkdownFormat.NumberedList,
        (ModifierKeys.Control | ModifierKeys.Shift, Key.D8) => MarkdownFormat.BulletList,
        (ModifierKeys.Control | ModifierKeys.Shift, Key.D9) => MarkdownFormat.TaskList,
        (ModifierKeys.Control | ModifierKeys.Shift, Key.OemPeriod) => MarkdownFormat.Quote,
        (ModifierKeys.Control | ModifierKeys.Alt, >= Key.D1 and <= Key.D6) => MarkdownFormat.Paragraph + (key - Key.D0),
        _ => null,
    };

    // 선택이 있으면 편집기의 보통 Enter(선택을 지우고 줄 바꿈)에 맡긴다
    private bool TryContinueList()
    {
        if (Editor.Visibility != Visibility.Visible || Editor.IsReadOnly || Editor.SelectionLength > 0 || Editor.Document is not { } document)
        {
            return false;
        }

        // 편집기가 Enter에 넣는 것과 같은 줄 끝을 쓴다 — 문서에 두 가지가 섞이지 않게
        var newLine = ICSharpCode.AvalonEdit.Document.TextUtilities.GetNewLineFromDocument(document, Editor.TextArea.Caret.Line);
        if (ListContinuation.OnEnter(document.Text, Editor.CaretOffset, newLine) is not { } edit)
        {
            return false;
        }

        ApplyTextEdit(edit);
        return true;
    }

    // 여러 줄을 고른 Tab은 들여쓰기다 — 편집기에 맡긴다. 한 칸의 글을 고른 채(앞선 Tab이 고른다) 누르는 Tab은 여기서 받는다
    private bool TryMoveInTable(bool backward)
    {
        if (Editor.Visibility != Visibility.Visible || Editor.IsReadOnly || Editor.TextArea.Selection is RectangleSelection
            || Editor.Document is not { } document)
        {
            return false;
        }

        if (Editor.SelectionLength > 0
            && document.GetLineByOffset(Editor.SelectionStart) != document.GetLineByOffset(Editor.SelectionStart + Editor.SelectionLength))
        {
            return false;
        }

        var newLine = ICSharpCode.AvalonEdit.Document.TextUtilities.GetNewLineFromDocument(document, Editor.TextArea.Caret.Line);
        if (TableEditor.OnTab(document.Text, Editor.CaretOffset, backward, newLine) is not { } edit)
        {
            return false;
        }

        ApplyTextEdit(edit);
        return true;
    }

    private void OnTableButtonClick(object sender, RoutedEventArgs e) => InsertTable();

    // 표 넣기 (01 F-38). 고른 글은 건드리지 않고 커서가 있는 줄 아래에 넣는다. 코드 블록 안에서는 넣지 않는다
    private void InsertTable()
    {
        if (Editor.Visibility != Visibility.Visible || Editor.IsReadOnly || Editor.Document is not { } document)
        {
            return;
        }

        var headers = Enumerable.Range(1, AppConstants.InsertedTableColumns).Select(number => string.Format(UiText.TableHeaderFormat, number)).ToList();
        var newLine = ICSharpCode.AvalonEdit.Document.TextUtilities.GetNewLineFromDocument(document, Editor.TextArea.Caret.Line);
        if (TableEditor.Insert(document.Text, Editor.CaretOffset, newLine, headers) is { } edit)
        {
            ApplyTextEdit(edit);
        }
    }

    // 커서가 있는 번호 목록 전체를 첫 항목의 번호부터 차례로 매긴다 — 항목을 지우거나 옮긴 뒤에 쓴다
    private void RenumberList()
    {
        if (Editor.Visibility != Visibility.Visible || Editor.IsReadOnly || Editor.Document is not { } document)
        {
            return;
        }

        if (ListRenumbering.RenumberList(document.Text, Editor.CaretOffset) is { } edit)
        {
            ApplyTextEdit(edit);
        }
        else
        {
            _viewModel?.ShowStatus(UiText.RenumberNothing);
        }
    }

    // 코드 블록 메뉴 (01 F-39) — 블록 밖이면 고른 언어의 블록을 넣는다. 블록 안이면 그 블록의 언어를 보여 주고, 고르면 바꾸거나 블록을 푼다
    private void OnCodeLanguageButtonClick(object sender, RoutedEventArgs e)
    {
        if (Editor.Visibility != Visibility.Visible || Editor.Document is not { } document)
        {
            return;
        }

        var current = MarkdownFormatter.GetCodeLanguage(document.Text, Editor.SelectionStart);
        var menu = new ContextMenu { PlacementTarget = CodeLanguageButton, Placement = PlacementMode.Bottom };
        menu.Items.Add(CreateLanguageItem(UiText.CodeLanguageNone, string.Empty, current));
        menu.Items.Add(new Separator());
        foreach (var language in AppConstants.CodeLanguageChoices)
        {
            menu.Items.Add(CreateLanguageItem(language, language, current));
        }

        // 코드 버튼은 인라인 전용이라 블록을 푸는 길은 여기뿐이다. 블록 밖에서는 풀 것이 없다
        var remove = new MenuItem { Header = UiText.CodeBlockRemove, IsEnabled = current is not null };
        remove.Click += OnCodeBlockRemoveClick;
        menu.Items.Add(new Separator());
        menu.Items.Add(remove);

        // 메뉴를 닫기만 해도(Esc) 포커스가 편집기로 돌아가게 한다
        menu.Closed += (_, _) => Editor.Focus();
        menu.IsOpen = true;
    }

    private MenuItem CreateLanguageItem(string header, string language, string? current)
    {
        var item = new MenuItem
        {
            Header = header,
            Tag = language,
            IsChecked = current is not null && string.Equals(current, language, StringComparison.OrdinalIgnoreCase),
        };
        item.Click += OnCodeLanguageMenuItemClick;
        return item;
    }

    private void OnCodeLanguageMenuItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string language } || Editor.Visibility != Visibility.Visible
            || Editor.TextArea.Selection is RectangleSelection)
        {
            return;
        }

        var document = Editor.Document;
        var newLine = ICSharpCode.AvalonEdit.Document.TextUtilities.GetNewLineFromDocument(document, Editor.TextArea.Caret.Line);
        ApplyTextEdit(MarkdownFormatter.SetCodeLanguage(document.Text, Editor.SelectionStart, Editor.SelectionLength, language, newLine));
    }

    private void OnCodeBlockRemoveClick(object sender, RoutedEventArgs e)
    {
        if (Editor.Visibility != Visibility.Visible || Editor.TextArea.Selection is RectangleSelection)
        {
            return;
        }

        if (MarkdownFormatter.RemoveCodeBlock(Editor.Document.Text, Editor.SelectionStart, Editor.SelectionLength) is { } edit)
        {
            ApplyTextEdit(edit);
        }
    }

    private void OnFormatButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MarkdownFormat format })
        {
            ApplyFormat(format);
        }
    }

    private void ApplyFormat(MarkdownFormat format)
    {
        // 사각형 선택(Alt+끌기)은 여러 조각이라 시작·길이 한 쌍으로 나타낼 수 없다 — 엉뚱한 범위를 바꾸느니 하지 않는다
        if (Editor.Visibility != Visibility.Visible || Editor.TextArea.Selection is RectangleSelection)
        {
            return;
        }

        // 인라인 코드는 줄을 넘기지 못한다 — 아무 일도 없는 것처럼 보이지 않게 갈 곳을 알린다
        var text = Editor.Document.Text;
        if (format == MarkdownFormat.Code && MarkdownFormatter.SpansLines(text, Editor.SelectionStart, Editor.SelectionLength))
        {
            _viewModel?.ShowStatus(UiText.CodeNeedsOneLine);
            Editor.Focus();
            return;
        }

        ApplyTextEdit(MarkdownFormatter.Apply(text, Editor.SelectionStart, Editor.SelectionLength, format));
    }

    /// <summary>바꾸기 하나를 실행 취소 한 단계로 적용하고, 선택을 옮긴 뒤 포커스를 편집기로 돌린다.</summary>
    private void ApplyTextEdit(TextEdit edit)
    {
        var document = Editor.Document;
        if (!string.Equals(document.GetText(edit.Start, edit.Length), edit.Text, StringComparison.Ordinal))
        {
            // 바뀌는 것이 없을 때는 건너뛴다 — 빈 실행 취소 단계와 "변경 있음" 표시를 만들지 않는다
            document.BeginUpdate();
            try
            {
                document.Replace(edit.Start, edit.Length, edit.Text);
            }
            finally
            {
                document.EndUpdate();
            }
        }

        Editor.Select(edit.SelectionStart, edit.SelectionLength);
        Editor.TextArea.Caret.BringCaretToView();
        UpdateHeadingButton();
        Editor.Focus();
    }

    // 제목 단계 드롭다운 — 커서가 있는 줄의 단계를 버튼에 보여 주고, 누르면 본문·제목 1~6을 고르는 메뉴를 띄운다 (2026-11-24 사용자 결정)
    private void UpdateHeadingButton()
    {
        if (Editor.Visibility != Visibility.Visible || Editor.Document is not { } document)
        {
            return;
        }

        HeadingButtonText.Text = HeadingName(CurrentHeadingLevel(document));
    }

    private int CurrentHeadingLevel(ICSharpCode.AvalonEdit.Document.TextDocument document)
    {
        var line = document.GetLineByNumber(Math.Clamp(Editor.TextArea.Caret.Line, 1, document.LineCount));
        return MarkdownFormatter.GetHeadingLevel(document.GetText(line));
    }

    private void OnHeadingButtonClick(object sender, RoutedEventArgs e)
    {
        var current = CurrentHeadingLevel(Editor.Document);
        var menu = new ContextMenu { PlacementTarget = HeadingButton, Placement = PlacementMode.Bottom };
        for (var level = 0; level <= AppConstants.MaxHeadingLevel; level++)
        {
            var item = new MenuItem
            {
                Header = HeadingName(level),
                IsChecked = level == current,
                Tag = MarkdownFormat.Paragraph + level,
                InputGestureText = level == 0 ? string.Empty : string.Format(UiText.HeadingGestureFormat, level),
            };
            item.Click += OnHeadingMenuItemClick;
            menu.Items.Add(item);
        }

        // 메뉴를 닫기만 해도(Esc) 포커스가 편집기로 돌아가게 한다
        menu.Closed += (_, _) => Editor.Focus();
        menu.IsOpen = true;
    }

    private void OnHeadingMenuItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: MarkdownFormat format })
        {
            return;
        }

        // 메뉴는 "그 단계로 맞추기"다 — 이미 그 단계인 줄에서 같은 항목을 골라도 꺼지지 않게 한다(단축키는 토글이다)
        var level = format - MarkdownFormat.Paragraph;
        if (level == 0 || level != CurrentHeadingLevel(Editor.Document))
        {
            ApplyFormat(format);
        }
    }

    private static string HeadingName(int level) => level == 0 ? UiText.HeadingParagraph : string.Format(UiText.HeadingLevelFormat, level);
}
