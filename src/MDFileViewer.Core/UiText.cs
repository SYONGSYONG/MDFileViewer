namespace MDFileViewer.Core;

/// <summary>
/// ViewModel이 보여 주는 문구 (.claude/03-design.md §10). 테스트가 같은 상수로 비교해 문구를 바꿔도 테스트를 고칠 필요가 없게 한다.
/// </summary>
public static class UiText
{
    public const string AppName = "MDFileViewer";
    public const string ThisPc = "내 PC";
    public const string Loading = "불러오는 중…";
    public const string FolderAccessDenied = "접근 권한이 없습니다";
    public const string Favorites = "즐겨찾기";
    public const string FavoritesEmptyHint = "폴더를 우클릭해 즐겨찾기에 추가하세요";

    public const string NoDocument = "왼쪽 트리에서 md 파일을 선택하세요";
    public const string NoDocumentHint = "Ctrl+O 폴더 열기 · F1 Markdown 문법";
    public const string DocumentNotFound = "파일을 찾을 수 없습니다";
    public const string DocumentAccessDenied = "파일을 열 권한이 없습니다";
    public const string DocumentInUse = "다른 프로그램이 파일을 사용 중이라 열 수 없습니다";
    public const string DocumentReadFailed = "파일을 읽지 못했습니다";
    public const string DocumentDisplayFailed = "문서를 표시하지 못했습니다";
    public const string DecodingErrorsNotice = "일부 글자를 읽을 수 없습니다 — 저장할 수 없습니다";

    // 빠른 열기·폴더 안 내용 검색 (01 F-30·F-31, 03 §2.8·§2.9)
    public const string SearchScopeMissing = "먼저 트리에서 폴더를 고르세요";
    public const string QuickOpenBoxName = "빠른 열기 — 파일 이름";
    public const string QuickOpenRecentTag = "최근";
    public const string RecentFoldersToolTip = "최근 폴더";
    public const string RecentFoldersEmpty = "최근에 연 폴더가 없습니다";
    public const string ClearRecentMenu = "최근 기록 지우기";
    public const string QuickOpenListName = "찾은 파일";
    public const string QuickOpenPlaceholder = "파일 이름으로 열기";
    public const string QuickOpenCollecting = "파일을 모으는 중…";
    public const string QuickOpenNoMatch = "맞는 파일이 없습니다";
    public const string QuickOpenMoreFormat = "…외 {0:N0}개";
    public const string QuickOpenTooManyFiles = "파일이 많아 일부만 찾습니다";

    // 뒤로·앞으로 (01 F-32)
    public const string GoBackToolTip = "뒤로 (Alt+←)";
    public const string GoForwardToolTip = "앞으로 (Alt+→)";
    public const string HistoryNoDocument = "갈 문서가 없습니다";

    // 편집·저장 (01 F-07·F-10, 03 §10.2·§10.3)
    public const string ReadOnlyNotice = "읽기 전용 파일이라 저장할 수 없습니다";
    public const string DecodingSaveBlockedNotice = "읽을 수 없는 글자가 있어 저장할 수 없습니다";
    public const string EditingBadge = "편집 중";
    public const string Saved = "저장됨";
    public const string SaveFailedTitle = "저장하지 못함";
    public const string SaveFailedAccessDenied = "저장하지 못했습니다. 파일에 쓸 권한이 없습니다.";
    public const string SaveFailedInUse = "저장하지 못했습니다. 다른 프로그램이 파일을 사용 중입니다.";
    public const string SaveFailedGeneric = "저장하지 못했습니다. 자세한 내용은 로그에 남겼습니다.";
    public const string UnsavedChangesTitle = "저장하지 않은 변경";
    public const string UnsavedChangesFormat = "{0}의 변경 내용을 저장할까요?";
    public const string SaveButton = "저장";
    public const string DontSaveButton = "저장 안 함";
    public const string ConvertToUtf8Title = "인코딩 바꾸기";
    public const string ConvertToUtf8Format = "{0}에 CP949로 나타낼 수 없는 글자가 있습니다. UTF-8로 바꿔 저장할까요?";
    public const string ConvertToUtf8Button = "UTF-8로 저장";
    public const string ExternalChangeConflict = "다른 프로그램이 이 파일을 바꿨습니다 — 저장할 때 덮어쓸지 묻습니다";
    public const string ExternalReloadFailed = "바깥에서 바뀐 파일을 다시 읽지 못했습니다 — F5로 다시 읽으세요";
    public const string DropSkippedFormat = "열지 않은 항목 {0}개를 건너뛰었습니다 (md 파일·폴더만 열 수 있습니다)";
    public const string DropNothingToOpen = "md 파일이나 폴더만 끌어다 놓을 수 있습니다";
    public const string ExternalOverwriteTitle = "바깥에서 바뀐 파일";
    public const string ExternalOverwriteFormat = "{0}을(를) 다른 프로그램이 바꿨습니다. 덮어쓰면 그 변경이 사라집니다. 덮어쓸까요?";
    public const string ExternalOverwriteConfirm = "덮어쓰기";
    public const string CursorPositionFormat = "줄 {0}, 열 {1}";
    public const string StatisticsFormat = "글자 {0}자 · 약 {1}분";
    public const string StatisticsUnderMinuteFormat = "글자 {0}자 · 1분 미만";

