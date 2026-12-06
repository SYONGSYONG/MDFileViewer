using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.ViewModels;

/// <summary>
/// 저장하지 않은 편집 내용의 백업과 되살리기 (01 F-50, 02 §17.34). 탭마다 마지막 입력 뒤 잠시 기다렸다 백업하고, 깨끗해지거나 닫히면 지운다.
/// 파일 쓰기는 한 줄로 세운 작업에서 차례로 한다 — 늦게 끝난 쓰기가 먼저 한 지우기를 되살리지 않게.
/// </summary>
public sealed partial class MainViewModel
{
    private readonly Dictionary<DocumentTabViewModel, TabBackup> _backups = [];
    private IRecoveryStore _recovery = NullRecoveryStore.Instance;
    private ITextFileCodec _recoveryCodec = null!;
    private Task _recoveryQueue = Task.CompletedTask;

    /// <summary>가장 최근에 세운 백업 작업. 테스트가 끝나기를 기다릴 때 쓴다.</summary>
    internal Task PendingRecovery => _recoveryQueue;

    /// <summary>
    /// 지난 실행이 남긴 편집 내용이 있으면 되살릴지 묻는다(시작할 때 한 번). 실패해도 시작을 막지 않는다 — 로그만 남긴다.
    /// </summary>
    public async Task OfferRecoveryAsync()
    {
        try
        {
            var leftovers = await Task.Run(_recovery.FindLeftovers);
            if (leftovers.Count == 0)
            {
                return;
            }

            var (changed, missing, unchanged) = await SortLeftoversAsync(leftovers);
            if (changed.Count == 0 && missing.Count == 0)
            {
                _recovery.Discard(unchanged);
                return;
            }

            var names = changed.Concat(missing).Select(entry => Path.GetFileName(entry.FilePath)).ToList();
            switch (_dialogs.AskRecovery(names))
            {
                case RecoveryChoice.Restore:
                    // 되살린 글을 이 실행의 백업에 쓴 뒤에 지난 백업을 지운다 — 그 사이에 또 끝나도 잃지 않게(리뷰 2026-12-06).
                    // 옮겨 두지 못한 항목은 지우지 않고 다음 실행 때 다시 묻는다
                    var notKept = await RestoreAsync(changed, missing);
                    await _recoveryQueue;
                    _recovery.Discard(leftovers.Except(notKept));
                    break;
                case RecoveryChoice.Discard:
                    _recovery.Discard(leftovers);
                    break;
                default:
                    // 같은 내용인 것만 지우고 나머지는 다음 실행 때 다시 묻는다
                    _recovery.Discard(unchanged);
                    break;
            }
        }
        catch (Exception exception)
        {
            _logger.Warn("지난 실행의 편집 내용을 되살리지 못했습니다.", exception);
        }
    }

    /// <summary>정상 종료 — 백업 대기를 멈추고, 세운 작업이 끝나면 이 실행의 백업 폴더를 지운다.</summary>
    public void EndRecoverySession()
    {
        foreach (var backup in _backups.Values)
        {
            backup.Debouncer.Dispose();
        }

        _backups.Clear();
        Enqueue(_recovery.DeleteSession, "편집 내용 백업 폴더를 지우지 못했습니다.");

        // 쓰기·지우기는 스레드 풀에서 돌아 화면 스레드를 기다리지 않는다. 디스크가 멈춰도 창 닫기가 붙잡히지 않게 상한을 둔다 —
        // 넘으면 폴더가 남아 다음 실행에서 버린 편집을 물을 수 있다(그쪽이 편집을 잃는 것보다 낫다)
        if (!_recoveryQueue.Wait(AppConstants.RecoveryShutdownWait))
        {
            _logger.Warn("편집 내용 백업 정리가 끝나기를 기다리지 못했습니다.");
        }
    }

    private void InitializeRecovery(MainServices services)
    {
        _recovery = services.Recovery;
        _recoveryCodec = services.Codec;
        ((INotifyCollectionChanged)Tabs.Tabs).CollectionChanged += OnTabsCollectionChanged;
    }

    private void OnTabsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 탭 줄은 넣기·빼기·옮기기만 한다(DocumentTabsViewModel). 빠진 탭의 백업은 지운다 — 닫기 전에 저장 여부를 이미 물었다
        foreach (var tab in _backups.Keys.Where(tab => !Tabs.Tabs.Contains(tab)).ToList())
        {
            DetachBackup(tab);
        }

