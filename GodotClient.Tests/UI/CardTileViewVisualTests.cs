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

    [Fact]
    public void P27_CardTooltips_ShouldUseMetallicBorderAndHandTooltipStayAboveCard()
    {
        var root = FindProjectRoot();
        var script = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "CardTileView.cs"));
        var tooltip = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "HandCardHoverTooltip.cs"));
        var table = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "TableView.cs"));

        Assert.Contains("public override GodotObject _MakeCustomTooltip(string forText)", script);
        Assert.Contains("BorderColor = new Color(0.72f, 0.75f, 0.79f, 0.98f)", script);
        Assert.Contains("TooltipText = card.CurrentZone == Zone.Hand", script);
        Assert.Contains("AutowrapMode = TextServer.AutowrapMode.WordSmart", tooltip);
        Assert.Contains("BorderColor = new Color(0.72f, 0.75f, 0.79f, 0.98f)", tooltip);
        Assert.Contains("new Vector2(TooltipWidth, 0)", tooltip);
        Assert.Contains("anchor.Y - Size.Y - TooltipGap", tooltip);
        Assert.Contains("_handRow.FindTile(card.InstanceId)", table);
    }

    [Fact]
    public void CardVfxShadersAndWotcManaPrompts_ShouldBeWiredInClient()
    {
        var root = FindProjectRoot();
        Assert.True(File.Exists(Path.Combine(root, "GodotClient", "Shaders", "SummoningSicknessVfx.gdshader")));
        Assert.True(File.Exists(Path.Combine(root, "GodotClient", "Shaders", "ActivatedAbilityVfx.gdshader")));
        Assert.True(File.Exists(Path.Combine(root, "GodotClient", "Shaders", "StaticAbilityAura.gdshader")));

        var tableScene = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "TableView.tscn"));
        Assert.Contains("[node name=\"ContinuousEffectOverlay\"", tableScene);

        var promptFactory = File.ReadAllText(Path.Combine(root, "GodotClient", "UI", "Table", "PromptOptionButtonFactory.cs"));
        Assert.Contains("ManaSymbolIconCatalog.LoadManaTexture", promptFactory);
        Assert.Contains("PromptButtonMotion.Attach", promptFactory);
        Assert.Contains("ManaSymbolFormatter.ToRichBbCode", promptFactory);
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