    public const string LargeFileTitle = "큰 파일 열기";
    public const string LargeFileMessageFormat = "파일이 큽니다({0:0.0}MB). 여는 데 시간이 걸릴 수 있습니다. 열까요?";
    public const string LargeFileConfirm = "열기";
    public const string LargeFileNotOpened = "큰 파일이라 열지 않았습니다";
    public const string LargeFileNotOpenedHint = "탭을 다시 누르면 다시 묻습니다";

    public const string PathNotFoundTitle = "경로를 찾을 수 없음";
    public const string PathNotFoundFormat = "경로를 찾을 수 없습니다: {0}";
    public const string LinkTargetMissingFormat = "파일을 찾을 수 없습니다: {0}";
    public const string LinkOpenFailed = "링크를 열지 못했습니다";
    public const string UnexpectedErrorTitle = "오류";

    // 파일 관리 — 새 문서·이름 바꾸기·삭제 (01 F-27)
    public const string NewDocumentMenu = "새 문서…";

    // 편집기 서식 (01 F-28). 링크를 넣을 때 주소 자리에 두는 글 — 선택해 두어 바로 덮어쓰게 한다
    public const string LinkUrlPlaceholder = "주소";
    public const string FormatToolbarName = "서식 도구 모음";
    public const string HeadingParagraph = "본문";
    public const string HeadingLevelFormat = "제목 {0}";
    public const string HeadingGestureFormat = "Ctrl+Alt+{0}";
    public const string HeadingToolTip = "제목 단계 (Ctrl+Alt+1~6)";
    public const string BoldToolTip = "굵게 (Ctrl+B)";
    public const string ItalicToolTip = "기울임 (Ctrl+I)";
    public const string StrikethroughToolTip = "취소선 (Ctrl+Shift+X)";
    public const string CodeToolTip = "인라인 코드 (Ctrl+`)";
    public const string CodeNeedsOneLine = "인라인 코드는 한 줄 안에서만 씁니다. 여러 줄은 [코드 블록] 버튼으로 감싸세요.";
    public const string LinkToolTip = "링크 (Ctrl+K)";
    public const string BulletListToolTip = "글머리 목록 (Ctrl+Shift+8)";
    public const string NumberedListToolTip = "번호 목록 (Ctrl+Shift+7) · 번호 다시 매기기 (Ctrl+Alt+7)";
    public const string RenumberNothing = "다시 매길 번호가 없습니다. 번호 목록의 항목 줄에 커서를 두세요.";
    public const string CodeBlockButtonText = "코드 블록";
    public const string CodeBlockToolTip = "코드 블록 넣기 — 블록 안에서는 언어 바꾸기·풀기";
    public const string CodeLanguageNone = "언어 없음";
    public const string CodeBlockRemove = "코드 블록 풀기";
    public const string EditorFontSizeFormat = "편집기 글꼴 크기 {0}";
    public const string TaskListToolTip = "작업 목록 (Ctrl+Shift+9)";
    public const string QuoteToolTip = "인용 (Ctrl+Shift+.)";
    public const string TableToolTip = "표 넣기 (Ctrl+Shift+T)";
    public const string TableButtonText = "표";
    public const string TableHeaderFormat = "제목 {0}";
    public const string LinkButtonText = "링크";
    public const string ReplaceBarButtonText = "찾기·바꾸기";
    public const string ReplaceBarToolTip = "찾기 (Ctrl+F) · 바꾸기 (Ctrl+H)";
    public const string EditorFindBoxName = "찾을 말";
    public const string ReplacementBoxName = "바꿀 말";
    public const string ReplaceOneButton = "바꾸기";
    public const string ReplaceOneToolTip = "선택한 곳을 바꾸고 다음으로 (바꿀 말에서 Enter)";
    public const string ReplaceAllButton = "모두 바꾸기";
    public const string MatchCaseToolTip = "대소문자 구분";
    public const string WholeWordToolTip = "단어 단위로 찾기";
    public const string RegexToolTip = "정규식으로 찾기 — 바꿀 말에 $1을 쓸 수 있다";
    public const string RegexInvalid = "정규식 오류";
    public const string RegexTimedOut = "정규식 시간 초과";
    public const string ReplaceAllTimedOut = "정규식이 너무 오래 걸려 아무것도 바꾸지 않았습니다. 식을 더 좁혀 주세요.";
    public const string EditorFindCountFormat = "{0}개";
    public const string ReplacedAllFormat = "{0}곳을 바꿨습니다.";
    public const string ImageInsertedFormat = "그림을 넣었습니다: {0}";
    public const string ImagesInsertedFormat = "그림 {0}개를 넣었습니다.";
    public const string ImagesSkippedFormat = "(그림이 아니거나 한 번에 넣을 수 있는 수를 넘은 항목 {0}개는 건너뛰었습니다)";
    public const string NoImagesToInsert = "넣을 수 있는 그림 파일이 없습니다.";
    public const string ImageSaveFailedMessage = "그림을 저장하지 못했습니다. 문서가 있는 폴더에 쓸 권한이 없거나 디스크에 자리가 없을 수 있습니다.";
    public const string ImageClipboardFailed = "클립보드의 그림을 읽지 못했습니다. 다시 붙여 보세요.";
    public const string RenameMenu = "이름 바꾸기…";
    public const string DeleteMenu = "삭제";
    public const string NewDocumentTitle = "새 문서";
    public const string RenameTitle = "이름 바꾸기";
    public const string DeleteTitle = "문서 삭제";
    public const string FileNameLabel = "파일 이름";
    public const string NewDocumentDefaultName = "새 문서";
    public const string CreateButton = "만들기";
    public const string RenameButton = "바꾸기";
    public const string DeleteButton = "삭제";
    public const string RecycleButton = "휴지통으로 보내기";
    public const string FileNameEmpty = "이름을 입력하세요.";
    public const string FileNameInvalidCharacters = "이름에 쓸 수 없는 글자가 있습니다: \\ / : * ? \" < > |";
    public const string FileNameReserved = "Windows가 따로 쓰는 이름이라 쓸 수 없습니다.";
    public const string FileNameTooLong = "이름이 너무 깁니다.";
    public const string FileNameExists = "같은 이름의 파일이나 폴더가 이미 있습니다.";
    public const string RenameUnsavedMessage = "저장하지 않은 변경이 있는 문서입니다. 먼저 저장한 뒤 이름을 바꾸세요.";
    public const string RecycleConfirmFormat = "'{0}'을(를) 휴지통으로 보낼까요?";
    public const string DeletePermanentlyConfirmFormat = "'{0}'을(를) 완전히 삭제할까요?\n이 위치에는 휴지통이 없어 되살릴 수 없습니다.";
    public const string DeleteUnsavedWarning = "저장하지 않은 변경 내용도 함께 사라집니다.";
    public const string DocumentCreatedFormat = "만들었습니다: {0}";
    public const string DocumentRenamedFormat = "이름을 바꿨습니다: {0}";
    public const string DocumentRecycledFormat = "휴지통으로 보냈습니다: {0}";
    public const string DocumentDeletedFormat = "삭제했습니다: {0}";
    public const string FileOperationFailedTitle = "작업하지 못함";
    public const string FileOperationRunning = "파일 작업 중…";
    public const string FileOperationRunningTitle = "파일 작업 중";
    public const string FileOperationBusy = "하던 파일 작업이 끝난 뒤에 다시 해 주세요.";
    public const string FileOperationCancelled = "파일 작업을 취소했습니다.";
    public const string CloseWhileFileOperationMessage = "복사·옮기기·삭제가 끝난 뒤에 닫아 주세요. 도중에 닫으면 일부만 처리된 채 남을 수 있습니다.";

