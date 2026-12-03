using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Construye las opciones y etiquetas de la barra de prompts sin acoplar lógica a nodos Godot.
/// </summary>
public static class ActionPromptOptionBuilder
{
    public static ActionPromptContent Build(PlayerViewState state, TableActionPromptState ps)
    {
        if (ps.PendingShockland is CardView sh) return BuildShockland(state.ViewerPlayerId, sh, ps);
        if (ps.PendingManaSource is CardView mc) return BuildMana(state.ViewerPlayerId, $"Elige maná para {mc.Name}:", mc.AvailableTapManaColors, ps);
        if (ps.Abilities.Mana is { } am) return BuildMana(state.ViewerPlayerId, $"Elige color para {am.Card.Name}:", Enum.GetValues<ManaColor>().Where(c => c != ManaColor.Colorless), ps);
        if (ps.PendingHandMenu is CardView hc) return BuildHandMenu(state, hc, ps);
        if (ps.PendingPermanentMenu is CardView pc) return BuildPermanentMenu(state.ViewerPlayerId, pc, ps);
        if (ps.Abilities.Discard is { } ad) return BuildAbilityDiscard(state, ad, ps);
        if (ps.Abilities.Target is { } at) return BuildTargets(state, at.Card.Name, at.Ability.RequiredTargetKind, ps);
        if (ps.SpellCast.Current is not null) return BuildSpellCast(state, ps);
        return new(string.Empty, []);
    }

    private static ActionPromptContent BuildSpellCast(PlayerViewState state, TableActionPromptState ps)
    {
        var p = ps.SpellCast.Current!;
        if (ps.SpellCast.NeedsMode) return BuildSpellModes(state.ViewerPlayerId, p.Card, ps);
        if (ps.SpellCast.NeedsX) return BuildSpellX(state.ViewerPlayerId, p, ps);
        if (ps.SpellCast.NeedsCostCard) return BuildSpellCost(state, p.Card, ps);
        return BuildTargets(state, p.Card.Name, p.EffectiveTargetKind, ps);
    }

    private static ActionPromptContent BuildSpellModes(int viewerId, CardView card, TableActionPromptState ps) =>
        new($"Elige modo para {card.Name}:", card.AvailableModes
            .Select(m => new PromptOption(m.Label, () => ps.SpellCast.SelectMode(viewerId, m.ModeIndex)))
            .ToArray());

    private static ActionPromptContent BuildSpellX(int viewerId, PendingSpellCastPrompt p, TableActionPromptState ps)
    {
        var max = Math.Max(0, p.Card.MaxAffordableX);
        var options = Enumerable.Range(0, Math.Min(max, 6) + 1)
            .Select(x => new PromptOption($"X = {x}", () => ps.SpellCast.SelectX(viewerId, x)))
            .ToList();
        if (max > 6)
        {
            options.Add(new("-1", () => ps.SpellCast.AdjustDraftX(-1)));
            options.Add(new("+1", () => ps.SpellCast.AdjustDraftX(1)));
            options.Add(new($"Lanzar X = {p.DraftXValue}", () => ps.SpellCast.SelectX(viewerId, p.DraftXValue)));
            options.Add(new($"Máx ({max})", () => ps.SpellCast.SelectX(viewerId, max)));
        }

        return new($"Elige {{X}} para {p.Card.Name} (máx pagable: {max}):", options);
    }

    private static ActionPromptContent BuildShockland(int viewerId, CardView shockland, TableActionPromptState ps) =>
        new($"{shockland.Name}: ¿pagar 2 vidas para entrar enderezada?", [
            new("Pagar 2 vidas (Enderezada)", () => ps.SelectShocklandPayment(viewerId, true)),
            new("Entrar girada (Gratis)", () => ps.SelectShocklandPayment(viewerId, false))
        ]);

    private static ActionPromptContent BuildMana(int viewerId, string title, IEnumerable<ManaColor> colors, TableActionPromptState ps) =>
        new(title, colors.Select(c => new PromptOption($"● {TableTargetFilter.FormatManaLabel(c)}", () => ps.SelectManaColor(viewerId, c), AccentMana: c)).ToArray());

