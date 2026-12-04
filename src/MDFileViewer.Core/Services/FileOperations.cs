using MDFileViewer.Core.Abstractions;
using Microsoft.VisualBasic.FileIO;

namespace MDFileViewer.Core.Services;

/// <summary>실제 파일 시스템에서 하는 파일·폴더 관리 (01 F-27·F-43·F-44, 02 §17.18·§17.33).</summary>
/// <param name="showShellProgress">
/// 오래 걸릴 수 있는 작업(폴더 복사, 다른 드라이브로 옮기기, 휴지통으로 보내기)에 Windows의 진행 창(취소 단추 포함)을 띄운다. 앱이 켠다.
/// 끄면 창 없이 한다 — 테스트가 창을 띄워 멈추지 않게 한다. 켜면 STA 스레드에서 불러야 한다(<see cref="StaWorker"/>).
/// </param>
public sealed class FileOperations(bool showShellProgress = false) : IFileOperations
{
    public bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

    public void CreateEmptyFile(string path)
    {
        // CreateNew — 이름 확인과 만들기 사이에 같은 이름의 파일이 생겼어도 덮지 않는다
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    public bool IsFolder(string path) => Directory.Exists(path);

    public void CreateFolder(string path)
    {
        // Directory.CreateDirectory는 이미 있어도 조용히 넘어간다 — 있는 이름에 "만들었다"고 하지 않게 먼저 본다
        ThrowIfTaken(path);
        Directory.CreateDirectory(path);
    }

    public void Rename(string path, string newPath)
    {
        if (!Directory.Exists(path))
        {
            File.Move(path, newPath, overwrite: false);
            return;
        }

        // 대소문자만 바꾸는 것은 같은 폴더를 가리키므로 "이미 있음"이 아니다
        if (!string.Equals(Path.GetFullPath(path), Path.GetFullPath(newPath), StringComparison.OrdinalIgnoreCase))
        {
            ThrowIfTaken(newPath);
        }

        if (string.Equals(Path.GetPathRoot(Path.GetFullPath(path)), Path.GetPathRoot(Path.GetFullPath(newPath)), StringComparison.OrdinalIgnoreCase))
        {
            Directory.Move(path, newPath);
            return;
        }

        // Directory.Move는 다른 드라이브로 옮기지 못한다 — 복사한 뒤 지우는 쪽을 쓴다. 진행 창을 띄우면 셸을 거친다
        AsIoFailure(() =>
        {
            if (showShellProgress)
            {
                FileSystem.MoveDirectory(path, newPath, UIOption.AllDialogs, UICancelOption.ThrowException);
            }
            else
            {
                FileSystem.MoveDirectory(path, newPath, overwrite: false);
            }
        });
    }

    public void CopyFolder(string sourcePath, string targetPath)
    {
        ThrowIfTaken(targetPath);
        AsIoFailure(() =>
        {
            if (showShellProgress)
            {
                FileSystem.CopyDirectory(sourcePath, targetPath, UIOption.AllDialogs, UICancelOption.ThrowException);
            }
            else
            {
                FileSystem.CopyDirectory(sourcePath, targetPath, overwrite: false);
            }
        });
    }

    private void ThrowIfTaken(string path)
    {
        if (Exists(path))
        {
            throw new IOException("같은 이름의 파일이나 폴더가 이미 있습니다.");
        }
    }

    // 자기 안으로 복사하는 것 같은 잘못된 요청을 InvalidOperationException으로 알린다 — 호출자가 아는 실패 종류로 바꾼다
    private static void AsIoFailure(Action operation)
    {
        try
        {
            operation();
        }
        catch (InvalidOperationException exception)
        {
            throw new IOException("폴더를 옮기거나 복사하지 못했습니다.", exception);
        }
    }

    public bool UsesRecycleBin(string path)
    {
        try
        {
            // 휴지통은 고정 디스크에만 있다. UNC 경로(`\\server\share`)는 드라이브 정보를 만들 수 없어 예외로 온다
            return Path.GetPathRoot(Path.GetFullPath(path)) is { Length: > 0 } root && new DriveInfo(root).DriveType == DriveType.Fixed;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    public void CopyFile(string sourcePath, string targetPath)
    {
        CreateParentFolder(targetPath);
        File.Copy(sourcePath, targetPath, overwrite: false);
    }

    public void WriteFile(string path, byte[] bytes)
    {
        CreateParentFolder(path);

        // CreateNew — 이름 확인과 쓰기 사이에 같은 이름의 파일이 생겼어도 덮지 않는다
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
    }

    private static void CreateParentFolder(string path)
    {
        if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }
    }

    public void Delete(string path, bool toRecycleBin)
    {
        var isFolder = Directory.Exists(path);
        if (!toRecycleBin)
        {
            if (isFolder)
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }

            return;
        }

        // 확인은 앱이 이미 받았다. 휴지통보다 커서 영구 삭제가 될 때만 셸이 묻는다 — 그만두면 OperationCanceledException(호출자가 "취소"로 알린다).
        // md 파일 하나는 금방 끝나 진행 창을 띄우지 않는다
        ShellRecycleBin.Send(path, showShellProgress && isFolder);
    }
}