    // 폴더 관리, 옮기기·복사 (01 F-43·F-44)
    public const string NewFolderMenu = "새 폴더…";
    public const string NewFolderTitle = "새 폴더";
    public const string NewFolderDefaultName = "새 폴더";
    public const string FolderNameLabel = "폴더 이름";
    public const string FolderNameEndsWithDot = "폴더 이름은 점으로 끝날 수 없습니다.";
    public const string FolderCreatedFormat = "폴더를 만들었습니다: {0}";
    public const string CreateFolderFailedMessage = "폴더를 만들지 못했습니다. 그 위치에 쓸 권한이 있는지 확인하세요.";
    public const string FolderUnsavedMessage = "이 폴더 안에 저장하지 않은 변경이 있는 문서가 있습니다. 먼저 저장한 뒤 이름을 바꾸세요.";
    public const string DeleteFolderTitle = "폴더 삭제";
    public const string RecycleFolderConfirmFormat = "폴더 '{0}'과(와) 그 안의 모든 것을 휴지통으로 보낼까요?\n트리에 보이지 않는 파일도 함께 갑니다.";
    public const string DeleteFolderPermanentlyConfirmFormat =
        "폴더 '{0}'과(와) 그 안의 모든 것을 완전히 삭제할까요?\n트리에 보이지 않는 파일도 함께 사라지고, 이 위치에는 휴지통이 없어 되살릴 수 없습니다.";
    public const string CutMenu = "잘라내기";
    public const string CopyMenu = "복사";
    public const string PasteMenu = "붙여넣기";
    public const string PasteTitle = "붙여넣기";
    public const string ClipboardCutFormat = "잘라냈습니다: {0} — 옮길 폴더에서 붙여 넣으세요";
    public const string ClipboardCopiedFormat = "복사해 두었습니다: {0} — 붙일 폴더에서 붙여 넣으세요";
    public const string CopyNameSuffix = " - 복사본";
    public const string MovedFormat = "옮겼습니다: {0}";
    public const string CopiedFormat = "복사했습니다: {0}";
    public const string PasteSameFolder = "이미 그 폴더에 있습니다.";
    public const string PasteIntoItself = "폴더를 자기 자신이나 그 안의 폴더로 옮기거나 복사할 수 없습니다.";
    public const string PasteSourceGone = "잘라내거나 복사해 둔 항목이 더 이상 없습니다.";
    public const string MoveUnsavedMessage = "저장하지 않은 변경이 있는 문서가 있습니다. 먼저 저장한 뒤 옮기세요.";
    public const string MoveFailedMessage = "옮기지 못했습니다. 다른 프로그램이 쓰고 있거나 권한이 없을 수 있습니다.";
    public const string CopyFailedMessage = "복사하지 못했습니다. 그 위치에 쓸 권한이 있는지, 같은 이름이 너무 많지 않은지 확인하세요.";
    public const string CreateFailedMessage = "문서를 만들지 못했습니다. 폴더에 쓸 권한이 있는지 확인하세요.";
    public const string RenameFailedMessage = "이름을 바꾸지 못했습니다. 다른 프로그램이 파일을 쓰고 있거나 권한이 없을 수 있습니다.";
    public const string DeleteFailedMessage = "삭제하지 못했습니다. 다른 프로그램이 파일을 쓰고 있거나 권한이 없을 수 있습니다.";

