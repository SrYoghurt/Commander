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
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        var player = state.Players.FirstOrDefault(p => p.PlayerId == targetId && !p.HasLost);
        if (player is not null)
        {
            var finalPlayerDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, targetId, amount, isCombatDamage: false, targetIsPlayer: true);
            ResourceEffectHandlers.ApplyDamageLifeLoss(player, finalPlayerDmg, events);
            events.Add(new DamageDealtEvent(item.SourceInstanceId, targetId, finalPlayerDmg, IsCombatDamage: false, IsCommanderDamage: false));
            return;
        }

        if (!state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield) return;
        var finalTargetDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, target.ControllerId, amount, isCombatDamage: false);
        if (finalTargetDmg <= 0) return;
        if (CardFaceHelper.IsPlaneswalker(target))
            target.Counters[CounterType.Loyalty] = Math.Max(0, target.Counters.GetValueOrDefault(CounterType.Loyalty, 0) - finalTargetDmg);
        if (CardCharacteristicEvaluator.IsCreature(state, target))
            target.DamageMarked += finalTargetDmg;
        events.Add(new DamageDealtEvent(item.SourceInstanceId, targetId, finalTargetDmg, IsCombatDamage: false, IsCommanderDamage: false));
    }

    public static void DamageAllCreatures(
        GameState state,
        int sourceId,
        int amount,
        List<GameEvent> events,
        bool exileIfDiesThisTurn = false)
    {
        var source = state.Cards.GetValueOrDefault(sourceId);
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var card = state.GetCard(permanentId);
            if (!CardCharacteristicEvaluator.IsCreature(state, card))
            {
                continue;
            }

            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, card.ControllerId, amount, isCombatDamage: false);
            card.DamageMarked += finalDmg;
            if (exileIfDiesThisTurn)
            {
                card.ExileIfDiesThisTurn = true;
            }

            events.Add(new DamageDealtEvent(sourceId, permanentId, finalDmg, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }

    public static void DestroyTarget(
        GameState state,
        StackItem item,
        bool createBeastToken,
        bool controllerSearchesBasicLand,
        int casterLifeLoss,
        List<GameEvent> events,
        bool basicLandEntersTapped = true,
        int targetControllerLifeGain = 0,
        bool casterLoseLifeEqualToTargetMv = false)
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
        var targetMv = (int)target.Definition.ManaValue;
        if (!CardCharacteristicEvaluator.HasKeyword(state, target, "Indestructible")
            && !BelloCastOptionRules.TryConsumeRegenerationShield(state, target, events))
        {
            state.MoveCardZone(target.InstanceId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Graveyard));
        }

        if (casterLoseLifeEqualToTargetMv && targetMv > 0)
        {
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), -targetMv, events);
        }

        if (targetControllerLifeGain > 0)
        {
            ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(targetController), targetControllerLifeGain, events);
        }

        if (createBeastToken)
        {
            ResourceEffectHandlers.CreateToken(state, targetController, "Beast", 3, 3, events, colors: ["G"]);
        }

        if (controllerSearchesBasicLand)
        {
            var srcName = state.Cards.TryGetValue(item.SourceInstanceId, out var src) ? src.Definition.Name : "Búsqueda de tierra básica";
            ResourceEffectHandlers.RampLands(state, targetController, toBattlefield: 1, toHand: 0, entersTapped: basicLandEntersTapped, null, events, srcName);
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
            ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(targetController), power, events);
        }

        if (controllerSearchesBasicLand)
        {
            var srcName = state.Cards.TryGetValue(item.SourceInstanceId, out var src) ? src.Definition.Name : "Path to Exile";
            ResourceEffectHandlers.RampLands(state, targetController, toBattlefield: 1, toHand: 0, entersTapped: true, null, events, srcName);
        }
    }

    public static int DestroyAllMatching(
        GameState state,
        Func<CardDefinition, bool> predicate,
        List<GameEvent> events) =>
        DestroyAllMatching(state, card => predicate(card.Definition), events);

    public static int DestroyAllMatching(
        GameState state,
        Func<CardInstance, bool> predicate,
        List<GameEvent> events)
    {
        var count = 0;
        foreach (var permanentId in state.Battlefield.ToArray())
        {
            var card = state.GetCard(permanentId);
            if (!predicate(card) || CardCharacteristicEvaluator.HasKeyword(state, card, "Indestructible")
                || BelloCastOptionRules.TryConsumeRegenerationShield(state, card, events))
            {
                continue;
            }

            state.MoveCardZone(permanentId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(permanentId, Zone.Battlefield, Zone.Graveyard));
            count++;
        }

        return count;
    }

    public static void CounterTargetSpell(
        GameState state,
        StackItem item,
        int treasureTokensForTargetController,
        List<GameEvent> events,
        bool onlyIfBlue = false,
        bool exileCounteredSpell = false)
    {
        if (item.TargetIds.Count == 0) return;
        var targetStackItem = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetStackItem is null) return;

        var targetCard = state.GetCard(targetStackItem.SourceInstanceId);
        if (onlyIfBlue && !IsBlueCard(targetCard.Definition))
        {
            return;
        }

        if (targetCard.Definition.OracleText.Contains("can't be countered", StringComparison.OrdinalIgnoreCase)
            || state.GetPlayer(targetStackItem.ControllerId).SpellsCannotBeCounteredThisTurn)
        {
            return;
        }

        state.Stack.Remove(targetStackItem);
        events.Add(new SpellCounteredEvent(targetStackItem.StackItemId, item.ControllerId));
        if (targetStackItem.IsSpell && !targetStackItem.IsCopy)
        {
            var destination = targetStackItem.GetZoneWhenLeavingStack(exileCounteredSpell ? Zone.Exile : Zone.Graveyard);
            state.MoveCardZone(targetStackItem.SourceInstanceId, destination);
            events.Add(new ZoneChangedEvent(targetStackItem.SourceInstanceId, Zone.Stack, destination));
        }

        for (var i = 0; i < treasureTokensForTargetController; i++)
        {
            ResourceEffectHandlers.CreateToken(state, targetStackItem.ControllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        }
    }

    public static bool IsBlueCard(CardDefinition definition) => CardTypeHelper.HasColor(definition, "U");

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
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(topCard);
        events.Add(new ZoneChangedEvent(topCard.InstanceId, Zone.Library, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(topCard.InstanceId, topCard.Definition.Name, topCard.ControllerId, topCard.IsTapped));
    }
}
