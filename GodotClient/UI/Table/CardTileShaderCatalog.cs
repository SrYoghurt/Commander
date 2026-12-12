using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.UI.Table;

/// <summary>
/// Catálogo centralizado de ShaderMaterials y utilidades visuales puras para <see cref="CardTileView"/>.
/// </summary>
internal static class CardTileShaderCatalog
{
    public const string PlayableGlowPath = "res://Shaders/PlayableGlow.gdshader";
    public const string CommanderFoilPath = "res://Shaders/CommanderFoil.gdshader";
    public const string SummoningSicknessPath = "res://Shaders/SummoningSicknessVfx.gdshader";
    public const string ActivatedAbilityPath = "res://Shaders/ActivatedAbilityVfx.gdshader";
    public const string StaticAbilityAuraPath = "res://Shaders/StaticAbilityAura.gdshader";

    private static readonly Lazy<ShaderMaterial?> PlayableGlow = new(() => CreateSharedMaterial(PlayableGlowPath));
    private static readonly Lazy<ShaderMaterial?> CommanderFoil = new(() => CreateSharedMaterial(CommanderFoilPath));
    private static readonly Lazy<ShaderMaterial?> SummoningSickness = new(() => CreateSharedMaterial(SummoningSicknessPath));
    private static readonly Lazy<ShaderMaterial?> ActivatedAbility = new(() => CreateSharedMaterial(ActivatedAbilityPath));
    private static readonly Lazy<ShaderMaterial?> StaticAbilityAura = new(() => CreateSharedMaterial(StaticAbilityAuraPath));

    public static ShaderMaterial? GetArtMaterial(CardView card) =>
        (card.CanAffordWithAutoTap || card.CanAffordPrototypeWithAutoTap || card.CanAffordImpendingWithAutoTap)
        && card.CurrentZone is Zone.Hand or Zone.Command
            ? PlayableGlow.Value
            : card.IsCommander ? CommanderFoil.Value : null;

    public static void AttachOverlayMaterials(ColorRect summoningSickness, ColorRect activatedAbility, ColorRect staticAbility)
    {
        summoningSickness.Material ??= SummoningSickness.Value;
        activatedAbility.Material ??= ActivatedAbility.Value;
        staticAbility.Material ??= StaticAbilityAura.Value;
    }

    public static Color GetActivatedAbilityColor(CardView card)
    {
        var canActivateNow = (!card.IsTapped && card.AvailableTapManaColors.Count > 0)
            || card.AvailableAbilities.Any(a => a.CanActivateNow);
        return canActivateNow
            ? new Color(1.0f, 0.72f, 0.20f, 0.92f)
            : new Color(0.95f, 0.56f, 0.16f, 0.42f);
    }

    public static string BuildBadgeText(CardView card)
    {
        var tags = new List<string>();
        if (card.IsCommander) tags.Add("CMD");
        if (card.CurrentZone == Zone.Battlefield && card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase))
            tags.Add($"{card.EffectivePower}/{card.EffectiveToughness}");
        if (card.Counters.Count > 0)
            tags.Add($"C:{card.Counters.Values.Sum()}");
        return string.Join(" ", tags);
    }

    private static ShaderMaterial? CreateSharedMaterial(string shaderPath) =>
        ResourceLoader.Exists(shaderPath) ? new ShaderMaterial { Shader = GD.Load<Shader>(shaderPath) } : null;
}
