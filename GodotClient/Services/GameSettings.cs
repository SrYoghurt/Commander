using System;
using System.Collections.Generic;
using System.Linq;

namespace GodotClient.Services;

public enum DisplayWindowMode
{
    Windowed = 0,
    Maximized = 1,
    BorderlessFullscreen = 2,
    ExclusiveFullscreen = 3
}

public sealed record ScreenResolution(int Width, int Height)
{
    public string Label => $"{Width} × {Height}";
}

/// <summary>
/// Preferencias persistentes del cliente: pantalla/video, audio y opciones de juego.
/// Puro (sin dependencias de Godot) para permitir pruebas unitarias directas.
/// </summary>
public sealed record GameSettings
{
    public const int MinWidth = 960;
    public const int MinHeight = 540;

    public static IReadOnlyList<ScreenResolution> Presets { get; } =
    [
        new(1280, 720),
        new(1366, 768),
        new(1600, 900),
        new(1920, 1080),
        new(2560, 1440)
    ];

    public static IReadOnlyList<float> UiScalePresets { get; } = [0.85f, 1.0f, 1.15f, 1.25f];

    public DisplayWindowMode WindowMode { get; init; } = DisplayWindowMode.Windowed;
    public int Width { get; init; } = 1280;
    public int Height { get; init; } = 720;
    public float UiScale { get; init; } = 1.0f;
    public bool VSyncEnabled { get; init; } = true;
    public float MasterVolume { get; init; } = 1.0f;
    public bool Muted { get; init; }
    public bool AutoTapEnabled { get; init; } = true;
    public bool ShowCardTooltips { get; init; } = true;

    public static GameSettings Default { get; } = new();

    public GameSettings Clamp() => this with
    {
        WindowMode = Enum.IsDefined(WindowMode) ? WindowMode : DisplayWindowMode.Windowed,
        Width = Math.Clamp(Width, MinWidth, 7680),
        Height = Math.Clamp(Height, MinHeight, 4320),
        UiScale = Math.Clamp(float.IsFinite(UiScale) ? UiScale : 1.0f, 0.75f, 1.5f),
        MasterVolume = Math.Clamp(float.IsFinite(MasterVolume) ? MasterVolume : 1.0f, 0.0f, 1.0f)
    };

    public static IReadOnlyList<ScreenResolution> FilterResolutionsForScreen(int maxWidth, int maxHeight)
    {
        if (maxWidth <= 0 || maxHeight <= 0) return Presets;
        var fitting = Presets.Where(r => r.Width <= maxWidth && r.Height <= maxHeight).ToArray();
        return fitting.Length > 0 ? fitting : [Presets[0]];
    }

    public static (int X, int Y) ComputeCenteredPosition(
        int usableX, int usableY, int usableWidth, int usableHeight, int totalWidth, int totalHeight)
    {
        var maxX = usableX + Math.Max(0, usableWidth - totalWidth);
        var maxY = usableY + Math.Max(0, usableHeight - totalHeight);
        var targetX = usableX + ((usableWidth - totalWidth) / 2);
        var targetY = usableY + ((usableHeight - totalHeight) / 2);
        return (Math.Clamp(targetX, usableX, maxX), Math.Clamp(targetY, usableY, maxY));
    }
}
