using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace GodotClient.Tests.UI;

public sealed class LobbyPreviewLayoutTests
{
    [Fact]
    public void P27_LocalCommanderPreview_ShouldBeProminentAndKeepCardAspectRatio()
    {
        var root = FindProjectRoot();
        var lobbyPath = Path.Combine(root, "GodotClient", "UI", "Lobby", "LobbyView.tscn");
        var seatPath = Path.Combine(root, "GodotClient", "UI", "Lobby", "LobbyPlayerCard.tscn");

        var localSize = ReadNodeMinimumSize(lobbyPath, "LocalCommanderTexture");
        var seatSize = ReadNodeMinimumSize(seatPath, "CommanderFrame");

        Assert.Equal((144, 201), localSize);
        Assert.True(localSize.Width > seatSize.Width);
        Assert.True(localSize.Height > seatSize.Height);
        Assert.InRange((double)localSize.Width / localSize.Height, 0.70, 0.74);
    }

    [Fact]
    public void P27_ReadyButton_ShouldHaveProminentReadyAndPressedStyles()
    {
        var root = FindProjectRoot();
        var lobbyPath = Path.Combine(root, "GodotClient", "UI", "Lobby", "LobbyView.tscn");
        var readyButton = ReadNodeBlock(lobbyPath, "ReadyButton");

        Assert.Contains("custom_minimum_size = Vector2(0, 48)", readyButton);
        Assert.Contains("theme_override_font_sizes/font_size = 17", readyButton);
        Assert.Contains("theme_override_styles/normal = SubResource(\"StyleBoxFlat_ready_normal\")", readyButton);
        Assert.Contains("theme_override_styles/hover = SubResource(\"StyleBoxFlat_ready_hover\")", readyButton);
        Assert.Contains("theme_override_styles/pressed = SubResource(\"StyleBoxFlat_ready_pressed\")", readyButton);
        Assert.Contains("theme_override_styles/disabled = SubResource(\"StyleBoxFlat_ready_disabled\")", readyButton);
    }

    [Trait("Task", "P-12")]
    [Trait("Task", "P-13")]
    [Fact]
    public void P12_P13_LobbyAndMainScenes_ShouldExposeFavoriteDeckAndStatsControls()
    {
        var root = FindProjectRoot();
        var lobbyPath = Path.Combine(root, "GodotClient", "UI", "Lobby", "LobbyView.tscn");
        var mainPath = Path.Combine(root, "GodotClient", "Main.tscn");
        var statsDialogPath = Path.Combine(root, "GodotClient", "UI", "Common", "MatchStatsDialog.tscn");

        var favButton = ReadNodeBlock(lobbyPath, "FavoriteDeckButton");
        var statsButton = ReadNodeBlock(lobbyPath, "StatsButton");
        var mainStatsNode = ReadNodeBlock(mainPath, "MatchStatsDialog");

        Assert.Contains("text = \"☆\"", favButton);
        Assert.Contains("text = \"Estadísticas\"", statsButton);
        Assert.Contains("visible = false", mainStatsNode);
        Assert.True(File.Exists(statsDialogPath));
    }

    private static string FindProjectRoot()
    {
        for (DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MtgCommander.sln"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del proyecto Commander.");
    }

    private static (int Width, int Height) ReadNodeMinimumSize(string scenePath, string nodeName)
    {
        var sizeLine = ReadNodeBlock(scenePath, nodeName)
            .Split(Environment.NewLine)
            .FirstOrDefault(line => line.StartsWith("custom_minimum_size = ", StringComparison.Ordinal));
        var match = Regex.Match(sizeLine ?? string.Empty, @"Vector2\((\d+), (\d+)\)");
        if (!match.Success) throw new InvalidDataException($"El nodo '{nodeName}' no tiene un tamaño mínimo válido.");

        return (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
    }

    private static string ReadNodeBlock(string scenePath, string nodeName)
    {
        var lines = File.ReadAllLines(scenePath);
        var nodeIndex = Array.FindIndex(lines, line => line.StartsWith($"[node name=\"{nodeName}\"", StringComparison.Ordinal));
        if (nodeIndex < 0) throw new InvalidDataException($"No se encontró el nodo '{nodeName}' en '{scenePath}'.");

        return string.Join(Environment.NewLine, lines.Skip(nodeIndex + 1)
            .TakeWhile(line => !line.StartsWith("[node ", StringComparison.Ordinal)));
    }
}