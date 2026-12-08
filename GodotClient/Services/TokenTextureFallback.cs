using System;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Genera una textura de carta de respaldo en memoria para tokens sin archivo local en caché.
/// </summary>
public static class TokenTextureFallback
{
    public static ImageTexture Create(string relativeImagePath)
    {
        var accent = PickAccentColor(relativeImagePath);
        var border = new Color(0.86f, 0.74f, 0.42f);
        var bg = new Color(0.11f, 0.13f, 0.17f);

        var img = Image.CreateEmpty(74, 102, false, Image.Format.Rgba8);
        img.Fill(bg);

        DrawBorder(img, border, 3);
        DrawCenterEmblem(img, accent);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    private static Color PickAccentColor(string path)
    {
        if (path.Contains("treasure", StringComparison.OrdinalIgnoreCase)
            || path.Contains("clue", StringComparison.OrdinalIgnoreCase)
            || path.Contains("marit", StringComparison.OrdinalIgnoreCase))
            return new Color(0.92f, 0.74f, 0.24f);
        if (path.Contains("wizard", StringComparison.OrdinalIgnoreCase)
            || path.Contains("drake", StringComparison.OrdinalIgnoreCase)
            || path.Contains("fractal", StringComparison.OrdinalIgnoreCase))
            return new Color(0.28f, 0.56f, 0.92f);
        return new Color(0.26f, 0.72f, 0.40f);
    }

    private static void DrawBorder(Image img, Color color, int thickness)
    {
        var w = img.GetWidth();
        var h = img.GetHeight();
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
                if (x < thickness || y < thickness || x >= w - thickness || y >= h - thickness)
                    img.SetPixel(x, y, color);
    }

    private static void DrawCenterEmblem(Image img, Color color)
    {
        const int cx = 37;
        const int cy = 46;
        for (var y = 18; y < 74; y++)
        {
            for (var x = 12; x < 62; x++)
            {
                var dx = Math.Abs(x - cx);
                var dy = Math.Abs(y - cy);
                if (dx + dy <= 20) img.SetPixel(x, y, color);
                else if (dx + dy <= 23) img.SetPixel(x, y, Colors.White);
            }
        }
    }
}
