using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Estrategias reutilizables de interacción (daño, destrucción, exilio, counterspells y barrer mesa).
/// </summary>
public static class InteractionEffectHandlers
{
    public static void DamageTarget(GameState state, StackItem item, int amount, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0)
        {
            return;
        }

        var targetId = item.TargetIds[0];
        var player = state.Players.FirstOrDefault(p => p.PlayerId == targetId && !p.HasLost);
        if (player is not null)
        {
            ResourceEffectHandlers.AdjustLife(player, -amount, events);
            events.Add(new DamageDealtEvent(item.SourceInstanceId, targetId, amount, IsCombatDamage: false, IsCommanderDamage: false));
            return;
        }

        if (!state.Cards.TryGetValue(targetId, out var creature) || creature.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        creature.DamageMarked += amount;
        events.Add(new DamageDealtEvent(item.SourceInstanceId, targetId, amount, IsCombatDamage: false, IsCommanderDamage: false));
    }

    public static void DamageAllCreatures(GameState state, int sourceId, int amount, List<GameEvent> events)
    {
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var card = state.GetCard(permanentId);
            if (!CardTypeHelper.IsCreature(card.Definition))
            {
                continue;
            }

            card.DamageMarked += amount;
            events.Add(new DamageDealtEvent(sourceId, permanentId, amount, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }

    public static void DestroyTarget(
        GameState state,
        StackItem item,
        bool createBeastToken,
        bool controllerSearchesBasicLand,
        int casterLifeLoss,
        List<GameEvent> events)
    {
        if (casterLifeLoss > 0)
        {
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), -casterLifeLoss, events);
        }

        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        var targetController = target.ControllerId;
        if (!CardCharacteristicEvaluator.HasKeyword(target, "Indestructible"))
        {
            state.MoveCardZone(target.InstanceId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Graveyard));
        }

        if (createBeastToken)
        {
            ResourceEffectHandlers.CreateToken(state, targetController, "Beast", 3, 3, events);
        }

        if (controllerSearchesBasicLand)
        {
            ResourceEffectHandlers.RampLands(state, targetController, toBattlefield: 1, toHand: 0, entersTapped: true, null, events);
        }
    }

    public static void ExileTarget(
        GameState state,
        StackItem item,
        bool gainLifeEqualToPower,
        bool controllerSearchesBasicLand,
        List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        var targetController = target.ControllerId;
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(target));

        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Exile));

        if (gainLifeEqualToPower && power > 0)
        {
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(targetController), power, events);
        }

        if (controllerSearchesBasicLand)
        {
            ResourceEffectHandlers.RampLands(state, targetController, toBattlefield: 1, toHand: 0, entersTapped: true, null, events);
        }
    }

    public static void DestroyAllMatching(
        GameState state,
        Func<CardDefinition, bool> predicate,
        List<GameEvent> events)
    {
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var card = state.GetCard(permanentId);
            if (!predicate(card.Definition) || CardCharacteristicEvaluator.HasKeyword(card, "Indestructible"))
            {
                continue;
            }

            state.MoveCardZone(permanentId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Graveyard));
        }
    }

    public static void CounterTargetSpell(
        GameState state,
        StackItem item,
        int treasureTokensForTargetController,
        List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0)
        {
            return;
        }

        var targetStackItem = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetStackItem is null)
        {
            return;
        }

        state.Stack.Remove(targetStackItem);
        if (targetStackItem.IsSpell)
        {
            state.MoveCardZone(targetStackItem.SourceInstanceId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(targetStackItem.SourceInstanceId, Zone.Stack, Zone.Graveyard));
        }

        for (var i = 0; i < treasureTokensForTargetController; i++)
        {
            ResourceEffectHandlers.CreateToken(state, targetStackItem.ControllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        }
    }

    public static void ChaosWarpTarget(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield)
        {
            return;
        }

        var owner = state.GetPlayer(target.OwnerId);
        state.MoveCardZone(target.InstanceId, Zone.Library);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Library));
        ResourceEffectHandlers.ShuffleList(owner.Library);

        if (owner.Library.Count == 0)
        {
            return;
        }

        var topCard = state.GetCard(owner.Library[^1]);
        if (CardTypeHelper.IsInstantOrSorcery(topCard.Definition))
        {
            return;
        }

        state.MoveCardZone(topCard.InstanceId, Zone.Battlefield);
        topCard.ControllerId = owner.PlayerId;
        events.Add(new ZoneChangedEvent(topCard.InstanceId, Zone.Library, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(topCard.InstanceId, topCard.Definition.Name, topCard.ControllerId, topCard.IsTapped));
    }
}