    // 옮긴 뒤 링크 고치기 (01 F-55, 02 §17.37)
    public const string LinkFixTitle = "링크 고치기";
    public const string LinkFixConfirmFormat = "옮긴 경로에 맞지 않게 된 링크가 문서 {0}개에 {1}곳 있습니다.{2}\n새 경로로 고칠까요?";
    public const string LinkFixMoreFilesFormat = "\n… 외 {0}개";
    public const string LinkFixSkippedUnsavedFormat = "\n저장하지 않은 변경이 있는 문서 {0}개는 고치지 않습니다.";
    public const string LinkFixButton = "고치기";
    public const string LinkFixChecking = "링크를 확인하는 중…";
    public const string LinkFixDoneFormat = "링크를 고쳤습니다: 문서 {0}개, {1}곳";
    public const string LinkFixPartFailedFormat = "링크를 고쳤습니다: 문서 {0}개, {1}곳 (고치지 못한 문서 {2}개)";

    // 인쇄·내보내기 (01 F-26)
    public const string PrintMenu = "인쇄…";
    public const string ExportPdfMenu = "PDF로 내보내기…";
    public const string ExportHtmlMenu = "HTML로 내보내기…";
    public const string ExportPdfTitle = "PDF로 내보내기";
    public const string ExportHtmlTitle = "HTML로 내보내기";
    public const string PdfFilterName = "PDF 문서";
    public const string HtmlFilterName = "HTML 문서";
    public const string ExportedFormat = "내보냈습니다: {0}";
    public const string ExportedWithSkippedImagesFormat = "내보냈습니다: {0} (파일에 넣지 못한 그림 {1}개)";
    public const string ExportDocumentChanged = "보고 있는 문서가 바뀌어 내보내지 않았습니다";
    public const string ExportFailedTitle = "내보내지 못함";
    public const string ExportFailedMessage = "파일을 내보내지 못했습니다. 저장 위치와 쓰기 권한을 확인하세요.";
    public const string PrintFailedTitle = "인쇄하지 못함";
    public const string PrintFailedMessage = "인쇄 창을 열지 못했습니다.";
    public const string UnexpectedErrorMessage = "작업 중 오류가 났습니다. 자세한 내용은 로그에 남겼습니다.";

