using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Estrategias reutilizables para hechizos Nivel 1–3 de los 4 mazos iniciales (ramp, robo, bounce, X-spells y wipes).
/// </summary>
public static class DeckSpellHandlers
{
    /// <summary>
    /// El jugador elige qué tierras sacrificar al resolver y, después, se abre la búsqueda de básicas.
    /// Si no controla tierras suficientes se sacrifican las que pueda y la búsqueda ocurre igual.
    /// </summary>
    public static void SacrificeLandsAndRamp(
        GameState state, int controllerId, int sacCount, int searchCount, bool entersTapped, List<GameEvent> events,
        string sourceName = "Búsqueda de tierras")
    {
        CardChoiceManager.Queue(
            state, controllerId, sourceName, $"Elige {sacCount} tierra(s) que controles para sacrificar",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.Sacrifice, sacCount, sacCount, events,
            CardChoiceContinuations.RampLandSearchFor(controllerId, searchCount, entersTapped));
    }

    public static void ReturnAllLandsFromGraveyard(GameState state, int controllerId, List<GameEvent> events)
    {
        foreach (var id in state.GetPlayer(controllerId).Graveyard.ToArray())
        {
            if (CardTypeHelper.IsLand(state.GetCard(id).Definition))
                PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, id, controllerId, entersTapped: true, events);
        }
    }

    public static void DiscardAndDraw(
        GameState state,
        int controllerId,
        int discardCount,
        int drawCount,
        int treasureCount,
        List<GameEvent> events)
    {
        var player = state.GetPlayer(controllerId);
        for (var i = 0; i < discardCount && player.Hand.Count > 0; i++)
        {
            var cardId = player.Hand[^1];
            state.MoveCardZone(cardId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Graveyard));
        }

        ResourceEffectHandlers.DrawCards(state, controllerId, drawCount, 0, events);
        for (var i = 0; i < treasureCount; i++)
        {
            ResourceEffectHandlers.CreateToken(state, controllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
        }
    }

    /// <summary>
    /// Roba, aplica vida y endereza tierras primero (no dependen de lo descartado) y luego el jugador elige qué descartar.
    /// Si debe descartar toda su mano, el descarte se aplica de inmediato sin prompt.
    /// </summary>
    public static void DrawThenDiscard(
        GameState state,
        int controllerId,
        int drawCount,
        int discardCount,
        int lifeGain,
        int untapLandCount,
        List<GameEvent> events,
        string sourceName = "Descarte")
    {
        var player = state.GetPlayer(controllerId);
        if (lifeGain != 0) ResourceEffectHandlers.AdjustLife(player, lifeGain, events);
        ResourceEffectHandlers.DrawCards(state, controllerId, drawCount, 0, events);
        UntapControlledLands(state, controllerId, untapLandCount, events);

        CardChoiceManager.Queue(
            state, controllerId, sourceName, $"Elige {discardCount} carta(s) de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, discardCount, discardCount, events);
    }

    public static void WindfallEffect(GameState state, int controllerId, List<GameEvent> events)
    {
        var maxDiscarded = 0;
        foreach (var player in state.Players.Where(p => !p.HasLost))
        {
            maxDiscarded = Math.Max(maxDiscarded, player.Hand.Count);
            foreach (var cardId in player.Hand.ToArray())
            {
                state.MoveCardZone(cardId, Zone.Graveyard);
                events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Graveyard));
            }
        }
        foreach (var player in state.Players.Where(p => !p.HasLost))
            ResourceEffectHandlers.DrawCards(state, player.PlayerId, maxDiscarded, 0, events);
    }

    public static void BounceTarget(GameState state, StackItem item, int untapLandCount, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
        {
            state.MoveCardZone(target.InstanceId, Zone.Hand);
            events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Hand));
        }
        UntapControlledLands(state, item.ControllerId, untapLandCount, events);
    }

    public static void CondemnTarget(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield) return;
        var toughness = Math.Max(0, CardCharacteristicEvaluator.GetEffectiveToughness(target));
        var controller = state.GetPlayer(target.ControllerId);
        state.MoveCardToBottomOfLibrary(target.InstanceId);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Library));
        if (toughness > 0) ResourceEffectHandlers.AdjustLife(controller, toughness, events);
    }

    public static void FatalPushEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield) return;
        var maxMv = state.GetPlayer(item.ControllerId).PermanentLeftBattlefieldThisTurn ? 4m : 2m;
        if (target.Definition.ManaValue <= maxMv)
        {
            InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
        }
    }

    public static void CullingRitualEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        var destroyed = InteractionEffectHandlers.DestroyAllMatching(state, c => !CardFaceHelper.IsLand(c) && c.Definition.ManaValue <= 2, events);
        if (destroyed > 0) ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Black, destroyed, events);
    }

    /// <summary>
    /// El controlador elige qué criatura suya vuelve a la mano y, justo después, se destruyen todas las criaturas.
    /// Sin criaturas propias, simplemente se destruyen todas.
    /// </summary>
    public static void TimeWipeEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        CardChoiceManager.Queue(
            state, item.ControllerId, "Time Wipe", "Elige una criatura que controles para devolverla a la mano de su dueño",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]),
            CardChoiceOperation.ReturnToHand, 1, 1, events,
            CardChoiceContinuations.DestroyAllCreaturesFor(item.ControllerId));
    }

    public static void WorldsoulsRageEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.XValue <= 0) return;
        InteractionEffectHandlers.DamageTarget(state, item, item.XValue, events);

        var player = state.GetPlayer(item.ControllerId);
        var moved = 0;
        foreach (var id in player.Hand.Concat(player.Graveyard).ToArray())
        {
            if (moved >= item.XValue) break;
            var card = state.GetCard(id);
            if (!CardTypeHelper.IsLand(card.Definition)) continue;
            var fromZone = card.CurrentZone;
            state.MoveCardZone(id, Zone.Battlefield);
            card.ControllerId = player.PlayerId;
            card.IsTapped = true;
            events.Add(new ZoneChangedEvent(id, fromZone, Zone.Battlefield));
            events.Add(new PermanentEnteredBattlefieldEvent(id, card.Definition.Name, player.PlayerId, true));
            moved++;
        }
    }

    public static void GrantUntilEndOfTurn(GameState state, StackItem item, string[] keywords, bool addPlusOneCounter, bool drawCard, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
        {
            foreach (var kw in keywords) target.UntilEndOfTurnKeywords.Add(kw);
            if (addPlusOneCounter) target.Counters[CounterType.PlusOnePlusOne] = target.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne, 0) + 1;
        }
        if (drawCard) ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 0, events);
    }

    public static void ExsanguinateEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.XValue <= 0) return;
        var totalDrained = 0;
        foreach (var opponent in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            ResourceEffectHandlers.AdjustLife(opponent, -item.XValue, events);
            totalDrained += item.XValue;
        }
        ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), totalDrained, events);
    }

    public static void ChandrasIgnitionEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var source) || source.CurrentZone != Zone.Battlefield) return;
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, source));
        if (power == 0) return;
        foreach (var id in state.Battlefield.ToArray())
        {
            var target = state.GetCard(id);
            if (id == source.InstanceId || !CardCharacteristicEvaluator.IsCreature(state, target)) continue;
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, target.ControllerId, power, isCombatDamage: false);
            target.DamageMarked += dmg;
            events.Add(new DamageDealtEvent(source.InstanceId, id, dmg, false, false));
        }
        TriggerHandlers.DamageEachOpponent(state, source.InstanceId, item.ControllerId, power, events);
    }

    public static void ReanimateCreature(GameState state, StackItem item, bool loseLifeEqualToMv, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var card = state.GetCard(item.TargetIds[0]);
        if (!PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, card.InstanceId, item.ControllerId, false, events)) return;
        if (loseLifeEqualToMv && card.Definition.ManaValue > 0)
            ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), -(int)card.Definition.ManaValue, events);
    }

    public static void UntapControlledLands(GameState state, int controllerId, int maxCount, List<GameEvent> events)
    {
        var untapped = 0;
        foreach (var id in state.Battlefield)
        {
            if (untapped >= maxCount) break;
            var card = state.GetCard(id);
            if (card.ControllerId == controllerId && card.IsTapped && CardFaceHelper.IsLand(card))
            {
                card.IsTapped = false;
                untapped++;
                events.Add(new PermanentTappedEvent(id, false));
            }
        }
    }
}
