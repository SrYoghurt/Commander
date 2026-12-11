using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MtgEngine.Core.Mana;

namespace GodotClient.Services;

/// <summary>
/// Convierte símbolos de maná MTG ({W}, {U}, {B}, {R}, {G}, {C}, {T}, {X}, {0..16}, híbridos y phyrexianos)
/// a BBCode usando los SVG oficiales de WotC (res://Assets/Symbols/*.svg) o glifos de Mana Font (mana.ttf).
/// </summary>
public static partial class ManaSymbolFormatter
{
    public const string ManaFontResourcePath = "res://Assets/Fonts/mana.ttf";

    private static readonly Dictionary<string, (string Glyph, string ColorHex)> Glyphs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["W"] = ("\ue600", "#fdfbce"),
        ["U"] = ("\ue601", "#bcdaf7"),
        ["B"] = ("\ue602", "#b8a8b0"),
        ["R"] = ("\ue603", "#f19b79"),
        ["G"] = ("\ue604", "#9fcba6"),
        ["C"] = ("\ue904", "#d0c6bb"),
        ["S"] = ("\ue619", "#d8ecff"),
        ["X"] = ("\ue615", "#e4e0d8"),
        ["P"] = ("\ue618", "#d8b4e2"),
        ["T"] = ("\ue61a", "#d6cfc4"),
        ["Q"] = ("\ue61b", "#d6cfc4"),
        ["0"] = ("\ue605", "#d6cfc4"), ["1"] = ("\ue606", "#d6cfc4"), ["2"] = ("\ue607", "#d6cfc4"),
        ["3"] = ("\ue608", "#d6cfc4"), ["4"] = ("\ue609", "#d6cfc4"), ["5"] = ("\ue60a", "#d6cfc4"),
        ["6"] = ("\ue60b", "#d6cfc4"), ["7"] = ("\ue60c", "#d6cfc4"), ["8"] = ("\ue60d", "#d6cfc4"),
        ["9"] = ("\ue60e", "#d6cfc4"), ["10"] = ("\ue60f", "#d6cfc4"), ["11"] = ("\ue610", "#d6cfc4"),
        ["12"] = ("\ue611", "#d6cfc4"), ["13"] = ("\ue612", "#d6cfc4"), ["14"] = ("\ue613", "#d6cfc4"),
        ["15"] = ("\ue614", "#d6cfc4"), ["16"] = ("\ue62a", "#d6cfc4")
    };

    [GeneratedRegex(@"\{([^}]+)\}")]
    private static partial Regex BraceSymbolRegex();

    public static bool ContainsManaBraces(string? text) =>
        !string.IsNullOrEmpty(text) && BraceSymbolRegex().IsMatch(text);

    public static string GetManaFontGlyph(ManaColor color) =>
        Glyphs[ManaSymbolIconCatalog.GetSymbolCode(color)].Glyph;

    public static string ToBbCode(string? rawText, bool useManaFont = true) =>
        ToRichBbCode(rawText, preferSvgIcons: false, useManaFont: useManaFont);

    public static string ToRichBbCode(string? rawText, bool preferSvgIcons = true, bool useManaFont = true, int iconSize = 15)
    {
        if (string.IsNullOrEmpty(rawText)) return string.Empty;
        var escaped = EscapeBbCode(rawText);
        return BraceSymbolRegex().Replace(escaped, match =>
            FormatSymbol(match.Groups[1].Value.Trim(), preferSvgIcons, useManaFont, iconSize));
    }

    private static string FormatSymbol(string token, bool preferSvgIcons, bool useManaFont, int iconSize)
    {
        if (preferSvgIcons && ManaSymbolIconCatalog.TryGetSymbolResourcePath(token, out var svgPath))
            return $"[img={iconSize}x{iconSize}]{svgPath}[/img]";

        if (Glyphs.TryGetValue(token, out var single))
        {
            return useManaFont
                ? $"[font={ManaFontResourcePath}][color={single.ColorHex}]{single.Glyph}[/color][/font]"
                : $"[color={single.ColorHex}]({token.ToUpperInvariant()})[/color]";
        }

        if (token.Contains('/'))
        {
            var halves = token.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (halves.Length == 2 && Glyphs.TryGetValue(halves[0], out var left) && Glyphs.TryGetValue(halves[1], out var right))
            {
                return useManaFont
                    ? $"[font={ManaFontResourcePath}][color={left.ColorHex}]{left.Glyph}[/color][color={right.ColorHex}]{right.Glyph}[/color][/font]"
                    : $"[color={left.ColorHex}]({halves[0]}/{halves[1]})[/color]";
            }
        }

        return $"({token})";
    }

    private static string EscapeBbCode(string text) =>
        text.Replace("[", "[lb]", StringComparison.Ordinal);
}
