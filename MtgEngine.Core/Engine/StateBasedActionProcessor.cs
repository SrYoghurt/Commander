using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Ejecuta State-Based Actions (SBA) y gestiona el reemplazo de Comandante (Regla 903.9).
/// </summary>
public sealed class StateBasedActionProcessor
{
    public void Process(GameState state, List<GameEvent> events)
    {
        const int maxIterations = 16;
        for (var i = 0; i < maxIterations; i++)
        {
            var changed = AnnihilateOpposingCounters(state);
            changed |= CheckPlayerLosses(state, events);
            changed |= CheckCreatureDeaths(state, events);
            changed |= ProcessPendingDieReturns(state, events);
            CheckLegendRule(state, events);
            CleanupTokensOutsideBattlefield(state);

            if (!changed)
            {
                break;
            }
        }

        QueueCommanderReplacements(state, events);
    }

    public void ApplyCommanderZoneChoice(
        GameState state,
        ChooseCommanderZoneReplacementAction action,
        List<GameEvent> events)
    {
        var pending = state.PendingCommanderReplacements.FirstOrDefault(
            p => p.PlayerId == action.PlayerId && p.CardInstanceId == action.CardInstanceId);
        if (pending is null) return;

        state.PendingCommanderReplacements.Remove(pending);
        var card = state.GetCard(action.CardInstanceId);
        card.CommanderReplacementResolvedInCurrentZone = true;
        if (!action.MoveToCommandZone) return;

        var fromZone = card.CurrentZone;
        state.MoveCardZone(card.InstanceId, Zone.Command);
        card.CommanderReplacementResolvedInCurrentZone = true;
        events.Add(new ZoneChangedEvent(card.InstanceId, fromZone, Zone.Command));
    }

    private static bool CheckPlayerLosses(GameState state, List<GameEvent> events)
    {
        var anyLost = false;
        foreach (var player in state.Players)
        {
            if (player.HasLost) continue;
            var reason = GetLossReason(player);
            if (reason is null) continue;

            player.HasLost = true;
            anyLost = true;
            events.Add(new PlayerLostEvent(player.PlayerId, reason));
        }

        return anyLost;
    }

    private static string? GetLossReason(PlayerState player)
    {
        if (player.CantLoseThisTurn) return null;
        if (player.AttemptedDrawFromEmptyLibrary) return "Intentó robar con la biblioteca vacía";
        if (player.Life <= 0) return "Vida <= 0";
        if (player.HasLethalCommanderDamage()) return "21+ de daño de comandante";
        return player.PoisonCounters >= PlayerState.PoisonLossThreshold ? "10+ contadores de veneno" : null;
    }

    private static bool CheckCreatureDeaths(GameState state, List<GameEvent> events)
    {
        var toGraveyard = new List<int>();
        var toExile = new List<int>();
        var regenerated = false;
        foreach (var permanentId in state.Battlefield)
        {
            var card = state.GetCard(permanentId);
            if (!ShouldDieFromState(state, card)) continue;
            if (CanRegenerateFromLethalDamage(state, card)
                && BelloCastOptionRules.TryConsumeRegenerationShield(state, card, events))
            {
                regenerated = true;
                continue;
            }

            (card.ExileIfDiesThisTurn ? toExile : toGraveyard).Add(permanentId);
        }

        var changed = regenerated | MoveAllToZone(state, toGraveyard, Zone.Graveyard, events);
        changed |= MoveAllToZone(state, toExile, Zone.Exile, events);
        return changed;
    }

    private static bool CanRegenerateFromLethalDamage(GameState state, CardInstance card) =>
        CardCharacteristicEvaluator.IsCreature(state, card)
        && CardCharacteristicEvaluator.GetEffectiveToughness(state, card) > 0;

    private static bool ShouldDieFromState(GameState state, CardInstance card)
    {
        if (CardFaceHelper.IsPlaneswalker(card) && card.Counters.GetValueOrDefault(CounterType.Loyalty, 0) <= 0) return true;
        if (AuraRules.IsAura(card)
            && (card.AttachedToId is not int hostId
                || !state.Cards.TryGetValue(hostId, out var host)
                || !AuraRules.CanStayAttachedTo(state, card, host)))
            return true;
        if (!CardCharacteristicEvaluator.IsCreature(state, card)) return false;

        var toughness = CardCharacteristicEvaluator.GetEffectiveToughness(state, card);
        if (toughness <= 0) return true;
        if (CardCharacteristicEvaluator.HasKeyword(state, card, "Indestructible")) return false;
        return card.HasDeathtouchDamage || (card.DamageMarked > 0 && card.DamageMarked >= toughness);
    }

