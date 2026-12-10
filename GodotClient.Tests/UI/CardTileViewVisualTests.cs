using System;
using System.IO;

namespace GodotClient.Tests.UI;

public sealed class CardTileViewVisualTests
{
    [Fact]
    public void P27_CardTile_ShouldUseColorPulsesWithoutAbilityTextLabels()
    {
        var root = FindProjectRoot();
        var scene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "CardTileView.tscn"));
        var script = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "CardTileView.cs"));

        Assert.Contains("[node name=\"SummoningSicknessPulse\" type=\"ColorRect\"", scene);
        Assert.Contains("[node name=\"ActivatedAbilityPulse\" type=\"ColorRect\"", scene);
        Assert.Contains("[node name=\"StaticAbilityPulse\" type=\"ColorRect\"", scene);
        Assert.DoesNotContain("SummoningSicknessBadge", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("ActivatedAbilityBadge", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("text = \"MS\"", scene, StringComparison.Ordinal);
        Assert.DoesNotContain("text = \"ACT\"", scene, StringComparison.Ordinal);
        Assert.Contains("card.HasSummoningSickness", script);
        Assert.Contains("AvailableAbilities.Count > 0 || card.AvailableTapManaColors.Count > 0", script);
        Assert.Contains("card.HasStaticAbilities", script);
        Assert.Contains("if (_card is not null) ApplyStateIndicators(_card);", script);
        Assert.Contains("CreateTween().SetLoops()", script);
        Assert.DoesNotContain("tags.Add(\"TAP\")", script, StringComparison.Ordinal);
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