    /// <summary>제목 표시줄 (03 §10.1): "&lt;이름&gt; - MDFileViewer".</summary>
    public const string WindowTitleFormat = "{0} - " + AppName;

    // 창·대화상자 고정 문구 (App의 XAML이 x:Static으로 참조한다, 03 §3·§10.2)
    public const string OkButton = "확인";
    public const string CancelButton = "취소";
    public const string CloseButton = "닫기";
    public const string OpenFolderTitle = "폴더 열기";
    public const string OpenFolderToolTip = "폴더 열기 (Ctrl+O)";
    public const string AddressBoxName = "주소";
    public const string AddressBoxToolTip = "폴더 경로를 입력하고 Enter";
    public const string FolderTreeName = "폴더 트리";
    public const string DocumentViewName = "문서";

    // 툴바 (03 §3)
    public const string EditButton = "편집";
    public const string ViewButton = "보기";
    public const string EditModeToolTip = "편집 모드 (Ctrl+E)";
    public const string SaveToolTip = "저장 (Ctrl+S)";
    public const string ZoomOutToolTip = "축소 (Ctrl+-)";
    public const string ZoomInToolTip = "확대 (Ctrl+=)";
    public const string ZoomResetToolTip = "100%로 (Ctrl+0)";
    public const string ThemeToolTip = "테마";
    public const string ThemeSystem = "시스템 설정 따르기";
    public const string ThemeLight = "밝게";
    public const string ThemeDark = "어둡게";
    public const string HelpToolTip = "도움말 (F1)";
    public const string ReleaseNotesToolTip = "릴리즈 노트";
    public const string MoreToolTip = "더보기";
    public const string SingleWindowMenu = "창 하나로 열기";
    public const string SingleWindowToolTip = "켜 두면 이미 열린 창에서 열고, 끄면 실행할 때마다 새 창을 엽니다. 다음 실행부터 적용됩니다.";
    public const string SingleWindowTurnedOn = "다음 실행부터 이미 열린 창에서 엽니다";
    public const string SingleWindowTurnedOff = "다음 실행부터 실행할 때마다 새 창을 엽니다";
    public const string SettingNotSaved = "설정을 저장하지 못했습니다";
    public const string RegisterShellMenu = "탐색기 메뉴 등록";
    public const string UnregisterShellMenu = "탐색기 메뉴 해제";
    public const string AboutMenu = "정보";
    public const string NavigationTreeTab = "트리";
    public const string NavigationSearchTab = "검색";
    public const string NavigationSearchTabToolTip = "폴더 안에서 찾기 (Ctrl+Shift+F)";
    public const string RefreshTreeToolTip = "새로고침 (F5)";
    public const string SearchBoxName = "폴더 안에서 찾을 말";
    public const string SearchBoxToolTip = "찾을 말을 쓰고 Enter (2글자 이상)";
    public const string SearchResultsName = "검색 결과";
    public const string SearchQueryTooShort = "2글자 이상 입력하세요";
    public const string SearchSummaryFormat = "파일 {0:N0}개, {1:N0}곳";
    public const string SearchSearchingFormat = "찾는 중… 파일 {0:N0}개, {1:N0}곳";
    public const string SearchNoResult = "결과 없음";
    public const string SearchTruncated = "결과가 많아 일부만 보여 줍니다";
    public const string SearchSkippedFormat = "건너뛴 파일 {0:N0}개";
    public const string SearchScopeTruncated = "폴더가 많아 일부만 찾았습니다";
    public const string SearchStopped = "그만둠";
    public const string SearchFailed = "다 찾지 못했습니다";
    public const string SearchFileHeaderFormat = "{0} ({1:N0}곳)";
    public const string SearchLineAutomationFormat = "{0}번 줄: {1}";
    public const string ExpandNavigationToolTip = "탐색 패널 펴기 (Ctrl+B)";
    public const string ToggleNavigationToolTip = "탐색 패널 접기/펴기 (Ctrl+B)";
    public const string TabStripName = "문서 탭";
    public const string EditorName = "편집기";
    public const string CloseTabToolTip = "닫기 (Ctrl+W)";

