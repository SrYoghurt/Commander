using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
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
        if (ps.Abilities.Mana is { } am)
        {
            if (!am.Ability.UsesManaChoiceDistribution)
                return BuildMana(state.ViewerPlayerId, $"Elige color para {am.Card.Name}:", Enum.GetValues<ManaColor>().Where(c => c != ManaColor.Colorless), ps);

            var title = $"Elige color {am.SelectedColors.Count + 1} de {am.Ability.ManaChoiceCount} para {am.Card.Name}";
            return BuildMana(state.ViewerPlayerId, title, Enum.GetValues<ManaColor>().Where(c => c != ManaColor.Colorless), ps);
        }
        if (ps.PendingHandMenu is CardView hc) return BuildHandMenu(state, hc, ps);
        if (ps.PendingGraveyardMenu is CardView gy) return BuildGraveyardMenu(state, gy, ps);
        if (ps.PendingExileMenu is CardView ex) return BuildExileMenu(state, ex, ps);
        if (ps.PendingPermanentMenu is CardView pc) return BuildPermanentMenu(state.ViewerPlayerId, pc, ps);
        if (ps.Abilities.Discard is { } ad) return BuildAbilityDiscard(state, ad, ps);
        if (ps.Abilities.Target is { } at) return BuildTargets(state, at.Card.Name, at.Ability.RequiredTargetKind, ps);
        if (ps.SpellCast.Current is not null) return SpellCastPromptBuilder.Build(state, ps);
        return new(string.Empty, []);
    }

    private static ActionPromptContent BuildShockland(int viewerId, CardView shockland, TableActionPromptState ps) =>
        new($"{shockland.Name}: ¿pagar 2 vidas para entrar enderezada?", [
            new("Pagar 2 vidas (Enderezada)", () => ps.SelectShocklandPayment(viewerId, true)),
            new("Entrar girada (Gratis)", () => ps.SelectShocklandPayment(viewerId, false))
        ]);

    private static ActionPromptContent BuildMana(int viewerId, string title, IEnumerable<ManaColor> colors, TableActionPromptState ps) =>
        new(title, colors.Select(c => new PromptOption(TableTargetFilter.FormatManaLabel(c),
            () => ps.SelectManaColor(viewerId, c), AccentMana: c, ManaSymbolOnly: true)).ToArray());

    private static ActionPromptContent BuildHandMenu(PlayerViewState state, CardView card, TableActionPromptState ps)
    {
        var isLand = card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase);
        var options = new List<PromptOption>();
        if (isLand)
        {
            options.Add(new($"Jugar tierra: {card.Name}", () => ps.SelectPlayHandCard(state),
                !TablePromptHelpers.CanAttemptLandPlay(state)));
        }
        else if (card.AlternativeCost is not null)
        {
            options.Add(new($"Lanzar normalmente: {card.Name}", () => ps.SelectHandCastOption(state, CastOptionKind.Normal),
                !card.CanAffordWithAutoTap));
            options.Add(new(SpellCastPromptRules.BuildAlternativeCostLabel(card),
                () => ps.SelectHandCastOption(state, CastOptionKind.Alternative)));
        }
        else
        {
            options.Add(new($"Lanzar: {card.Name}", () => ps.SelectPlayHandCard(state), !card.CanAffordWithAutoTap));
            SpellCastPromptRules.AddSpecialCostOptions(options, card, opt => ps.SelectHandCastOption(state, opt));
        }
        if (card.CanPlayBackFaceAsLand && card.BackFace is { } back)
            options.Add(new($"Jugar tierra: {back.Name}", () => ps.SelectPlayHandCard(state, true), !TablePromptHelpers.CanAttemptLandPlay(state)));
        foreach (var ab in card.AvailableHandAbilities)
            options.Add(new(ab.Label, () => ps.SelectAbility(state.ViewerPlayerId, ab.AbilityIndex), !ab.CanActivateNow));
        var title = !isLand && !SpellCastPromptRules.CanAffordAnyCastOption(card) && card.AlternativeCost is null
            ? $"Maná insuficiente para {card.Name}:"
            : $"Opciones para {card.Name}:";
        return new(title, options);
    }

    private static ActionPromptContent BuildExileMenu(PlayerViewState state, CardView card, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        if (card.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase))
        {
            options.Add(new($"Jugar tierra: {card.Name}", () => ps.SelectPlayExileCard(state.ViewerPlayerId),
                !TablePromptHelpers.CanAttemptLandPlay(state)));
        }
        else
        {
            options.Add(new($"Lanzar normalmente: {card.Name}",
                () => ps.SelectExileCastCard(state.ViewerPlayerId, CastOptionKind.Normal), !card.CanAffordWithAutoTap));
            if (card.AlternativeCost is not null)
                options.Add(new(SpellCastPromptRules.BuildAlternativeCostLabel(card),
                    () => ps.SelectExileCastCard(state.ViewerPlayerId, CastOptionKind.Alternative)));
            SpellCastPromptRules.AddSpecialCostOptions(options, card, opt => ps.SelectExileCastCard(state.ViewerPlayerId, opt));
        }

        if (card.CanPlayBackFaceAsLand && card.BackFace is { } back)
            options.Add(new($"Jugar tierra: {back.Name}", () => ps.SelectPlayExileBackFaceAsLand(state.ViewerPlayerId),
                !TablePromptHelpers.CanAttemptLandPlay(state)));
        return new($"Acciones para {card.Name} desde el exilio:", options);
    }

    private static ActionPromptContent BuildGraveyardMenu(PlayerViewState state, CardView card, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        foreach (var source in card.GraveyardLandPlayPermissionSources)
            options.Add(new(
                $"Jugar tierra por efecto de {source}",
                () => ps.SelectPlayGraveyardLand(state.ViewerPlayerId),
                !TablePromptHelpers.CanAttemptLandPlay(state)));
        foreach (var permission in card.GraveyardCastPermissions)
        {
            var label = permission.CastOption switch
            {
                CastOptionKind.Flashback => $"Lanzar {card.Name} con Flashback",
                CastOptionKind.Escape => $"Lanzar {card.Name} por efecto de {permission.SourceName} (Escape)",
                CastOptionKind.Retrace => $"Lanzar {card.Name} por efecto de {permission.SourceName} (Retrace)",
                CastOptionKind.ExplorationBroodship => $"Lanzar {card.Name} por efecto de {permission.SourceName} (sacrificando una tierra)",
                _ => $"Lanzar {card.Name} por efecto de {permission.SourceName}"
            };
            options.Add(new(label, () => ps.SelectCastGraveyardCard(state.ViewerPlayerId, permission.CastOption)));
        }
        return new($"Opciones de {card.Name} en el cementerio:", options);
    }

    private static ActionPromptContent BuildPermanentMenu(int viewerId, CardView card, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        if (!card.IsTapped)
            foreach (var c in card.AvailableTapManaColors)
                options.Add(new(TableTargetFilter.FormatManaLabel(c), () => ps.SelectManaColor(viewerId, c),
                    AccentMana: c, ManaSymbolOnly: true));
        foreach (var ab in card.AvailableAbilities)
            options.Add(new(ab.Label, () => ps.SelectAbility(viewerId, ab.AbilityIndex), !ab.CanActivateNow));
        return new($"Habilidades de {card.Name}:", options);
    }

    private static ActionPromptContent BuildAbilityDiscard(PlayerViewState state, PendingAbilityDiscardPrompt prompt, TableActionPromptState ps)
    {
        var isSac = !string.IsNullOrWhiteSpace(prompt.Ability.SacrificeControlledType);
        var isTap = !string.IsNullOrWhiteSpace(prompt.Ability.TapControlledTypeCost);
        var selectedFood = prompt.Ability.ForageCost
            && prompt.ChosenCardIds.Any(id => state.Battlefield.Any(card => card.InstanceId == id));
        var forageSelectionComplete = prompt.Ability.ForageCost
            && (selectedFood || prompt.ChosenCardIds.Count == 3);
        var pool = prompt.Ability.ForageCost
            ? (forageSelectionComplete
                ? Enumerable.Empty<CardView>()
                : state.Battlefield.Concat(state.Players.FirstOrDefault(player => player.PlayerId == state.ViewerPlayerId)?.Graveyard ?? []))
                .Where(card => !prompt.ChosenCardIds.Contains(card.InstanceId))
                .Where(card => prompt.ChosenCardIds.Count == 0
                    || (selectedFood && card.CurrentZone == MtgEngine.Core.State.Zone.Battlefield)
                    || (!selectedFood && card.CurrentZone == MtgEngine.Core.State.Zone.Graveyard))
            : isSac || isTap
                ? state.Battlefield.Where(card => !prompt.ChosenCardIds.Contains(card.InstanceId))
                : state.ViewerHand.Where(card => !prompt.ChosenCardIds.Contains(card.InstanceId));
        var prefix = prompt.Ability.ForageCost ? "Elegir coste" : isSac ? "Sacrificar" : isTap ? "Girar" : "Descartar";
        var options = pool.Where(x => TableTargetFilter.IsValidAbilityCostCard(x, prompt.Card, prompt.Ability, state.ViewerPlayerId))
            .Select(c => new PromptOption($"{prefix}: {c.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, c.InstanceId)))
            .ToArray();
        if (prompt.Ability.ForageCost)
            options = [.. options, new PromptOption("Confirmar Forage", () => ps.Abilities.ConfirmAbilityCost(state.ViewerPlayerId),
                Disabled: prompt.ChosenCardIds.Count is not (1 or 3))];
        return new(TableTargetFilter.BuildAbilityCostPromptText(prompt), options);
    }

    internal static ActionPromptContent BuildTargets(PlayerViewState state, string sourceName, TargetKind kind, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
            foreach (var p in state.Players.Where(p => !p.HasLost))
                options.Add(new(p.PlayerId == state.ViewerPlayerId ? $"Yo ({p.Name})" : p.Name, () => ps.SelectExplicitTarget(state.ViewerPlayerId, p.PlayerId)));
        if (kind == TargetKind.SpellOnStack)
            foreach (var item in state.Stack)
            {
                if (!item.IsSpell) continue;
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
