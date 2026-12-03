using Godot;
using MtgEngine.Core.Mana;

namespace GodotClient.Services;

/// <summary>
/// Paleta visual MTG centralizada para píldoras, orbes y botones de maná sin depender de letras crudas (W/U/B/R/G/C).
/// </summary>
public static class ManaVisualPalette
{
    public sealed record ManaPaletteEntry(
        string DisplayName,
        Color OrbColor,
        Color FillColor,
        Color BorderColor,
        Color TextColor);

    public static ManaPaletteEntry Get(ManaColor color) => color switch
    {
        ManaColor.White => new("Blanco", new(0.98f, 0.95f, 0.78f), new(0.92f, 0.88f, 0.70f), new(0.84f, 0.77f, 0.52f), new(0.12f, 0.11f, 0.08f)),
        ManaColor.Blue => new("Azul", new(0.32f, 0.72f, 0.98f), new(0.12f, 0.42f, 0.72f), new(0.38f, 0.74f, 0.98f), new(0.95f, 0.98f, 1.0f)),
        ManaColor.Black => new("Negro", new(0.66f, 0.50f, 0.78f), new(0.24f, 0.18f, 0.31f), new(0.58f, 0.44f, 0.70f), new(0.94f, 0.90f, 0.98f)),
        ManaColor.Red => new("Rojo", new(0.96f, 0.42f, 0.32f), new(0.68f, 0.20f, 0.15f), new(0.95f, 0.46f, 0.36f), new(1.0f, 0.95f, 0.93f)),
        ManaColor.Green => new("Verde", new(0.30f, 0.82f, 0.48f), new(0.12f, 0.46f, 0.25f), new(0.34f, 0.78f, 0.48f), new(0.94f, 1.0f, 0.96f)),
        _ => new("Incoloro", new(0.74f, 0.78f, 0.84f), new(0.28f, 0.31f, 0.37f), new(0.58f, 0.63f, 0.70f), new(0.95f, 0.97f, 0.99f))
    };

    public static StyleBoxFlat CreateOrbStyle(ManaColor color, bool isActive)
    {
        var entry = Get(color);
        var orb = isActive ? entry.OrbColor : new Color(entry.OrbColor.R, entry.OrbColor.G, entry.OrbColor.B, 0.38f);
        return new StyleBoxFlat
        {
            BgColor = orb,
            BorderColor = isActive ? Colors.White with { A = 0.55f } : entry.BorderColor with { A = 0.25f },
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 7,
            CornerRadiusTopRight = 7,
            CornerRadiusBottomRight = 7,
            CornerRadiusBottomLeft = 7
        };
    }

    public static StyleBoxFlat CreatePillStyle(ManaColor color, bool isActive)
    {
        var entry = Get(color);
        return new StyleBoxFlat
        {
            BgColor = isActive ? entry.FillColor : new Color(0.11f, 0.13f, 0.18f, 0.80f),
            BorderColor = isActive ? entry.BorderColor : new Color(entry.BorderColor.R, entry.BorderColor.G, entry.BorderColor.B, 0.28f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomRight = 10,
            CornerRadiusBottomLeft = 10,
            ContentMarginLeft = 6,
            ContentMarginRight = 7,
            ContentMarginTop = 2,
            ContentMarginBottom = 2
        };
    }

    public static StyleBoxFlat CreateButtonStyle(ManaColor color, bool hover = false)
    {
        var entry = Get(color);
        var bg = hover ? entry.FillColor.Lightened(0.14f) : entry.FillColor;
        return new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = entry.BorderColor,
            BorderWidthLeft = 2,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomRight = 6,
            CornerRadiusBottomLeft = 6,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 4,
            ContentMarginBottom = 4
        };
    }
}
