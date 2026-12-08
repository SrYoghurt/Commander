using System;
using Godot;

namespace GodotClient.Services;

/// <summary>
/// Garantiza que la ventana del juego y sus menús emergentes nunca excedan el área útil de la pantalla.
/// </summary>
public static class WindowBoundsGuard
{
    private const int DefaultMinWidth = 960;
    private const int DefaultMinHeight = 540;
    private const int FallbackMinWidth = 320;
    private const int FallbackMinHeight = 240;

    public static void ApplyToWindow(Window? window)
    {
        if (window is null || DisplayServer.GetName().Equals("headless", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var usable = DisplayServer.ScreenGetUsableRect(window.CurrentScreen);
        if (usable.Size.X <= 0 || usable.Size.Y <= 0)
        {
            return;
        }

        var frame = ComputeFramePadding(window);
        var maxClient = new Vector2I(
            Math.Max(FallbackMinWidth, usable.Size.X - frame.X),
            Math.Max(FallbackMinHeight, usable.Size.Y - frame.Y));

        window.MinSize = new Vector2I(
            Math.Min(DefaultMinWidth, maxClient.X),
            Math.Min(DefaultMinHeight, maxClient.Y));

        if (window.Mode != Window.ModeEnum.Windowed)
        {
            return;
        }

        ClampWindowSizeAndPosition(window, usable, frame, maxClient);
    }

    public static Vector2I ClampPopupPosition(Window popup, Rect2 anchorRect, Rect2 viewportRect)
    {
        var popupSize = popup.GetContentsMinimumSize();
        var width = Math.Max(popup.Size.X, (int)MathF.Ceiling(popupSize.X));
        var height = Math.Max(popup.Size.Y, (int)MathF.Ceiling(popupSize.Y));

        var maxX = Math.Max(0, (int)viewportRect.Size.X - width - 4);
        var x = Math.Clamp((int)anchorRect.Position.X, 4, maxX);
        var belowY = (int)(anchorRect.Position.Y + anchorRect.Size.Y + 4);
        var aboveY = (int)(anchorRect.Position.Y - height - 4);
        var y = belowY + height <= viewportRect.Size.Y ? belowY : Math.Max(4, aboveY);

        return new Vector2I(x, y);
    }

    private static Vector2I ComputeFramePadding(Window window)
    {
        var decorated = window.GetSizeWithDecorations();
        return new Vector2I(
            Math.Max(0, decorated.X - window.Size.X),
            Math.Max(0, decorated.Y - window.Size.Y));
    }

    private static void ClampWindowSizeAndPosition(Window window, Rect2I usable, Vector2I frame, Vector2I maxClient)
    {
        var clampedSize = new Vector2I(
            Math.Min(window.Size.X, maxClient.X),
            Math.Min(window.Size.Y, maxClient.Y));

        if (clampedSize != window.Size)
        {
            window.Size = clampedSize;
        }

        var totalWidth = clampedSize.X + frame.X;
        var totalHeight = clampedSize.Y + frame.Y;
        var maxPosX = Math.Max(usable.Position.X, usable.End.X - totalWidth);
        var maxPosY = Math.Max(usable.Position.Y, usable.End.Y - totalHeight);
        var clampedPos = new Vector2I(
            Math.Clamp(window.Position.X, usable.Position.X, maxPosX),
            Math.Clamp(window.Position.Y, usable.Position.Y, maxPosY));

        if (clampedPos != window.Position)
        {
            window.Position = clampedPos;
        }
    }
}
