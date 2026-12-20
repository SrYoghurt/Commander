using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Carga, guarda y aplica las preferencias del cliente en <c>user://game_settings.json</c>.
/// </summary>
public static class GameSettingsService
{
    public const string SettingsFileName = "game_settings.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static GameSettings Current { get; private set; } = GameSettings.Default;
    public static event Action<GameSettings>? SettingsChanged;

    public static string GetDefaultPath() =>
        ProjectSettings.GlobalizePath($"user://{SettingsFileName}");

    public static GameSettings LoadFromPath(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return GameSettings.Default;
            var json = File.ReadAllText(path);
            var parsed = JsonSerializer.Deserialize<GameSettings>(json, JsonOptions);
            return parsed is null ? GameSettings.Default : parsed.Clamp();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return GameSettings.Default;
        }
    }

    public static void SaveToPath(string path, GameSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var clamped = (settings ?? GameSettings.Default).Clamp();
        File.WriteAllText(path, JsonSerializer.Serialize(clamped, JsonOptions));
    }

    public static GameSettings LoadAndApply(Window? window)
    {
        var loaded = LoadFromPath(GetDefaultPath());
        Apply(window, loaded, persist: false);
        return loaded;
    }

    public static void Apply(Window? window, GameSettings settings, bool persist = true)
    {
        var clamped = (settings ?? GameSettings.Default).Clamp();
        Current = clamped;
        if (persist) SaveToPath(GetDefaultPath(), clamped);

        ApplyDisplay(window, clamped);
        ApplyAudio(clamped);
        SettingsChanged?.Invoke(clamped);
    }

    private static void ApplyDisplay(Window? window, GameSettings settings)
    {
        if (window is null || DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
            return;

        DisplayServer.WindowSetVsyncMode(
            settings.VSyncEnabled ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        window.ContentScaleFactor = settings.UiScale;

        var targetMode = settings.WindowMode switch
        {
            DisplayWindowMode.Maximized => Window.ModeEnum.Maximized,
            DisplayWindowMode.BorderlessFullscreen => Window.ModeEnum.Fullscreen,
            DisplayWindowMode.ExclusiveFullscreen => Window.ModeEnum.ExclusiveFullscreen,
            _ => Window.ModeEnum.Windowed
        };

        window.Mode = targetMode;
        if (targetMode != Window.ModeEnum.Windowed) return;

        window.Size = new Vector2I(settings.Width, settings.Height);
        WindowBoundsGuard.ApplyToWindow(window);
        var usable = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        var decorated = window.GetSizeWithDecorations();
        var (posX, posY) = GameSettings.ComputeCenteredPosition(
            usable.Position.X, usable.Position.Y, usable.Size.X, usable.Size.Y, decorated.X, decorated.Y);
        window.Position = new Vector2I(posX, posY);
    }

    private static void ApplyAudio(GameSettings settings)
    {
        if (DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase)) return;
        var masterIdx = AudioServer.GetBusIndex("Master");
        if (masterIdx < 0) return;
        var isMuted = settings.Muted || settings.MasterVolume <= 0.001f;
        AudioServer.SetBusMute(masterIdx, isMuted);
        AudioServer.SetBusVolumeDb(masterIdx, Mathf.LinearToDb(Math.Clamp(settings.MasterVolume, 0.001f, 1.0f)));
    }
}
