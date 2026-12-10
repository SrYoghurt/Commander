using System;
using System.IO;
using System.Linq;

namespace GodotClient.Tests.UI;

public sealed class PlayerBattlefieldLayoutTests
{
    [Fact]
    public void P27_PlayerBattlefield_ShouldRemoveLaneHeadingsAndCompactContainers()
    {
        var root = FindProjectRoot();
        var scenePath = Path.Combine(root, "GodotClient", "UI", "Table", "PlayerBattlefieldPanel.tscn");
        var scene = File.ReadAllText(scenePath);

        Assert.DoesNotContain("CreaturesLabel", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("LandsLabel", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("SupportLabel", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("Criaturas", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("Tierras", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("Artefactos y Encantamientos", scene, StringComparison.Ordinal);
        Assert.Contains("content_margin_top = 2.0", scene, StringComparison.Ordinal);
        Assert.Contains("content_margin_bottom = 2.0", scene, StringComparison.Ordinal);
        Assert.Contains("CreaturesRow\" parent=\"CreaturesLane\"", scene, StringComparison.Ordinal);
        Assert.Contains("LandsRow\" parent=\"BottomSupportSplit/LandsLane\"", scene, StringComparison.Ordinal);
        Assert.Contains("SupportRow\" parent=\"BottomSupportSplit/SupportLane\"", scene, StringComparison.Ordinal);
    }

    [Fact]
    public void P27_CommandZone_ShouldCenterCommandersWithoutChangingOtherRows()
    {
        var root = FindProjectRoot();
        var tableScenePath = Path.Combine(root, "GodotClient", "UI", "Table", "TableView.tscn");
        var rowScriptPath = Path.Combine(root, "GodotClient", "UI", "Table", "CardRowContainer.cs");
        var commandRow = ReadNodeBlock(tableScenePath, "CommandZoneRow");
        var rowScript = File.ReadAllText(rowScriptPath);

        Assert.Contains("CenterContent = true", commandRow, StringComparison.Ordinal);
        Assert.Contains("_cardsBox.Alignment = BoxContainer.AlignmentMode.Center", rowScript, StringComparison.Ordinal);
        Assert.Contains("if (CenterContent)", rowScript, StringComparison.Ordinal);
    }

    private static string FindProjectRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MtgCommander.sln"))) return directory.FullName;
        }

        throw new DirectoryNotFoundException("No se encontró la raíz del proyecto Commander.");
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