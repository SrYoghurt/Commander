using System;
using System.IO;

namespace GodotClient.Tests.UI;

public sealed class TablePromptLayoutTests
{
    [Fact]
    public void P27_DecisionPrompts_ShouldUseMetallicBorderAndRemainCentered()
    {
        var root = FindProjectRoot();
        var tableScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "TableView.tscn"));
        var cardPromptScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "CardActionPrompt.tscn"));
        var actionPromptScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "ActionPromptBar.tscn"));
        var mulliganScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "MulliganPromptBar.tscn"));

        Assert.Contains("[node name=\"CenterPromptLayer\" type=\"CenterContainer\"", tableScene);
        Assert.Contains("parent=\"CenterPromptLayer/PromptStack\"", tableScene);
        Assert.DoesNotContain("[node name=\"MulliganPromptBar\" parent=\"MainHBox/CenterVBox\"", tableScene);
        Assert.DoesNotContain("[node name=\"ActionPromptBar\" parent=\"MainHBox/CenterVBox\"", tableScene);
        Assert.DoesNotContain("[node name=\"CommanderPromptBar\" type=\"HBoxContainer\" parent=\"MainHBox/CenterVBox\"", tableScene);

        foreach (var scene in new[] { tableScene, cardPromptScene, actionPromptScene, mulliganScene })
        {
            Assert.Contains("bg_color = Color(0.03, 0.035, 0.045, 0.90)", scene);
            Assert.Contains("border_color = Color(0.72, 0.75, 0.79, 0.98)", scene);
        }
    }

    [Fact]
    public void PhaseStopBar_ShouldExposeAttackAllButtonDuringCombat()
    {
        var root = FindProjectRoot();
        var phaseScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "PhaseStopBar.tscn"));
        var phaseScript = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "PhaseStopBar.cs"));
        var tableScript = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "TableView.cs"));

        Assert.Contains("[node name=\"AttackAllButton\" type=\"Button\"", phaseScene);
        Assert.Contains("Atacar con todo", phaseScript);
        Assert.Contains("AttackAllRequested", phaseScript);
        Assert.Contains("OnAttackAll", tableScript);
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
