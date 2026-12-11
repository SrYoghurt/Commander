using System;
using System.IO;
using GodotClient.Services;
using MtgEngine.Core.Mana;

namespace GodotClient.Tests.Services;

public sealed class ManaSymbolIconCatalogTests
{
    [Theory]
    [InlineData(ManaColor.White, "res://Assets/Symbols/W.svg")]
    [InlineData(ManaColor.Blue, "res://Assets/Symbols/U.svg")]
    [InlineData(ManaColor.Black, "res://Assets/Symbols/B.svg")]
    [InlineData(ManaColor.Red, "res://Assets/Symbols/R.svg")]
    [InlineData(ManaColor.Green, "res://Assets/Symbols/G.svg")]
    [InlineData(ManaColor.Colorless, "res://Assets/Symbols/C.svg")]
    public void GetManaResourcePath_MapsAllManaColorsAndSvgFilesExist(ManaColor color, string expectedPath)
    {
        var path = ManaSymbolIconCatalog.GetManaResourcePath(color);
        Assert.Equal(expectedPath, path);

        var fileName = Path.GetFileName(expectedPath);
        var fullPath = Path.Combine(FindProjectRoot(), "GodotClient", "Assets", "Symbols", fileName);
        Assert.True(File.Exists(fullPath), $"Falta el SVG oficial de maná: {fullPath}");
    }

    [Theory]
    [InlineData("T", "res://Assets/Symbols/T.svg")]
    [InlineData("{U/W}", "res://Assets/Symbols/WU.svg")]
    [InlineData("B/R", "res://Assets/Symbols/BR.svg")]
    [InlineData("2", "res://Assets/Symbols/2.svg")]
    public void TryGetSymbolResourcePath_ResolvesTapGenericAndHybridTokens(string token, string expectedPath)
    {
        Assert.True(ManaSymbolIconCatalog.TryGetSymbolResourcePath(token, out var path));
        Assert.Equal(expectedPath, path);
    }

    [Fact]
    public void ToRichBbCode_UsesWotcSvgImgTagsWhenEnabled()
    {
        var bbcode = ManaSymbolFormatter.ToRichBbCode("{1}, {T}: +1 {B}{R}", preferSvgIcons: true, iconSize: 16);

        Assert.Contains("[img=16x16]res://Assets/Symbols/1.svg[/img]", bbcode);
        Assert.Contains("[img=16x16]res://Assets/Symbols/T.svg[/img]", bbcode);
        Assert.Contains("[img=16x16]res://Assets/Symbols/B.svg[/img]", bbcode);
        Assert.Contains("[img=16x16]res://Assets/Symbols/R.svg[/img]", bbcode);
    }

    private static string FindProjectRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MtgCommander.sln"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del proyecto Commander.");
    }
}
