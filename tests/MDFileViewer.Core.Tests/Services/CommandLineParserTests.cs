using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

public sealed class CommandLineParserTests
{
    [Fact]
    public void Parse_NoArguments_ReturnsNone()
    {
        // Act
        var result = CommandLineParser.Parse([], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.None>(result.Request);
        Assert.Empty(result.IgnoredArguments);
    }

    [Fact]
    public void Parse_WhitespaceArgument_ReturnsNone()
    {
        // Act
        var result = CommandLineParser.Parse(["   "], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.None>(result.Request);
    }

    [Fact]
    public void Parse_ExistingFolder_ReturnsOpenFolder()
    {
        // Arrange
        using var temp = new TempDirectory();
        var folder = temp.CreateFolder("docs");

        // Act
        var result = CommandLineParser.Parse([folder], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(folder), result.Request);
    }

    [Theory]
    [InlineData("guide.md")]
    [InlineData("GUIDE.MD")]
    [InlineData("notes.markdown")]
    public void Parse_MarkdownFile_ReturnsOpenFile(string fileName)
    {
        // Arrange
        using var temp = new TempDirectory();
        var file = temp.CreateFile(fileName);

        // Act
        var result = CommandLineParser.Parse([file], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFile(file), result.Request);
    }

    [Fact]
    public void Parse_NonMarkdownFile_ReturnsOpenFolderOfParent()
    {
        // Arrange
        using var temp = new TempDirectory();
        var file = temp.CreateFile(@"docs\readme.txt");

        // Act
        var result = CommandLineParser.Parse([file], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(temp.Combine("docs")), result.Request);
    }

    [Fact]
    public void Parse_MissingPath_ReturnsInvalidPathWithRawArgument()
    {
        // Arrange
        using var temp = new TempDirectory();
        var missing = temp.Combine("없는 폴더");

        // Act
        var result = CommandLineParser.Parse([missing], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.InvalidPath(missing), result.Request);
    }

    [Fact]
    public void Parse_RelativePath_ResolvesAgainstCurrentDirectory()
    {
        // Arrange
        using var temp = new TempDirectory();
        var folder = temp.CreateFolder(@"a\b");

        // Act
        var result = CommandLineParser.Parse([@"a\b"], temp.Root);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(folder), result.Request);
    }

    [Fact]
    public void Parse_DriveRootWithStrayQuote_NormalizesToDriveRoot()
    {
        // Arrange — 탐색기가 "%V"로 넘긴 "C:\"는 \" 이스케이프 때문에 C:" 로 들어온다
        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory)!;
        var mangled = systemRoot.TrimEnd('\\') + "\"";

        // Act
        var result = CommandLineParser.Parse([mangled], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(systemRoot), result.Request);
    }

    [Fact]
    public void Parse_FolderWithTrailingQuote_StripsQuote()
    {
        // Arrange — "D:\Docs\" 형태도 같은 이유로 D:\Docs" 로 들어온다
        using var temp = new TempDirectory();
        var folder = temp.CreateFolder("docs");

        // Act
        var result = CommandLineParser.Parse([folder + "\""], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(folder), result.Request);
    }