    // 목차 패널 (01 F-21, 03 §2.6·§10.3)
    public const string OutlineTitle = "목차";
    public const string OutlineListName = "문서 목차";
    public const string OutlineEmpty = "제목이 없습니다";
    public const string OutlineToolTip = "목차 (Ctrl+Shift+B)";

    // 찾기 줄 (01 F-20, 03 §2.5·§10.3)
    public const string FindBoxName = "찾기";
    public const string FindBoxToolTip = "문서 안 찾기 (Ctrl+F)";
    public const string FindNoMatches = "결과 없음";
    public const string FindStatusFormat = "{0}/{1}";
    public const string FindPreviousToolTip = "이전 (Shift+Enter)";
    public const string FindNextToolTip = "다음 (Enter)";
    public const string FindCloseToolTip = "닫기 (Esc)";

    // 트리·탭 우클릭 메뉴 (01 F-02·F-16·F-17)
    public const string OpenInExplorer = "탐색기에서 열기";
    public const string RevealInExplorer = "탐색기에서 위치 열기";
    public const string CopyPath = "경로 복사";
    public const string AddFavorite = "즐겨찾기에 추가";
    public const string RemoveFavorite = "즐겨찾기에서 제거";
    public const string MoveUp = "위로 이동";
    public const string MoveDown = "아래로 이동";
    public const string OpenInNewTab = "새 탭으로 열기";
    public const string OpenForEdit = "편집 모드로 열기";
    public const string CloseOtherTabs = "다른 탭 모두 닫기";
    public const string PinTab = "탭 고정";
    public const string MoveTabLeft = "왼쪽으로 이동";
    public const string MoveTabRight = "오른쪽으로 이동";

