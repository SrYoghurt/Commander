using System;
using Godot;
using GodotClient.Services;
using MtgEngine.Core.Mana;

namespace GodotClient.UI.Table;

internal static class PromptOptionButtonFactory
{
    private static readonly Lazy<Font?> ManaFont = new(() =>
        ResourceLoader.Exists(ManaSymbolFormatter.ManaFontResourcePath)
            ? GD.Load<Font>(ManaSymbolFormatter.ManaFontResourcePath)
            : null);

    public static Button Create(PromptOption option, Action handler)
    {
        var formatted = PromptOptionTextFormatter.FormatForButton(option.Text);
        var useRichInline = !option.ManaSymbolOnly && ManaSymbolFormatter.ContainsManaBraces(formatted);
        var button = new Button
        {
            Text = option.ManaSymbolOnly || useRichInline ? string.Empty : formatted,
            TooltipText = option.Text,
            Disabled = option.Disabled,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            CustomMinimumSize = option.ManaSymbolOnly ? new Vector2(54, 54) : new Vector2(0, 48)
        };
        button.AddThemeFontSizeOverride("font_size", 13);

        if (option.AccentMana is ManaColor manaColor)
        {
            if (option.ManaSymbolOnly)
            {
                ApplyManaSymbolButtonStyle(button, manaColor);
                AddWotcManaMedallion(button, manaColor);
                PromptButtonMotion.Attach(button, hoverScale: 1.14f, pressScale: 0.92f);
            }
            else ApplyManaButtonStyle(button, manaColor);
        }

        if (useRichInline) AddRichTextContent(button, formatted, option.AccentMana);
        button.Pressed += handler;
        return button;
    }

    private static void AddWotcManaMedallion(Button button, ManaColor color)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var texture = ManaSymbolIconCatalog.LoadManaTexture(color);
        if (texture is not null)
        {
            center.AddChild(new TextureRect
            {
                Texture = texture,
                CustomMinimumSize = new Vector2(36, 36),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            button.AddChild(center);
            return;
        }

        center.AddChild(CreateFallbackOrb(color, ManaVisualPalette.Get(color)));
        button.AddChild(center);
    }

    private static PanelContainer CreateFallbackOrb(ManaColor color, ManaVisualPalette.ManaPaletteEntry palette)
    {
        var orb = new PanelContainer { CustomMinimumSize = new Vector2(36, 36), MouseFilter = Control.MouseFilterEnum.Ignore };
        orb.AddThemeStyleboxOverride("panel", CreateMedallionStyle(palette.OrbColor, palette.BorderColor, 2, 0, radius: 18));
        var glyph = new Label
        {
            Text = ManaFont.Value is not null ? ManaSymbolFormatter.GetManaFontGlyph(color) : ManaSymbolIconCatalog.GetSymbolCode(color),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        if (ManaFont.Value is not null) glyph.AddThemeFontOverride("font", ManaFont.Value);
        glyph.AddThemeFontSizeOverride("font_size", 22);
        glyph.AddThemeColorOverride("font_color", palette.TextColor);
        orb.AddChild(glyph);
        return orb;
    }

    private static void AddRichTextContent(Button button, string formattedText, ManaColor? accentMana)
    {
        var hasSvgs = ResourceLoader.Exists(ManaSymbolIconCatalog.GetManaResourcePath(ManaColor.White));
        var hasFont = ResourceLoader.Exists(ManaSymbolFormatter.ManaFontResourcePath);
        var rich = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Text = $"[center]{ManaSymbolFormatter.ToRichBbCode(formattedText, hasSvgs, hasFont, iconSize: 16)}[/center]"
        };
        rich.AddThemeFontSizeOverride("normal_font_size", 13);
        if (accentMana is ManaColor color) rich.AddThemeColorOverride("default_color", ManaVisualPalette.Get(color).TextColor);

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_right", 10);
        var center = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        center.AddChild(rich);
        margin.AddChild(center);
        button.AddChild(margin);
    }

    private static void ApplyManaSymbolButtonStyle(Button button, ManaColor color)
    {
        var palette = ManaVisualPalette.Get(color);
        button.AddThemeStyleboxOverride("normal", CreateMedallionStyle(palette.FillColor.Darkened(0.38f), palette.BorderColor, 2, 4));
        button.AddThemeStyleboxOverride("hover", CreateMedallionStyle(palette.FillColor.Darkened(0.08f), palette.OrbColor, 3, 9));
        button.AddThemeStyleboxOverride("pressed", CreateMedallionStyle(palette.FillColor, Colors.White, 2, 3));
    }

    private static StyleBoxFlat CreateMedallionStyle(Color bg, Color border, int width, int shadowSize, int radius = 27) => new()
    {
        BgColor = bg,
        BorderColor = border,
        BorderWidthLeft = width, BorderWidthTop = width, BorderWidthRight = width, BorderWidthBottom = width,
        CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius,
        CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius,
        ShadowColor = border with { A = 0.38f },
        ShadowSize = shadowSize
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
