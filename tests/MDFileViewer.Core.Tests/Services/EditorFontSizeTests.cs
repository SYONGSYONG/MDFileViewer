using MDFileViewer.Core.Models;
using MDFileViewer.Core.Services;
using MDFileViewer.Core.Tests.Fakes;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>편집기 글꼴 크기 (01 F-40, 02 §17.30).</summary>
public sealed class EditorFontSizeTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly string _path;
    private readonly JsonSettingsStore _store;

    public EditorFontSizeTests()
    {
        _path = Path.Combine(_temp.Root, AppConstants.SettingsFileName);
        _store = new JsonSettingsStore(_path, new FakeAppLogger());
    }

    public void Dispose() => _temp.Dispose();

    [Theory]
    [InlineData(14, 16)]
    [InlineData(15, 16)]
    [InlineData(10, 11)]
    [InlineData(32, 32)]
    public void Larger_GoesToTheNextStep(double current, double expected) => Assert.Equal(expected, EditorFontSize.Larger(current));

    [Theory]
    [InlineData(14, 13)]
    [InlineData(15, 14)]
    [InlineData(32, 28)]
    [InlineData(10, 10)]
    public void Smaller_GoesToThePreviousStep(double current, double expected) => Assert.Equal(expected, EditorFontSize.Smaller(current));

    [Theory]
    [InlineData(14, 14)]
    [InlineData(15, 15)]
    [InlineData(10, 10)]
    [InlineData(32, 32)]
    [InlineData(9.9, AppConstants.DefaultEditorFontSize)]
    [InlineData(100, AppConstants.DefaultEditorFontSize)]
    [InlineData(0, AppConstants.DefaultEditorFontSize)]
    [InlineData(double.NaN, AppConstants.DefaultEditorFontSize)]
    [InlineData(double.PositiveInfinity, AppConstants.DefaultEditorFontSize)]
    public void Normalize_KeepsUsableSizesAndReplacesTheRest(double value, double expected) =>
        Assert.Equal(expected, EditorFontSize.Normalize(value));

    [Fact]
    public void Steps_ContainTheDefaultAndAreAscending()
    {
        Assert.Contains(AppConstants.DefaultEditorFontSize, AppConstants.EditorFontSizes);
        Assert.Equal(AppConstants.EditorFontSizes.Order(), AppConstants.EditorFontSizes);
    }

    [Fact]
    public void Settings_DefaultFontSize_IsTheDefaultStep()
    {
        Assert.Equal(AppConstants.DefaultEditorFontSize, new EditorSettings().FontSize);
        Assert.Equal(AppConstants.DefaultEditorFontSize, _store.Load().Editor.FontSize);
    }

    [Fact]
    public void Settings_SaveThenLoad_KeepsFontSize()
    {
        // Arrange
        var saved = new AppSettings { Editor = new EditorSettings { FontSize = 18, WordWrap = false } };

        // Act
        Assert.True(_store.Save(saved));
        var loaded = _store.Load();

        // Assert
        Assert.Equal(18, loaded.Editor.FontSize);
        Assert.False(loaded.Editor.WordWrap);
    }

    [Fact]
    public void Settings_OutOfRangeFontSize_FallsBackButKeepsOtherEditorItems()
    {
        // Arrange — 손으로 고친 파일
        File.WriteAllText(_path, """{ "editor": { "showLineNumbers": false, "fontSize": 500 } }""");

        // Act
        var loaded = _store.Load();

        // Assert
        Assert.Equal(AppConstants.DefaultEditorFontSize, loaded.Editor.FontSize);
        Assert.False(loaded.Editor.ShowLineNumbers);
    }
}
