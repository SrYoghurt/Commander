using System;
using System.IO;
using GodotClient.Services;

namespace GodotClient.Tests.Services;

public sealed class GameSettingsTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"commander-settings-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void Clamp_ShouldNormalizeOutOfRangeAndInvalidValues()
    {
        var invalid = new GameSettings
        {
            WindowMode = (DisplayWindowMode)99,
            Width = 300,
            Height = 200,
            UiScale = float.NaN,
            MasterVolume = 4.5f
        };

        var clamped = invalid.Clamp();

        Assert.Equal(DisplayWindowMode.Windowed, clamped.WindowMode);
        Assert.Equal(GameSettings.MinWidth, clamped.Width);
        Assert.Equal(GameSettings.MinHeight, clamped.Height);
        Assert.Equal(1.0f, clamped.UiScale);
        Assert.Equal(1.0f, clamped.MasterVolume);
    }

    [Fact]
    public void SaveAndLoad_ShouldRoundTripAndFallbackOnMissingOrCorruptFile()
    {
        var path = Path.Combine(_tempDir, "game_settings.json");
        Assert.Equal(GameSettings.Default, GameSettingsService.LoadFromPath(path));

        var custom = new GameSettings
        {
            WindowMode = DisplayWindowMode.BorderlessFullscreen,
            Width = 1920,
            Height = 1080,
            UiScale = 1.15f,
            VSyncEnabled = false,
            MasterVolume = 0.65f,
            Muted = true,
            AutoTapEnabled = false,
            ShowCardTooltips = false
        };

        GameSettingsService.SaveToPath(path, custom);
        Assert.Equal(custom, GameSettingsService.LoadFromPath(path));

        File.WriteAllText(path, "{ json corrupto");
        Assert.Equal(GameSettings.Default, GameSettingsService.LoadFromPath(path));
    }

    [Fact]
    public void FilterResolutionsForScreen_ShouldExcludeOversizedPresetsAndNeverReturnEmpty()
    {
        var laptop = GameSettings.FilterResolutionsForScreen(1366, 768);
        Assert.Equal([new ScreenResolution(1280, 720), new ScreenResolution(1366, 768)], laptop);

        var tiny = GameSettings.FilterResolutionsForScreen(800, 600);
        Assert.Equal([GameSettings.Presets[0]], tiny);
    }

    [Fact]
    public void ComputeCenteredPosition_ShouldCenterInsideUsableScreenAndClamp()
    {
        var (x, y) = GameSettings.ComputeCenteredPosition(0, 0, 1920, 1040, 1280, 720);
        Assert.Equal(320, x);
        Assert.Equal(160, y);

        var (cx, cy) = GameSettings.ComputeCenteredPosition(100, 40, 1200, 700, 1400, 900);
        Assert.Equal(100, cx);
        Assert.Equal(40, cy);
    }
}