        foreach (var tab in Tabs.Tabs.Where(tab => !_backups.ContainsKey(tab)))
        {
            AttachBackup(tab);
        }
    }

    private void AttachBackup(DocumentTabViewModel tab)
    {
        var backup = new TabBackup(
            Guid.NewGuid().ToString("N"),
            new Debouncer(_timeProvider, AppConstants.RecoveryBackupDelay, () => BackupNow(tab), _uiContext));
        _backups[tab] = backup;
        tab.BufferChanged += OnBackupTabChanged;
        tab.PropertyChanged += OnBackupTabPropertyChanged;
        OnBackupTabChanged(tab, EventArgs.Empty);
    }

    private void DetachBackup(DocumentTabViewModel tab)
    {
        tab.BufferChanged -= OnBackupTabChanged;
        tab.PropertyChanged -= OnBackupTabPropertyChanged;
        if (_backups.Remove(tab, out var backup))
        {
            backup.Debouncer.Dispose();
            DeleteBackup(backup);
        }
    }

    private void OnBackupTabPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DocumentTabViewModel.IsDirty) or nameof(DocumentTabViewModel.FilePath))
        {
            OnBackupTabChanged(sender, EventArgs.Empty);
        }
    }

    private void OnBackupTabChanged(object? sender, EventArgs e)
    {
        if (sender is not DocumentTabViewModel tab || !_backups.TryGetValue(tab, out var backup))
        {
            return;
        }

        if (tab.IsDirty)
        {
            backup.Debouncer.Trigger();
        }
        else
        {
            backup.Debouncer.Cancel();
            DeleteBackup(backup);
        }
    }

    // 대기가 끝났다(UI 스레드). 글은 여기서 꺼내고 쓰기는 작업 줄에 맡긴다
    private void BackupNow(DocumentTabViewModel tab)
    {
        if (!_backups.TryGetValue(tab, out var backup) || tab is not { IsDirty: true, Buffer: { } buffer })
        {
            return;
        }

        var text = buffer.GetText();
        var path = tab.FilePath;
        var known = tab.KnownMetadata;
        backup.IsWritten = true;
        Enqueue(() => _recovery.Save(backup.Id, path, text, known), $"편집 내용을 백업하지 못했습니다: {path}");
    }

    private void DeleteBackup(TabBackup backup)
    {
        if (!backup.IsWritten)
        {
            return;
        }

        backup.IsWritten = false;
        Enqueue(() => _recovery.Delete(backup.Id), "편집 내용 백업을 지우지 못했습니다.");
    }

    // 백업이 실패해도 편집은 막지 않는다 — 로그만 남긴다
    private void Enqueue(Action work, string failureMessage)
    {
        _recoveryQueue = _recoveryQueue.ContinueWith(
            _ =>
            {
                try
                {
                    work();
                }
                catch (Exception exception)
                {
                    _logger.Warn(failureMessage, exception);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);
    }

    // 지금 파일과 같은 내용은 되살릴 것이 없다. 파일이 없으면 탭으로 열 수 없다
    private async Task<(List<RecoveryEntry> Changed, List<RecoveryEntry> Missing, List<RecoveryEntry> Unchanged)> SortLeftoversAsync(
        IReadOnlyList<RecoveryEntry> leftovers)
    {
        var changed = new List<RecoveryEntry>();
        var missing = new List<RecoveryEntry>();
        var unchanged = new List<RecoveryEntry>();
        foreach (var entry in leftovers)
        {
            if (!_fileExists(entry.FilePath))
            {
                missing.Add(entry);
                continue;
            }

            var current = await ReadCurrentTextAsync(entry.FilePath);
            (string.Equals(current, entry.Text, StringComparison.Ordinal) ? unchanged : changed).Add(entry);
        }

        return (changed, missing, unchanged);
    }

    // 읽지 못하면 다르다고 본다 — 되살리기를 물어 사용자가 고르게 한다
    private async Task<string?> ReadCurrentTextAsync(string path)
    {
        try
        {
            return (await _recoveryCodec.ReadAsync(path, CancellationToken.None)).Text;
        }
        catch (Exception exception)
        {
            // 어떤 이유든 항목 하나 때문에 나머지를 되살리지 못하면 안 된다
            _logger.Warn($"되살릴 파일을 읽지 못했습니다: {path}", exception);
            return null;
        }
    }

    /// <returns>옮겨 두지 못한 항목 — 지우지 않고 남긴다.</returns>
    private async Task<List<RecoveryEntry>> RestoreAsync(List<RecoveryEntry> changed, List<RecoveryEntry> missing)
    {
        var restored = 0;
        foreach (var entry in changed)
        {
            if (await RestoreEntryAsync(entry))
            {
                restored++;
            }
            else
            {
                missing.Add(entry);
            }
        }

        if (restored > 0)
        {
            ShowStatus(string.Format(CultureInfo.InvariantCulture, UiText.RecoveryRestoredFormat, restored));
        }

        var notKept = new List<RecoveryEntry>();
        foreach (var entry in missing)
        {
            try
            {
                _recovery.Keep(entry);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.Warn($"되살리지 못한 편집을 옮겨 두지 못했습니다: {entry.FilePath}", exception);
                notKept.Add(entry);
            }
        }

        var kept = missing.Count - notKept.Count;
        if (kept > 0)
        {
            _dialogs.ShowInfo(
                UiText.RecoveryTitle,
                string.Format(CultureInfo.InvariantCulture, UiText.RecoveryKeptFormat, kept, _recovery.KeptFolder));
        }

        return notKept;
    }

    // 고정 탭으로 열어 편집 모드로 바꾸고 백업 내용을 편집 하나로 넣는다. 열지 못하면(읽기 실패·큰 파일 취소) false — 백업을 따로 옮겨 둔다
    private async Task<bool> RestoreEntryAsync(RecoveryEntry entry)
    {
        await OpenInTabAsync(entry.FilePath, anchorId: null, isPreview: false, syncTree: true);
        var tab = Tabs.ActiveTab;
        if (tab is null || !string.Equals(tab.FilePath, entry.FilePath, StringComparison.OrdinalIgnoreCase)
            || (!tab.IsEditing && !Document.BeginEdit()) || tab.Buffer is not { } buffer)
        {
            _logger.Warn($"편집 내용을 되살릴 탭을 열지 못했습니다: {entry.FilePath}");
            return false;
        }

        buffer.SetTextAsEdit(entry.Text);
        BackupNow(tab);

        // 백업한 뒤 다른 프로그램이 파일을 바꿨으면 저장할 때 덮어쓸지 묻게 한다(01 F-10)
        if (entry.KnownFile is { } known)
        {
            tab.KnownMetadata = known;
        }

        return true;
    }

    private sealed class TabBackup(string id, Debouncer debouncer)
    {
        public string Id { get; } = id;

        public Debouncer Debouncer { get; } = debouncer;

        /// <summary>이 탭의 백업을 쓰라고 세웠다. 지울 것이 없으면 지우기를 세우지 않는다.</summary>
        public bool IsWritten { get; set; }
    }
}
