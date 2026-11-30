using MDFileViewer.Core.Abstractions;
using MDFileViewer.Core.Services;
using Microsoft.Win32;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>
/// 실제 레지스트리에 쓰는 통합 테스트 (02 §8.4·§8.5). 루트는 <c>HKCU\Software\MDFileViewer.Tests\&lt;GUID&gt;\Classes</c>이고 끝나면 지운다 —
/// 실제 <c>Software\Classes</c>(이 PC의 md 연결)는 건드리지 않는다.
/// </summary>
public sealed class FileAssociationServiceTests : IDisposable
{
    private const string TestsRoot = @"Software\MDFileViewer.Tests";
    private const string ExePath = @"C:\Apps\MDFileViewer\MDFileViewer.exe";
    private const string ProgId = AppConstants.MarkdownProgId;
    private const string OtherProgId = "OtherEditor.md";

    private readonly string _testKey = TestsRoot + @"\" + Guid.NewGuid().ToString("N");
    private readonly RegistryAccess _registry;
    private readonly FileAssociationService _service;

    public FileAssociationServiceTests()
    {
        _registry = new RegistryAccess(_testKey + @"\Classes");
        _service = new FileAssociationService(_registry);
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_testKey, throwOnMissingSubKey: false);
        using var root = Registry.CurrentUser.OpenSubKey(TestsRoot, writable: false);
        if (root is { SubKeyCount: 0, ValueCount: 0 })
        {
            Registry.CurrentUser.DeleteSubKey(TestsRoot, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void Register_WritesProgIdWithIconAndQuotedOpenCommand()
    {
        // Act
        _service.Register(ExePath);

        // Assert — 02 §8.5 표
        Assert.Equal(AppConstants.MarkdownTypeName, _registry.GetValue(ProgId, null));
        Assert.Equal($"{ExePath},0", _registry.GetValue(ProgId + @"\DefaultIcon", null));
        Assert.Equal($"\"{ExePath}\" \"%1\"", _registry.GetValue(ProgId + @"\shell\open\command", null));
    }

    [Theory]
    [InlineData(".md")]
    [InlineData(".markdown")]
    public void Register_LinksEachMarkdownExtensionToTheProgId(string extension)
    {
        // Act
        _service.Register(ExePath);

        // Assert — 확장자의 기본값이 기본 프로그램을 정하고, OpenWithProgids는 "연결 프로그램" 목록에 넣는다
        Assert.Equal(ProgId, _registry.GetValue(extension, null));
        Assert.Equal(string.Empty, _registry.GetValue(extension + @"\OpenWithProgids", ProgId));
    }

    [Fact]
    public void Unregister_RemovesOwnEntriesAndLeavesOtherApps()
    {
        // Arrange — 다른 앱이 "연결 프로그램" 목록에 넣어 둔 항목은 남아야 한다
        _registry.SetValue(@".md\OpenWithProgids", OtherProgId, string.Empty);
        _service.Register(ExePath);

        // Act
        _service.Unregister();

        // Assert
        Assert.Null(_registry.GetValue(ProgId, null));
        Assert.Null(_registry.GetValue(ProgId + @"\shell\open\command", null));
        Assert.Null(_registry.GetValue(".md", null));
        Assert.Null(_registry.GetValue(".markdown", null));
        Assert.Null(_registry.GetValue(@".md\OpenWithProgids", ProgId));
        Assert.Equal(string.Empty, _registry.GetValue(@".md\OpenWithProgids", OtherProgId));
    }

    [Fact]
    public void Unregister_RestoresTheDefaultThatWasThereBefore()
    {
        // Arrange — 등록 전에 다른 앱이 현재 사용자의 기본값이었다
        _registry.SetValue(".md", null, OtherProgId);
        _service.Register(ExePath);

        // Act
        _service.Unregister();

        // Assert — 지우기만 하면 그 앱의 연결이 사라진다
        Assert.Equal(OtherProgId, _registry.GetValue(".md", null));
    }

    [Fact]
    public void Register_Twice_KeepsTheOriginalPreviousDefault()
    {
        // Arrange — 덮어 설치는 등록을 다시 부른다. 두 번째 등록이 "이전 기본값"을 자기 ProgID로 덮으면 되돌릴 값을 잃는다
        _registry.SetValue(".md", null, OtherProgId);
        _service.Register(ExePath);
        _service.Register(ExePath);

        // Act
        _service.Unregister();

        // Assert
        Assert.Equal(OtherProgId, _registry.GetValue(".md", null));
    }

    [Fact]
    public void Unregister_WhenUserPickedAnotherAppSince_LeavesThatDefault()
    {
        // Arrange — 등록한 뒤 다른 앱이 기본값을 가져갔다
        _service.Register(ExePath);
        _registry.SetValue(".md", null, OtherProgId);

        // Act
        _service.Unregister();

        // Assert — 내 것이 아닌 기본값은 건드리지 않는다
        Assert.Equal(OtherProgId, _registry.GetValue(".md", null));
        Assert.Null(_registry.GetValue(@".md\OpenWithProgids", ProgId));
    }

    [Fact]
    public void Unregister_WhenNothingRegistered_DoesNotThrowOrTouchOthers()
    {
        // Arrange
        _registry.SetValue(".md", null, OtherProgId);

        // Act
        _service.Unregister();

        // Assert
        Assert.Equal(OtherProgId, _registry.GetValue(".md", null));
    }

    [Fact]
    public void Register_FailsMidway_RemovesWhatItWroteAndRestoresDefault()
    {
        // Arrange — 정책으로 막힌 키를 흉내 낸다. 일부만 등록된 채 남으면 md 파일이 열리지 않는 연결이 된다
        _registry.SetValue(".md", null, OtherProgId);
        var service = new FileAssociationService(new BlockedKeyRegistry(_registry, blockedKey: ".markdown"));

        // Act
        Assert.Throws<UnauthorizedAccessException>(() => service.Register(ExePath));

        // Assert — `.md` 쪽은 이미 다 쓴 뒤에 실패했다. 그것까지 지워지고 이전 기본값이 돌아와야 한다
        Assert.Null(_registry.GetValue(ProgId, null));
        Assert.Null(_registry.GetValue(ProgId + @"\shell\open\command", null));
        Assert.Equal(OtherProgId, _registry.GetValue(".md", null));
        Assert.Null(_registry.GetValue(@".md\OpenWithProgids", ProgId));
    }

    [Fact]
    public void Register_FailsOverExistingRegistration_KeepsTheWorkingAssociation()
    {
        // Arrange — 리뷰(2026-11-30): 덮어 설치의 다시 등록이 실패했다고 되돌리면 잘 되던 연결까지 지운다
        _service.Register(ExePath);
        var service = new FileAssociationService(new BlockedKeyRegistry(_registry, blockedKey: ".markdown"));

        // Act
        Assert.Throws<UnauthorizedAccessException>(() => service.Register(ExePath));

        // Assert
        Assert.Equal(ProgId, _registry.GetValue(".md", null));
        Assert.Equal($"\"{ExePath}\" \"%1\"", _registry.GetValue(ProgId + @"\shell\open\command", null));
    }

    [Fact]
    public void Register_FailsAndRollbackFailsToo_ReportsBothFailures()
    {
        // Arrange — 리뷰(2026-11-30): 되돌리다 난 예외만 나가면 왜 등록하지 못했는지가 로그에 남지 않는다
        var service = new FileAssociationService(new BlockedKeyRegistry(_registry, blockedKey: ".markdown", blocksDeletes: true));

        // Act
        var exception = Assert.Throws<IOException>(() => service.Register(ExePath));

        // Assert
        var both = Assert.IsType<AggregateException>(exception.InnerException);
        Assert.Equal(2, both.InnerExceptions.Count);
        Assert.All(both.InnerExceptions, inner => Assert.IsType<UnauthorizedAccessException>(inner));
    }

    [Fact]
    public void Register_AgainFromAnotherFolder_PointsTheCommandAtTheNewExe()
    {
        // Arrange — 설치 폴더를 바꿔 다시 설치한 경우
        const string movedExePath = @"D:\Tools\MDFileViewer\MDFileViewer.exe";
        _service.Register(ExePath);

        // Act
        _service.Register(movedExePath);

        // Assert
        Assert.Equal($"\"{movedExePath}\" \"%1\"", _registry.GetValue(ProgId + @"\shell\open\command", null));
        Assert.Equal($"{movedExePath},0", _registry.GetValue(ProgId + @"\DefaultIcon", null));
    }

    [Fact]
    public void Unregister_AfterUserClearedTheOldDefault_DoesNotBringItBack()
    {
        // Arrange — 리뷰(2026-11-30): 첫 등록 때 적어 둔 이전 기본값이 남아, 그 뒤 사용자가 지운 연결을 해제가 되살렸다
        _registry.SetValue(".md", null, OtherProgId);
        _service.Register(ExePath);
        _registry.DeleteValue(".md", null);
        _service.Register(ExePath);

        // Act
        _service.Unregister();

        // Assert
        Assert.Null(_registry.GetValue(".md", null));
    }

    [Fact]
    public void Unregister_DefaultWrittenInAnotherCase_IsStillRecognisedAsOwn()
    {
        // Arrange — 레지스트리의 ProgID는 대소문자를 가리지 않는다
        _service.Register(ExePath);
        _registry.SetValue(".md", null, ProgId.ToUpperInvariant());

        // Act
        _service.Unregister();

        // Assert
        Assert.Null(_registry.GetValue(".md", null));
    }

    [Fact]
    public void MarkdownProgId_IsASingleNonEmptyKeyName()
    {
        // Assert — 비거나 역슬래시가 들면 해제가 Classes 루트나 다른 키를 지운다 (ShellVerbKeyName과 같은 이유).
        // 점으로 시작하면 확장자 키(.md 등)와 같은 자리를 쓰게 된다
        Assert.False(string.IsNullOrWhiteSpace(AppConstants.MarkdownProgId));
        Assert.DoesNotContain('\\', AppConstants.MarkdownProgId);
        Assert.False(AppConstants.MarkdownProgId.StartsWith('.'));
    }

    // 한 키(와 그 아래)에 쓰는 것만 권한 오류를 낸다. 쓰기 횟수로 막으면 되돌리는 쓰기(이전 기본값 복원)까지 막혀, 되돌리기를 볼 수 없다
    // blocksDeletes를 켜면 그 키의 값 지우기도 막아, 되돌리기까지 실패하는 경우를 만든다
    private sealed class BlockedKeyRegistry(IRegistryAccess inner, string blockedKey, bool blocksDeletes = false) : IRegistryAccess
    {
        private bool IsBlocked(string keyPath) => keyPath.StartsWith(blockedKey, StringComparison.OrdinalIgnoreCase);

        public void SetValue(string keyPath, string? name, string value)
        {
            if (IsBlocked(keyPath))
            {
                throw new UnauthorizedAccessException("막힌 키");
            }

            inner.SetValue(keyPath, name, value);
        }

        public string? GetValue(string keyPath, string? name) => inner.GetValue(keyPath, name);

        public void DeleteValue(string keyPath, string? name)
        {
            if (blocksDeletes && IsBlocked(keyPath))
            {
                throw new UnauthorizedAccessException("막힌 키");
            }

            inner.DeleteValue(keyPath, name);
        }

        public void DeleteTree(string keyPath) => inner.DeleteTree(keyPath);
    }
}
