using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

/// <summary>
/// Construye las opciones de prompt para los pasos de lanzamiento de un hechizo (modos, Kicker/Multikicker, {X} y costes adicionales).
/// </summary>
public static class SpellCastPromptBuilder
{
    public static ActionPromptContent Build(PlayerViewState state, TableActionPromptState ps)
    {
        var p = ps.SpellCast.Current!;
        if (ps.SpellCast.NeedsCastOption) return BuildCastOptions(state.ViewerPlayerId, p.Card, ps);
        if (ps.SpellCast.NeedsGiftRecipient) return BuildGiftRecipients(state, ps);
        if (ps.SpellCast.NeedsMode) return BuildModes(state.ViewerPlayerId, p.Card, ps);
        if (ps.SpellCast.NeedsKicker) return BuildKicker(state.ViewerPlayerId, p, ps);
        if (ps.SpellCast.NeedsX) return BuildX(state.ViewerPlayerId, p, ps);
        if (ps.SpellCast.NeedsCostCard) return BuildCost(state, p, ps);
        if (ps.SpellCast.NeedsConvoke) return BuildConvoke(state, ps);
        return ActionPromptOptionBuilder.BuildTargets(state, p.Card.Name, p.EffectiveTargetKind, ps);
    }

    private static ActionPromptContent BuildCastOptions(int viewerId, CardView card, TableActionPromptState ps)
    {
        var options = new List<PromptOption>
        {
            new(card.CanAffordWithAutoTap ? "Lanzar normalmente" : "Maná insuficiente para lanzamiento normal",
                () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Normal), Disabled: !card.CanAffordWithAutoTap)
        };
        if (SpellCastPromptRules.HasGift(card))
            options.Add(new("Prometer Gift", () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Gift)));
        if (card.AlternativeCost is not null)
            options.Add(new(SpellCastPromptRules.BuildAlternativeCostLabel(card),
                () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Alternative)));
        if (SpellCastPromptRules.HasPrototype(card))
            options.Add(new(SpellCastPromptRules.BuildPrototypeLabel(card),
                () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Prototype),
                Disabled: !card.CanAffordPrototypeWithAutoTap));
        if (SpellCastPromptRules.HasImpending(card))
            options.Add(new(SpellCastPromptRules.BuildImpendingLabel(card),
                () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Impending),
                Disabled: !card.CanAffordImpendingWithAutoTap));
        if (SpellCastPromptRules.HasOffspring(card))
            options.Add(new(SpellCastPromptRules.BuildOffspringLabel(card),
                () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Offspring),
                Disabled: !card.CanAffordOffspringWithAutoTap));
        if (SpellCastPromptRules.HasAdventure(card))
            options.Add(new($"Lanzar Adventure: {card.BackFace!.Name}", () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.Adventure)));
        if (SpellCastPromptRules.IsRoom(card))
        {
            var backName = card.BackFace?.Name ?? card.Name;
            options.Add(new($"Lanzar cara Room: {backName}", () => ps.SpellCast.SelectCastOption(viewerId, CastOptionKind.RoomBackHalf)));
        }

        return new($"Elige cómo lanzar {card.Name}:", options);
    }

    private static ActionPromptContent BuildGiftRecipients(PlayerViewState state, TableActionPromptState ps) =>
        new($"Elige el oponente destinatario del Gift de {ps.SpellCast.Current!.Card.Name}:",
            state.Players.Where(player => player.PlayerId != state.ViewerPlayerId && !player.HasLost)
                .Select(player => new PromptOption(player.Name, () => ps.SpellCast.SelectGiftRecipient(state, player.PlayerId)))
                .ToArray());

    private static ActionPromptContent BuildConvoke(PlayerViewState state, TableActionPromptState ps)
    {
        var prompt = ps.SpellCast.Current!;
        var selected = prompt.ChosenConvokeCreatureIds ?? [];
        var creatures = state.Battlefield.Where(card => card.ControllerId == state.ViewerPlayerId
            && !card.IsTapped && SpellCastPromptRules.IsConvokeCreature(card));
        var options = creatures.Select(card => new PromptOption(
            $"{(selected.Contains(card.InstanceId) ? "✓ " : string.Empty)}Girar {card.Name} para Convoke",
            () => ps.SpellCast.ToggleConvokeCreature(state, card.InstanceId))).ToList();
        options.Add(new($"Confirmar selección ({selected.Count})", () => ps.SpellCast.ConfirmConvoke(state.ViewerPlayerId)));
        return new($"Elige criaturas para pagar con Convoke por {prompt.Card.Name}:", options);
    }

    private static ActionPromptContent BuildModes(int viewerId, CardView card, TableActionPromptState ps) =>
        new($"Elige modo para {card.Name}:", card.AvailableModes
            .Select(m => new PromptOption(m.Label, () => ps.SpellCast.SelectMode(viewerId, m.ModeIndex)))
            .ToArray());

    private static ActionPromptContent BuildKicker(int viewerId, PendingSpellCastPrompt p, TableActionPromptState ps)
    {
        var max = Math.Max(0, p.Card.MaxAffordableKicker);
        var costLabel = string.IsNullOrWhiteSpace(p.Card.KickerCostText) ? string.Empty : $" {p.Card.KickerCostText}";
        if (!p.Card.IsMultikicker)
        {
            return new($"¿Pagar Kicker{costLabel} para {p.Card.Name}?", [
                new("Normal (sin Kicker)", () => ps.SpellCast.SelectKicker(viewerId, 0)),
                new($"Con Kicker{costLabel}", () => ps.SpellCast.SelectKicker(viewerId, 1), Disabled: max < 1)
            ]);
        }

        var options = new List<PromptOption> { new("Sin Multikicker (0)", () => ps.SpellCast.SelectKicker(viewerId, 0)) };
        for (var k = 1; k <= Math.Min(max, 6); k++)
        {
            var count = k;
            options.Add(new($"Multikicker x{count}", () => ps.SpellCast.SelectKicker(viewerId, count)));
        }

        if (max > 6)
        {
            options.Add(new("-1", () => ps.SpellCast.AdjustDraftKicker(-1)));
            options.Add(new("+1", () => ps.SpellCast.AdjustDraftKicker(1)));
            options.Add(new($"Lanzar x{p.DraftKickerCount}", () => ps.SpellCast.SelectKicker(viewerId, p.DraftKickerCount)));
            options.Add(new($"Máx ({max})", () => ps.SpellCast.SelectKicker(viewerId, max)));
        }

        return new($"Elige Multikicker{costLabel} para {p.Card.Name} (máx pagable: {max}):", options);
    }

    private static ActionPromptContent BuildX(int viewerId, PendingSpellCastPrompt p, TableActionPromptState ps)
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

    private static ActionPromptContent BuildCost(PlayerViewState state, PendingSpellCastPrompt prompt, TableActionPromptState ps)
    {
        var options = new List<PromptOption>();
        var spell = prompt.Card with
        {
            RequiredAdditionalCost = prompt.Card.GraveyardCastPermissions
                .FirstOrDefault(permission => permission.CastOption == prompt.CastOption)?.AdditionalCost
                ?? prompt.Card.RequiredAdditionalCost
        };
        if (prompt.CastOption == CastOptionKind.Alternative && prompt.Card.AlternativeCost is { } alternative)
        {
            var selected = prompt.ChosenAlternativeCostCardIds ?? [];
            var cards = state.ViewerHand.Concat(state.Battlefield)
                .Where(card => TableTargetFilter.IsValidAlternativeCostCard(card, prompt.Card, state.ViewerPlayerId, selected));
            var paymentText = alternative.CardPaymentKind switch
            {
                SpellAlternativeCostCardPaymentKind.ExileFromHand => $"Exilia {alternative.RequiredCardCount} carta(s) válida(s) de tu mano",
                SpellAlternativeCostCardPaymentKind.SacrificeCreature => $"Sacrifica {alternative.RequiredCardCount} criatura(s) válida(s)",
                SpellAlternativeCostCardPaymentKind.ReturnToHand => $"Devuelve {alternative.RequiredCardCount} permanente(s) válida(s) a la mano",
                _ => "Elige cartas para el coste alternativo"
            };
            return new($"{paymentText} para {spell.Name} ({selected.Count}/{alternative.RequiredCardCount}):", cards
                .Select(card => new PromptOption($"Elegir: {card.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, card.InstanceId)))
                .ToArray());
        }
        if (prompt.CastOption == CastOptionKind.Escape)
        {
            var selected = prompt.ChosenExileCostCardIds ?? [];
            var graveyard = state.Players.First(p => p.PlayerId == state.ViewerPlayerId).Graveyard;
            foreach (var card in graveyard.Where(c => c.InstanceId != spell.InstanceId && !selected.Contains(c.InstanceId)))
                options.Add(new($"Exiliar: {card.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, card.InstanceId)));
            return new($"Elige 3 cartas de tu cementerio para exiliar por Escape ({selected.Count}/3):", options);
        }

        if (prompt.CastOption == CastOptionKind.Retrace)
        {
            foreach (var card in state.ViewerHand.Where(c => c.TypeLine.Contains("Land", StringComparison.OrdinalIgnoreCase)))
                options.Add(new($"Descartar tierra: {card.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, card.InstanceId)));
            return new($"Elige una tierra de tu mano para descartar por Retrace de {spell.Name}:", options);
        }

        foreach (var c in state.ViewerHand.Where(h => TableTargetFilter.IsValidAdditionalCostCard(h, spell, state.ViewerPlayerId)))
            options.Add(new($"Descartar: {c.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, c.InstanceId)));
        foreach (var b in state.Battlefield.Where(p => TableTargetFilter.IsValidAdditionalCostCard(p, spell, state.ViewerPlayerId)))
            options.Add(new($"Sacrificar: {b.Name}", () => ps.SelectCostCard(state.ViewerPlayerId, b.InstanceId)));
        return new(TableTargetFilter.BuildAdditionalCostPromptText(spell), options);
    }
}