    [Fact]
    public void Parse_FolderWithTrailingSeparator_ReturnsFolderWithoutSeparator()
    {
        // Arrange
        using var temp = new TempDirectory();
        var folder = temp.CreateFolder("docs");

        // Act
        var result = CommandLineParser.Parse([folder + @"\"], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(folder), result.Request);
    }

    [Theory]
    [InlineData("--register")]
    [InlineData("--REGISTER")]
    public void Parse_RegisterOption_ReturnsRegister(string option)
    {
        // Act
        var result = CommandLineParser.Parse([option], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.Register>(result.Request);
    }

    [Fact]
    public void Parse_UnregisterOption_WinsOverPath()
    {
        // Arrange
        using var temp = new TempDirectory();

        // Act
        var result = CommandLineParser.Parse([temp.Root, "--unregister"], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.Unregister>(result.Request);
    }

    [Theory]
    [InlineData("--unregister", "--silent")]
    [InlineData("--SILENT", "--unregister")]
    public void Parse_SilentOption_SetsSilentWithoutIgnoringIt(string first, string second)
    {
        // Act — 01 F-01: 설치 파일 제거 단계는 결과 창 없이 해제한다
        var result = CommandLineParser.Parse([first, second], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.Unregister>(result.Request);
        Assert.True(result.IsSilent);
        Assert.Empty(result.IgnoredArguments);
    }

    [Theory]
    [InlineData("--associate")]
    [InlineData("--ASSOCIATE")]
    public void Parse_AssociateOption_ReturnsAssociate(string option)
    {
        // Act — 01 F-46: 설치 파일이 md 기본 프로그램 등록을 앱에 맡긴다
        var result = CommandLineParser.Parse([option, "--silent"], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.Associate>(result.Request);
        Assert.True(result.IsSilent);
        Assert.Empty(result.IgnoredArguments);
    }

    [Fact]
    public void Parse_UnassociateOption_WinsOverPath()
    {
        // Arrange — md 파일 경로와 함께 와도 창을 띄우지 않는 동작이 우선한다
        using var temp = new TempDirectory();
        var file = temp.CreateFile("guide.md");

        // Act
        var result = CommandLineParser.Parse([file, "--unassociate"], Environment.CurrentDirectory);

        // Assert
        Assert.IsType<StartupRequest.Unassociate>(result.Request);
    }

    [Fact]
    public void Parse_WithoutSilent_IsNotSilent()
    {
        // Act
        var result = CommandLineParser.Parse(["--register"], Environment.CurrentDirectory);

        // Assert
        Assert.False(result.IsSilent);
    }

    [Fact]
    public void Parse_UnknownOptionAndExtraPaths_AreReportedAsIgnored()
    {
        // Arrange
        using var temp = new TempDirectory();
        var first = temp.CreateFolder("first");
        var second = temp.CreateFolder("second");

        // Act
        var result = CommandLineParser.Parse(["--verbose", first, second], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFolder(first), result.Request);
        Assert.Equal(["--verbose", second], result.IgnoredArguments);
    }

    [Fact]
    public void Parse_NewWindowWithPosition_KeepsFileRequestAndTags()
    {
        // Arrange — 01 F-52: 탭을 새 창으로 옮길 때 앱이 넘기는 인수
        using var temp = new TempDirectory();
        var file = temp.CreateFile("guide.md");

        // Act
        var result = CommandLineParser.Parse(["--new-window", "--at=-1200,340", file], Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFile(file), result.Request);
        Assert.True(result.IsNewWindow);
        Assert.Equal(new PixelPoint(-1200, 340), result.WindowPosition);
        Assert.Empty(result.IgnoredArguments);
    }

    [Fact]
    public void Parse_WithoutNewWindow_HasNoTags()
    {
        // Act
        var result = CommandLineParser.Parse([], Environment.CurrentDirectory);

        // Assert
        Assert.False(result.IsNewWindow);
        Assert.Null(result.WindowPosition);
    }

    [Theory]
    [InlineData("--at=")]
    [InlineData("--at=10")]
    [InlineData("--at=a,b")]
    [InlineData("--at=1,2,3")]
    [InlineData("--at=1.5,2")]
    public void Parse_MalformedPosition_IsIgnored(string option)
    {
        // Act
        var result = CommandLineParser.Parse(["--new-window", option], Environment.CurrentDirectory);

        // Assert
        Assert.True(result.IsNewWindow);
        Assert.Null(result.WindowPosition);
        Assert.Equal([option], result.IgnoredArguments);
    }

    [Fact]
    public void BuildNewWindowArguments_RoundTripsThroughParse()
    {
        // Arrange — 만드는 쪽과 해석하는 쪽이 어긋나지 않게 왕복한다
        using var temp = new TempDirectory();
        var file = temp.CreateFile("안내 문서.md");

        // Act
        var arguments = CommandLineParser.BuildNewWindowArguments(file, new PixelPoint(15, -40));
        var result = CommandLineParser.Parse(arguments, Environment.CurrentDirectory);

        // Assert
        Assert.Equal(new StartupRequest.OpenFile(file), result.Request);
        Assert.True(result.IsNewWindow);
        Assert.Equal(new PixelPoint(15, -40), result.WindowPosition);
    }
}