    private static bool AnnihilateOpposingCounters(GameState state)
    {
        var changed = false;
        foreach (var id in state.Battlefield)
        {
            var counters = state.GetCard(id).Counters;
            var plus = counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0);
            var minus = counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0);
            if (plus <= 0 || minus <= 0) continue;

            var cancel = Math.Min(plus, minus);
            SetOrRemoveCounter(counters, CounterType.PlusOnePlusOne, plus - cancel);
            SetOrRemoveCounter(counters, CounterType.MinusOneMinusOne, minus - cancel);
            changed = true;
        }

        return changed;
    }

    private static void SetOrRemoveCounter(Dictionary<CounterType, int> counters, CounterType type, int value)
    {
        if (value <= 0) counters.Remove(type);
        else counters[type] = value;
    }

    private static void CheckLegendRule(GameState state, List<GameEvent> events)
    {
        var groups = state.Battlefield
            .Select(state.GetCard)
            .Where(CardFaceHelper.IsLegendary)
            .GroupBy(c => (c.ControllerId, Name: CardFaceHelper.GetName(c).ToUpperInvariant()))
            .Where(g => g.Count() > 1);

        foreach (var group in groups)
        {
            var ids = group.Select(c => c.InstanceId).ToArray();
            var alreadyQueued = state.PendingCardChoices.Any(p =>
                p.PlayerId == group.Key.ControllerId
                && p.Then?.Key == CardChoiceContinuations.LegendRuleKeepChosen
                && ids.Any(id => p.EligibleCardInstanceIds.Contains(id)));
            if (alreadyQueued) continue;

            var name = CardFaceHelper.GetName(group.First());
            CardChoiceManager.Queue(
                state, group.Key.ControllerId, "Regla de Leyendas",
                $"Controlas varias copias de {name}: elige cuál conservar (las demás van al cementerio)",
                Zone.Battlefield, CardChoiceScope.Own,
                new CardChoiceFilter(IncludeCardIds: ids, OnlyIncludedIds: true),
                CardChoiceOperation.SelectOnly, 1, 1, events,
                CardChoiceContinuations.LegendRuleKeepChosenFor(group.Key.ControllerId, ids));
        }
    }

    private static bool ProcessPendingDieReturns(GameState state, List<GameEvent> events)
    {
        var changed = false;
        if (state.PendingForcedSacrificeIds.Count > 0)
        {
            var sacIds = state.PendingForcedSacrificeIds.ToArray();
            state.PendingForcedSacrificeIds.Clear();
            foreach (var id in sacIds) PermanentLifecycleHelper.SacrificePermanent(state, id, events);
            changed = true;
        }

        if (state.PendingDieReturnIds.Count == 0) return changed;
        var ids = state.PendingDieReturnIds.ToArray();
        state.PendingDieReturnIds.Clear();
        foreach (var cardId in ids)
        {
            var ownerId = state.GetCard(cardId).OwnerId;
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, cardId, ownerId, entersTapped: true, events);
        }

        return true;
    }

    private static bool MoveAllToZone(GameState state, List<int> instanceIds, Zone destination, List<GameEvent> events)
    {
        foreach (var id in instanceIds)
        {
            state.MoveCardZone(id, destination);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, destination));
        }

        return instanceIds.Count > 0;
    }

    private static void CleanupTokensOutsideBattlefield(GameState state)
    {
        foreach (var card in state.Cards.Values)
        {
            if (!card.IsToken || card.CurrentZone == Zone.Battlefield)
            {
                continue;
            }

            state.GetPlayer(card.OwnerId).GetOwnedZoneList(card.CurrentZone)?.Remove(card.InstanceId);
        }
    }

    private static void QueueCommanderReplacements(GameState state, List<GameEvent> events)
    {
        foreach (var player in state.Players)
        {
            foreach (var cmdrId in player.CommanderIds)
            {
                var card = state.GetCard(cmdrId);
                var eligibleZone = card.CurrentZone is Zone.Graveyard or Zone.Exile;
                if (!eligibleZone || card.CommanderReplacementResolvedInCurrentZone)
                {
                    continue;
                }

                var alreadyPending = state.PendingCommanderReplacements.Any(p => p.CardInstanceId == cmdrId);
                if (alreadyPending)
                {
                    continue;
                }

                state.PendingCommanderReplacements.Add(new PendingCommanderReplacement(card.OwnerId, cmdrId, card.CurrentZone));
                events.Add(new CommanderReplacementChoiceRequestedEvent(card.OwnerId, cmdrId, card.CurrentZone));
            }
        }
    }
}