    // 탭을 새 창으로 옮기기 (01 F-52)
    public const string OpenInNewWindow = "새 창으로 열기";
    public const string NewWindowTitle = "새 창으로 열기";
    public const string NewWindowUnsavedMessage = "저장하지 않은 변경이 있는 문서입니다. 먼저 저장한 뒤 새 창으로 옮기세요.";
    public const string NewWindowFailed = "새 창을 열지 못했습니다.";

    // 도움말·정보·탐색기 메뉴 (01 F-12·F-13, 03 §2.4·§3·§10.2)
    public const string HelpWindowTitle = "Markdown 문법 도움말";
    public const string HelpContentsName = "목차";
    public const string ReleaseNotesWindowTitle = "릴리즈 노트";
    public const string ReleaseNotesContentsName = "버전";
    public const string AboutTitle = "MDFileViewer 정보";
    public const string AboutFormat =
        "MDFileViewer {0}\nWebView2 Runtime {1}\n로그 폴더: {2}\n\n© 2026 SYONG · MIT 라이선스\n라이선스·제3자 고지(앱 폴더):\nLICENSE.txt, THIRD-PARTY-NOTICES.txt";
    public const string ShellMenuTitle = "탐색기 메뉴";
    public const string ShellRegistered = "탐색기 메뉴를 등록했습니다. Windows 11에서는 \"더 많은 옵션 표시\" 안에 나옵니다.";
    public const string ShellUnregistered = "탐색기 메뉴를 해제했습니다.";
    public const string ShellChangeFailed = "탐색기 메뉴를 바꾸지 못했습니다.";
    public const string ShellReregisterFormat = "탐색기 메뉴가 다른 위치의 MDFileViewer({0})로 등록되어 있습니다. 지금 위치로 다시 등록할까요?";
    public const string ReregisterButton = "다시 등록";

    // md 기본 프로그램 등록·해제 결과 — 명령줄로 직접 실행했을 때만 보인다 (01 F-46, 03 §10.2)
    public const string FileAssociationTitle = "md 파일 연결";
    public const string FileAssociationRegistered =
        "md 파일을 MDFileViewer로 열도록 등록했습니다. 다른 앱이 계속 열리면 Windows 설정의 \"기본 앱\"에서 MDFileViewer를 고르세요.";
    public const string FileAssociationUnregistered = "md 파일 연결을 해제했습니다.";
    public const string FileAssociationChangeFailed = "md 파일 연결을 바꾸지 못했습니다.";
    public const string LaterButton = "나중에";

    // 편집 내용 되살리기 (01 F-50, 03 §10.2·§10.3)
    public const string RecoveryTitle = "편집 내용 되살리기";
    public const string RecoveryQuestionFormat = "지난번에 저장하지 않은 편집 내용이 {0}개 남아 있습니다.\n\n{1}\n\n되살릴까요?";
    public const string RecoveryMoreFormat = "…외 {0}개";
    public const string RestoreButton = "되살리기";
    public const string DiscardButton = "버리기";
    public const string RecoveryRestoredFormat = "편집 내용 {0}개를 되살렸습니다 — 확인한 뒤 저장하세요";
    public const string RecoveryKeptFormat = "원래 파일이 없어 되살리지 못한 편집 {0}개를 이 폴더에 md 파일로 옮겨 두었습니다: {1}";

    public const string WebViewRuntimeMissingTitle = "WebView2 Runtime 필요";
    public const string WebViewRuntimeMissingMessage = "문서를 표시하려면 Microsoft Edge WebView2 Runtime이 필요합니다.";
    public const string WebViewRuntimeDownload = "다운로드 페이지 열기";

    /// <summary>WebView2 Runtime 내려받기 안내 페이지 (2026-11-17 응답 확인).</summary>
    public const string WebViewRuntimeDownloadUrl = "https://developer.microsoft.com/microsoft-edge/webview2/";
}