    private static ActionPromptContent BuildHandMenu(PlayerViewState state, CardView card, TableActionPromptState ps)
    {
        var frontLabel = card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase) ? "Jugar tierra" : $"Lanzar: {card.Name}";
        var options = new List<PromptOption> { new(frontLabel, () => ps.SelectPlayHandCard(state)) };
        if (card.CanPlayBackFaceAsLand && card.BackFace is { } back)
            options.Add(new($"Jugar tierra: {back.Name}", () => ps.SelectPlayHandCard(state, true), !TablePromptHelpers.CanAttemptLandPlay(state)));
        foreach (var ab in card.AvailableHandAbilities)
            options.Add(new(ab.Label, () => ps.SelectAbility(state.ViewerPlayerId, ab.AbilityIndex), !ab.CanActivateNow));
        return new($"Opciones para {card.Name}:", options);
    }

    private static ActionPromptContent BuildPermanentMenu(int viewerId, CardView card, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        if (!card.IsTapped)
            foreach (var c in card.AvailableTapManaColors)
                options.Add(new($"Agregar {TableTargetFilter.FormatManaLabel(c)}", () => ps.SelectManaColor(viewerId, c), AccentMana: c));
        foreach (var ab in card.AvailableAbilities)
            options.Add(new(ab.Label, () => ps.SelectAbility(viewerId, ab.AbilityIndex), !ab.CanActivateNow));
        return new($"Habilidades de {card.Name}:", options);
    }

    private static ActionPromptContent BuildSpellCost(PlayerViewState state, CardView spell, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        foreach (var c in state.ViewerHand.Where(h => TableTargetFilter.IsValidAdditionalCostCard(h, spell, state.ViewerPlayerId)))
            options.Add(new($"Descartar: {c.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, c.InstanceId)));
        foreach (var b in state.Battlefield.Where(p => TableTargetFilter.IsValidAdditionalCostCard(p, spell, state.ViewerPlayerId)))
            options.Add(new($"Sacrificar: {b.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, b.InstanceId)));
        return new(TableTargetFilter.BuildAdditionalCostPromptText(spell), options);
    }

    private static ActionPromptContent BuildAbilityDiscard(PlayerViewState state, PendingAbilityDiscardPrompt prompt, TableActionPromptState ps)
    {
        var isSac = !string.IsNullOrWhiteSpace(prompt.Ability.SacrificeControlledType);
        var pool = isSac ? state.Battlefield : state.ViewerHand.Where(h => !prompt.ChosenCardIds.Contains(h.InstanceId));
        var prefix = isSac ? "Sacrificar" : "Descartar";
        var options = pool.Where(x => TableTargetFilter.IsValidAbilityCostCard(x, prompt.Card, prompt.Ability, state.ViewerPlayerId))
            .Select(c => new PromptOption($"{prefix}: {c.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, c.InstanceId)))
            .ToArray();
        return new(TableTargetFilter.BuildAbilityCostPromptText(prompt), options);
    }

    private static ActionPromptContent BuildTargets(PlayerViewState state, string sourceName, TargetKind kind, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
            foreach (var p in state.Players.Where(p => !p.HasLost))
                options.Add(new(p.PlayerId == state.ViewerPlayerId ? $"Yo ({p.Name})" : p.Name, () => ps.SelectExplicitTarget(state.ViewerPlayerId, p.PlayerId)));
        if (kind == TargetKind.SpellOnStack)
            foreach (var item in state.Stack)
            {
                var detail = string.IsNullOrWhiteSpace(item.AbilityText) ? item.CardName : $"{item.CardName}: {item.AbilityText}";
                options.Add(new($"{detail} (J{item.ControllerId + 1})", () => ps.SelectExplicitTarget(state.ViewerPlayerId, item.StackItemId)));
            }
        if (kind is TargetKind.LandInOwnGraveyard or TargetKind.CreatureInGraveyard or TargetKind.CardInGraveyard)
            AddGraveyardTargetOptions(state, kind, ps, options);
        return new(TableTargetFilter.BuildTargetPromptText(sourceName, kind), options);
    }

    private static void AddGraveyardTargetOptions(PlayerViewState state, TargetKind kind, TableActionPromptState ps, List<PromptOption> options)
    {
        var cards = kind == TargetKind.LandInOwnGraveyard
            ? state.Players.First(p => p.PlayerId == state.ViewerPlayerId).Graveyard
            : state.Players.SelectMany(p => p.Graveyard);
        foreach (var c in cards)
        {
            if (kind == TargetKind.LandInOwnGraveyard && !c.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase)) continue;
            if (kind == TargetKind.CreatureInGraveyard && !c.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase)) continue;
            options.Add(new($"{c.Name} (Cem.)", () => ps.SelectExplicitTarget(state.ViewerPlayerId, c.InstanceId)));
        }
    }
}
