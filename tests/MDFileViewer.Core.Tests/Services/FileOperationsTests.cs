using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>
/// 실제 파일 시스템의 새 문서·이름 바꾸기·삭제 (01 F-27, 02 §17.18). 휴지통으로 보내기는 여기서 돌리지 않는다 —
/// 테스트가 사용자의 휴지통에 파일을 남기게 된다.
/// </summary>
public sealed class FileOperationsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"mdfv-files-{Guid.NewGuid():N}");
    private readonly FileOperations _files = new();

    public FileOperationsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void CreateEmptyFile_CreatesZeroLengthFile()
    {
        // Arrange
        var path = InFolder("new.md");

        // Act
        _files.CreateEmptyFile(path);

        // Assert
        Assert.True(_files.Exists(path));
        Assert.Equal(0, new FileInfo(path).Length);
    }

    [Fact]
    public void CreateEmptyFile_Existing_ThrowsAndKeepsContent()
    {
        // Arrange
        var path = InFolder("kept.md");
        File.WriteAllText(path, "# 남아야 할 내용");

        // Act & Assert
        Assert.Throws<IOException>(() => _files.CreateEmptyFile(path));
        Assert.Equal("# 남아야 할 내용", File.ReadAllText(path));
    }

    [Fact]
    public void Rename_FolderWhileSubfolderIsWatched_IsRefusedUntilTheWatchStops()
    {
        // Arrange — 앱이 하위 폴더를 감시하는 동안 위 폴더의 이름을 바꾸면 Windows가 거부한다. 앱은 그래서 먼저 감시를 멈춘다(02 §17.33)
        var parent = InFolder("Parent");
        Directory.CreateDirectory(Path.Combine(parent, "Child"));
        var renamed = InFolder("Renamed");
        var watch = new FolderWatcher(new FakeAppLogger()).Watch(Path.Combine(parent, "Child"), fileName: null, () => { });
        Assert.NotNull(watch);

        // Act & Assert
        Assert.Throws<IOException>(() => _files.Rename(parent, renamed));
        watch.Dispose();
        _files.Rename(parent, renamed);
        Assert.True(Directory.Exists(Path.Combine(renamed, "Child")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecycleFlags_WarnBeforeDestroyingWhatTheBinCannotHold(bool showProgress)
    {
        // 휴지통보다 큰 폴더는 셸이 휴지통 대신 영구 삭제한다. 앱이 이미 확인을 받았으므로 셸의 확인(NOCONFIRMATION)은 끄되,
        // 영구 삭제가 될 때의 경고(WANTNUKEWARNING)는 남긴다 — 앞의 구현(VB OnlyErrorDialogs)은 이 경고 없이 지울 수 있었다(리뷰 2026-12-05).
        // 휴지통으로 실제로 보내는 것은 사용자의 휴지통을 건드려 여기서 돌리지 않는다
        var flags = ShellRecycleBin.GetFlags(showProgress);

        Assert.True((flags & ShellRecycleBin.AllowUndo) != 0);
        Assert.True((flags & ShellRecycleBin.NoConfirmation) != 0);
        Assert.True((flags & ShellRecycleBin.WantNukeWarning) != 0);
        Assert.Equal(!showProgress, (flags & ShellRecycleBin.Silent) != 0);
    }

    [Fact]
    public void ShellDelete_WithoutRecycleBin_RemovesTheFolderWithItsContents()
    {
        // Arrange — 휴지통 보내기와 같은 셸 함수·구조체를 휴지통 없이(영구 삭제) 불러, 호출 구조(경로 목록 끝, 플래그 자리)가 맞는지 본다.
        // 사용자의 휴지통은 건드리지 않는다
        var folder = InFolder("ShellGone");
        Directory.CreateDirectory(Path.Combine(folder, "Inner"));
        File.WriteAllText(Path.Combine(folder, "Inner", "a.md"), "# a");

        // Act
        ShellRecycleBin.Delete(folder, (ushort)(ShellRecycleBin.Silent | ShellRecycleBin.NoConfirmation | ShellRecycleBin.NoErrorUi));

        // Assert
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void ShellDelete_MissingPath_Throws()
    {
        Assert.Throws<IOException>(() => ShellRecycleBin.Delete(
            InFolder("없음"), (ushort)(ShellRecycleBin.Silent | ShellRecycleBin.NoConfirmation | ShellRecycleBin.NoErrorUi)));
    }

    [Fact]
    public void Exists_SeesFoldersToo()
    {
        // Arrange — 같은 이름의 폴더가 있어도 그 이름으로 파일을 만들 수 없다
        Directory.CreateDirectory(InFolder("sub.md"));

        // Act & Assert
        Assert.True(_files.Exists(InFolder("sub.md")));
        Assert.False(_files.Exists(InFolder("none.md")));
    }

    [Fact]
    public void Rename_MovesContentToNewName()
    {
        // Arrange
        var path = InFolder("old.md");
        File.WriteAllText(path, "# 내용");

        // Act
        _files.Rename(path, InFolder("new.md"));

        // Assert
        Assert.False(File.Exists(path));
        Assert.Equal("# 내용", File.ReadAllText(InFolder("new.md")));
    }

    [Fact]
    public void Rename_CaseOnly_ChangesNameOnDisk()
    {
        // Arrange
        File.WriteAllText(InFolder("guide.md"), "# 내용");

        // Act
        _files.Rename(InFolder("guide.md"), InFolder("Guide.md"));

        // Assert
        Assert.Equal("Guide.md", Path.GetFileName(Assert.Single(Directory.GetFiles(_folder))));
    }

    [Fact]
    public void Rename_TargetExists_ThrowsAndKeepsBoth()
    {
        // Arrange
        File.WriteAllText(InFolder("a.md"), "A");
        File.WriteAllText(InFolder("b.md"), "B");

        // Act & Assert
        Assert.Throws<IOException>(() => _files.Rename(InFolder("a.md"), InFolder("b.md")));
        Assert.Equal("A", File.ReadAllText(InFolder("a.md")));
        Assert.Equal("B", File.ReadAllText(InFolder("b.md")));
    }

    [Fact]
    public void Delete_Permanently_RemovesFile()
    {
        // Arrange
        var path = InFolder("gone.md");
        File.WriteAllText(path, "# 내용");

        // Act
        _files.Delete(path, toRecycleBin: false);

        // Assert
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Rename_IntoAnotherFolder_MovesTheFile()
    {
        // Arrange — 옮기기(01 F-44)도 같은 메서드다
        Directory.CreateDirectory(InFolder("target"));
        File.WriteAllText(InFolder("a.md"), "A");

        // Act
        _files.Rename(InFolder("a.md"), Path.Combine(InFolder("target"), "a.md"));

        // Assert
        Assert.False(File.Exists(InFolder("a.md")));
        Assert.Equal("A", File.ReadAllText(Path.Combine(InFolder("target"), "a.md")));
    }

    [Fact]
    public void CreateFolder_CreatesIt_AndRefusesATakenName()
    {
        // Arrange
        File.WriteAllText(InFolder("taken"), "파일");

        // Act
        _files.CreateFolder(InFolder("new"));

        // Assert — 같은 이름의 파일이나 폴더가 있으면 만들지 않는다
        Assert.True(_files.IsFolder(InFolder("new")));
        Assert.False(_files.IsFolder(InFolder("taken")));
        Assert.Throws<IOException>(() => _files.CreateFolder(InFolder("new")));
        Assert.Throws<IOException>(() => _files.CreateFolder(InFolder("taken")));
    }

    [Fact]
    public void Rename_Folder_KeepsItsContent()
    {
        // Arrange
        Directory.CreateDirectory(Path.Combine(InFolder("old"), "deep"));
        File.WriteAllText(Path.Combine(InFolder("old"), "deep", "a.md"), "A");

        // Act
        _files.Rename(InFolder("old"), InFolder("new"));

        // Assert
        Assert.False(Directory.Exists(InFolder("old")));
        Assert.Equal("A", File.ReadAllText(Path.Combine(InFolder("new"), "deep", "a.md")));
    }

    [Fact]
    public void Rename_Folder_CaseOnly_ChangesNameOnDisk()
    {
        // Arrange
        Directory.CreateDirectory(InFolder("notes"));
        File.WriteAllText(Path.Combine(InFolder("notes"), "a.md"), "A");

        // Act
        _files.Rename(InFolder("notes"), InFolder("Notes"));

        // Assert
        Assert.Equal("Notes", Path.GetFileName(Assert.Single(Directory.GetDirectories(_folder))));
        Assert.Equal("A", File.ReadAllText(Path.Combine(InFolder("Notes"), "a.md")));
    }

    [Fact]
    public void Rename_Folder_TargetExists_ThrowsAndKeepsBoth()
    {
        // Arrange — 합치거나 덮지 않는다
        Directory.CreateDirectory(InFolder("a"));
        Directory.CreateDirectory(InFolder("b"));
        File.WriteAllText(Path.Combine(InFolder("a"), "x.md"), "X");

        // Act & Assert
        Assert.Throws<IOException>(() => _files.Rename(InFolder("a"), InFolder("b")));
        Assert.True(File.Exists(Path.Combine(InFolder("a"), "x.md")));
        Assert.Empty(Directory.GetFileSystemEntries(InFolder("b")));
    }

    [Fact]
    public void Delete_Folder_Permanently_RemovesEverythingInside()
    {
        // Arrange
        Directory.CreateDirectory(Path.Combine(InFolder("gone"), "deep"));
        File.WriteAllText(Path.Combine(InFolder("gone"), "deep", "a.png"), "그림");

        // Act
        _files.Delete(InFolder("gone"), toRecycleBin: false);

        // Assert
        Assert.False(Directory.Exists(InFolder("gone")));
    }

    [Fact]
    public void CopyFolder_CopiesEverythingInside_AndRefusesATakenName()
    {
        // Arrange — md가 아닌 파일도 함께 간다
        Directory.CreateDirectory(Path.Combine(InFolder("source"), "deep"));
        File.WriteAllText(Path.Combine(InFolder("source"), "a.md"), "A");
        File.WriteAllText(Path.Combine(InFolder("source"), "deep", "b.png"), "B");

        // Act
        _files.CopyFolder(InFolder("source"), InFolder("copy"));

        // Assert
        Assert.Equal("A", File.ReadAllText(Path.Combine(InFolder("copy"), "a.md")));
        Assert.Equal("B", File.ReadAllText(Path.Combine(InFolder("copy"), "deep", "b.png")));
        Assert.True(File.Exists(Path.Combine(InFolder("source"), "a.md")));
        Assert.Throws<IOException>(() => _files.CopyFolder(InFolder("source"), InFolder("copy")));
    }

    [Fact]
    public void CopyFolder_IntoItself_Throws()
    {
        // Arrange
        Directory.CreateDirectory(InFolder("source"));
        File.WriteAllText(Path.Combine(InFolder("source"), "a.md"), "A");

        // Act & Assert — 호출자가 아는 실패 종류로 온다
        Assert.Throws<IOException>(() => _files.CopyFolder(InFolder("source"), Path.Combine(InFolder("source"), "inner")));
    }

    [Fact]
    public void UsesRecycleBin_NetworkShare_IsFalse()
    {
        // Act & Assert — UNC 경로에는 휴지통이 없다. 접속하지 않고 경로 모양만으로 판단한다
        Assert.False(_files.UsesRecycleBin(@"\\server\share\docs\guide.md"));
    }

    private string InFolder(string name) => Path.Combine(_folder, name);
}
