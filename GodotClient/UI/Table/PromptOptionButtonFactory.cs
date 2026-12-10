using System;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Mana;

namespace GodotClient.UI.Table;

internal static class PromptOptionButtonFactory
{
    public static Button Create(PromptOption option, Action handler)
    {
        var button = new Button
        {
            Text = option.ManaSymbolOnly ? string.Empty : PromptOptionTextFormatter.FormatForButton(option.Text),
            TooltipText = option.Text,
            Disabled = option.Disabled,
            CustomMinimumSize = option.ManaSymbolOnly ? new Vector2(48, 48) : new Vector2(0, 50)
        };
        button.AddThemeFontSizeOverride("font_size", 13);
        if (option.AccentMana is ManaColor manaColor)
        {
            if (option.ManaSymbolOnly)
            {
                ApplyManaSymbolButtonStyle(button, manaColor);
                AddManaSymbol(button, manaColor);
            }
            else ApplyManaButtonStyle(button, manaColor);
        }
        button.Pressed += handler;
        return button;
    }

    private static void AddManaSymbol(Button button, ManaColor color)
    {
        var palette = ManaVisualPalette.Get(color);
        var orb = new PanelContainer
        {
            CustomMinimumSize = new Vector2(34, 34),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        var orbStyle = new StyleBoxFlat
        {
            BgColor = palette.OrbColor,
            BorderColor = palette.BorderColor,
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 17,
            CornerRadiusTopRight = 17,
            CornerRadiusBottomLeft = 17,
            CornerRadiusBottomRight = 17
        };
        orb.AddThemeStyleboxOverride("panel", orbStyle);
        var symbol = new Label
        {
            Text = color switch
            {
                ManaColor.White => "W",
                ManaColor.Blue => "U",
                ManaColor.Black => "B",
                ManaColor.Red => "R",
                ManaColor.Green => "G",
                _ => "C"
            },
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        symbol.AddThemeFontSizeOverride("font_size", 23);
        symbol.AddThemeColorOverride("font_color", palette.TextColor);
        orb.AddChild(symbol);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        center.AddChild(orb);
        button.AddChild(center);
    }

    private static void ApplyManaSymbolButtonStyle(Button button, ManaColor color)
    {
        var palette = ManaVisualPalette.Get(color);
        button.AddThemeStyleboxOverride("normal", CreateSymbolButtonStyle(palette.FillColor.Darkened(0.35f), palette.BorderColor));
        button.AddThemeStyleboxOverride("hover", CreateSymbolButtonStyle(palette.FillColor.Darkened(0.1f), palette.BorderColor));
        button.AddThemeStyleboxOverride("pressed", CreateSymbolButtonStyle(palette.FillColor, palette.BorderColor));
    }

    private static StyleBoxFlat CreateSymbolButtonStyle(Color background, Color border) => new()
    {
        BgColor = background,
        BorderColor = border,
        BorderWidthLeft = 1,
        BorderWidthTop = 1,
        BorderWidthRight = 1,
        BorderWidthBottom = 1,
        CornerRadiusTopLeft = 24,
        CornerRadiusTopRight = 24,
        CornerRadiusBottomLeft = 24,
        CornerRadiusBottomRight = 24
    };

    private static void ApplyManaButtonStyle(Button button, ManaColor color)
    {
        var palette = ManaVisualPalette.Get(color);
        button.AddThemeStyleboxOverride("normal", ManaVisualPalette.CreateButtonStyle(color));
        button.AddThemeStyleboxOverride("hover", ManaVisualPalette.CreateButtonStyle(color, hover: true));
        button.AddThemeStyleboxOverride("pressed", ManaVisualPalette.CreateButtonStyle(color));
        button.AddThemeColorOverride("font_color", palette.TextColor);
        button.AddThemeColorOverride("font_hover_color", palette.TextColor);
        button.AddThemeColorOverride("font_pressed_color", palette.TextColor);
    }
}