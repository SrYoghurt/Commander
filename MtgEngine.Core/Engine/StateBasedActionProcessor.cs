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
            var changed = CheckPlayerLosses(state, events);
            changed |= CheckCreatureDeaths(state, events);
            changed |= ProcessPendingDieReturns(state, events);
            changed |= CheckLegendRule(state, events);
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
        if (pending is null)
        {
            return;
        }

        state.PendingCommanderReplacements.Remove(pending);
        var card = state.GetCard(action.CardInstanceId);
        card.CommanderReplacementResolvedInCurrentZone = true;

        if (!action.MoveToCommandZone)
        {
            return;
        }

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
            if (player.HasLost)
            {
                continue;
            }

            var reason = GetLossReason(player);
            if (reason is null)
            {
                continue;
            }

            player.HasLost = true;
            anyLost = true;
            events.Add(new PlayerLostEvent(player.PlayerId, reason));
        }

        return anyLost;
    }

    private static string? GetLossReason(PlayerState player)
    {
        if (player.Life <= 0)
        {
            return "Vida <= 0";
        }

        if (player.HasLethalCommanderDamage())
        {
            return "21+ de daño de comandante";
        }

        return player.PoisonCounters >= PlayerState.PoisonLossThreshold
            ? "10+ contadores de veneno"
            : null;
    }

    private static bool CheckCreatureDeaths(GameState state, List<GameEvent> events)
    {
        var toGraveyard = new List<int>();
        var toExile = new List<int>();
        foreach (var permanentId in state.Battlefield)
        {
            var card = state.GetCard(permanentId);
            if (!ShouldDieFromState(state, card))
            {
                continue;
            }

            if (card.ExileIfDiesThisTurn)
            {
                toExile.Add(permanentId);
            }
            else
            {
                toGraveyard.Add(permanentId);
            }
        }

        var changed = MoveAllToZone(state, toGraveyard, Zone.Graveyard, events);
        changed |= MoveAllToZone(state, toExile, Zone.Exile, events);
        return changed;
    }

    private static bool ShouldDieFromState(GameState state, CardInstance card)
    {
        if (CardFaceHelper.IsPlaneswalker(card)
            && card.Counters.GetValueOrDefault(CounterType.Loyalty, 0) <= 0)
        {
            return true;
        }

        if (!CardCharacteristicEvaluator.IsCreature(state, card))
        {
            return false;
        }

        var toughness = CardCharacteristicEvaluator.GetEffectiveToughness(state, card);
        if (toughness <= 0)
        {
            return true;
        }

        if (CardCharacteristicEvaluator.HasKeyword(state, card, "Indestructible"))
        {
            return false;
        }

        return card.HasDeathtouchDamage || (card.DamageMarked > 0 && card.DamageMarked >= toughness);
    }

    private static bool CheckLegendRule(GameState state, List<GameEvent> events)
    {
        var duplicates = state.Battlefield
            .Select(state.GetCard)
            .Where(CardFaceHelper.IsLegendary)
            .GroupBy(c => (c.ControllerId, Name: CardFaceHelper.GetName(c)), new LegendGroupComparer())
            .Where(g => g.Count() > 1)
            .SelectMany(g => g.Skip(1).Select(c => c.InstanceId))
            .ToList();

        return MoveAllToZone(state, duplicates, Zone.Graveyard, events);
    }

    private static bool ProcessPendingDieReturns(GameState state, List<GameEvent> events)
    {
        if (state.PendingDieReturnIds.Count == 0) return false;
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

    private sealed class LegendGroupComparer : IEqualityComparer<(int ControllerId, string Name)>
    {
        public bool Equals((int ControllerId, string Name) x, (int ControllerId, string Name) y) =>
            x.ControllerId == y.ControllerId && string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((int ControllerId, string Name) obj) =>
            HashCode.Combine(obj.ControllerId, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Name));
    }
}
