using System;
using System.Collections.Generic;
using Godot;
using MtgEngine.Core.Mana;

namespace GodotClient.Services;

/// <summary>
/// Catálogo local de símbolos SVG oficiales de maná y tap de WotC (res://Assets/Symbols/*.svg)
/// con caché segura de Texture2D y normalización de híbridos.
/// </summary>
public static class ManaSymbolIconCatalog
{
    public const string SymbolsDirectory = "res://Assets/Symbols";

    private static readonly Dictionary<string, string> KnownSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["W"] = "W", ["U"] = "U", ["B"] = "B", ["R"] = "R", ["G"] = "G", ["C"] = "C",
        ["T"] = "T", ["Q"] = "Q", ["X"] = "X", ["S"] = "S", ["P"] = "P",
        ["0"] = "0", ["1"] = "1", ["2"] = "2", ["3"] = "3", ["4"] = "4",
        ["5"] = "5", ["6"] = "6", ["7"] = "7", ["8"] = "8", ["9"] = "9",
        ["W/U"] = "WU", ["U/W"] = "WU", ["W/B"] = "WB", ["B/W"] = "WB",
        ["U/B"] = "UB", ["B/U"] = "UB", ["U/R"] = "UR", ["R/U"] = "UR",
        ["B/R"] = "BR", ["R/B"] = "BR", ["B/G"] = "BG", ["G/B"] = "BG",
        ["R/G"] = "RG", ["G/R"] = "RG", ["R/W"] = "RW", ["W/R"] = "RW",
        ["G/W"] = "GW", ["W/G"] = "GW", ["G/U"] = "GU", ["U/G"] = "GU"
    };

    private static readonly Dictionary<string, Texture2D?> TextureCache = new(StringComparer.OrdinalIgnoreCase);

    public static string GetSymbolCode(ManaColor color) => color switch
    {
        ManaColor.White => "W",
        ManaColor.Blue => "U",
        ManaColor.Black => "B",
        ManaColor.Red => "R",
        ManaColor.Green => "G",
        _ => "C"
    };

    public static string GetManaResourcePath(ManaColor color) =>
        $"{SymbolsDirectory}/{GetSymbolCode(color)}.svg";

    public static bool TryGetSymbolResourcePath(string? token, out string resourcePath)
    {
        resourcePath = string.Empty;
        if (string.IsNullOrWhiteSpace(token)) return false;

        var trimmed = token.Trim().Trim('{', '}');
        if (!KnownSymbols.TryGetValue(trimmed, out var fileStem)) return false;

        resourcePath = $"{SymbolsDirectory}/{fileStem}.svg";
        return true;
    }

    public static Texture2D? LoadManaTexture(ManaColor color) =>
        LoadTextureByPath(GetManaResourcePath(color));

    public static Texture2D? LoadSymbolTexture(string token) =>
        TryGetSymbolResourcePath(token, out var path) ? LoadTextureByPath(path) : null;

    private static Texture2D? LoadTextureByPath(string resourcePath)
    {
        if (TextureCache.TryGetValue(resourcePath, out var cached)) return cached;
        var loaded = ResourceLoader.Exists(resourcePath) ? GD.Load<Texture2D>(resourcePath) : null;
        TextureCache[resourcePath] = loaded;
        return loaded;
    }
}
