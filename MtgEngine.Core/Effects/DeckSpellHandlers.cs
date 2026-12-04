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

    /// <summary>
    /// Roba y aplica vida primero, luego el jugador elige qué descartar y al final endereza tierras (orden Oracle).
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
        if (lifeGain != 0) ResourceEffectHandlers.AdjustLife(state, player, lifeGain, events);
        ResourceEffectHandlers.DrawCards(state, controllerId, drawCount, 0, events);
        var then = untapLandCount > 0 ? CardChoiceContinuations.UntapControlledLandsAfterFor(controllerId, untapLandCount) : null;

        CardChoiceManager.Queue(
            state, controllerId, sourceName, $"Elige {discardCount} carta(s) de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, discardCount, discardCount, events, then);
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

    public static void BounceTarget(GameState state, StackItem item, int untapLandCount, List<GameEvent> events, string sourceName = "Enderezar tierras")
    {
        if (item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
        {
            state.MoveCardZone(target.InstanceId, Zone.Hand);
            events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Hand));
        }
        UntapControlledLands(state, item.ControllerId, untapLandCount, events, sourceName);
    }

    public static void CondemnTarget(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target) || target.CurrentZone != Zone.Battlefield) return;
        var toughness = Math.Max(0, CardCharacteristicEvaluator.GetEffectiveToughness(target));
        var controller = state.GetPlayer(target.ControllerId);
        state.MoveCardToBottomOfLibrary(target.InstanceId);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Library));
        if (toughness > 0) ResourceEffectHandlers.AdjustLife(state, controller, toughness, events);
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

        CardChoiceManager.Queue(
            state, item.ControllerId, "Worldsoul's Rage",
            $"Elige hasta {item.XValue} tierra(s) de tu mano para ponerlas al campo giradas",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
            CardChoiceOperation.ReturnToBattlefieldTapped, 0, item.XValue, events,
            CardChoiceContinuations.WorldsoulsRageGraveyardLandsFor(item.ControllerId, item.XValue));
    }

    public static void GrantUntilEndOfTurn(GameState state, StackItem item, string[] keywords, bool addPlusOneCounter, bool drawCard, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
        {
            foreach (var kw in keywords) target.UntilEndOfTurnKeywords.Add(kw);
            if (addPlusOneCounter) PermanentLifecycleHelper.AddCounters(target, item.ControllerId, CounterType.PlusOnePlusOne, 1, events);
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
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), totalDrained, events);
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

    public static void UntapControlledLands(
        GameState state, int controllerId, int maxCount, List<GameEvent> events, string sourceName = "Enderezar tierras")
    {
        if (maxCount <= 0) return;
        var tapped = state.Battlefield
            .Where(id => state.GetCard(id).ControllerId == controllerId && state.GetCard(id).IsTapped && CardFaceHelper.IsLand(state.GetCard(id)))
            .ToArray();
        if (tapped.Length == 0) return;

        if (tapped.Length <= maxCount)
        {
            foreach (var id in tapped)
            {
                state.GetCard(id).IsTapped = false;
                events.Add(new PermanentTappedEvent(id, false));
            }
            return;
        }

        CardChoiceManager.Queue(
            state, controllerId, sourceName, $"Elige hasta {maxCount} tierra(s) girada(s) para enderezar",
            Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"], OnlyTapped: true),
            CardChoiceOperation.SelectOnly, 0, maxCount, events,
            CardChoiceContinuations.UntapChosenFor(controllerId));
    }

    public static void PlanetaryAnnihilationEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var player in state.Players.Where(p => !p.HasLost))
        {
            var landIds = state.Battlefield
                .Where(id => state.GetCard(id).ControllerId == player.PlayerId && CardFaceHelper.IsLand(state.GetCard(id)))
                .ToArray();
            if (landIds.Length <= 6) continue;
            CardChoiceManager.Queue(
                state, player.PlayerId, "Planetary Annihilation",
                "Elige 6 tierras que controles para conservar (sacrificarás el resto)",
                Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                CardChoiceOperation.SelectOnly, 6, 6, events,
                CardChoiceContinuations.SacrificeUnchosenLandsFor(player.PlayerId, landIds));
        }

        InteractionEffectHandlers.DamageAllCreatures(state, item.SourceInstanceId, 6, events);
    }

    public static void CyclonicRiftEffect(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.CastOption != Actions.CastOptionKind.Overload) { BounceTarget(state, item, 0, events); return; }
        foreach (var id in state.Battlefield.ToArray())
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId || CardFaceHelper.IsLand(c)) continue;
            state.MoveCardZone(id, Zone.Hand);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Hand));
        }
    }
}
