using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: habilidades de <c>Ajani Unrelenting</c>. El Cadet del disparador "cuando activas una habilidad de lealtad"
/// se crea antes del efecto, igual que si el disparador se resolviera primero.
/// </summary>
internal static class AjaniUnrelentingRules
{
    public static void ResolvePlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        CreateCadet(state, item.ControllerId, events);
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (card.ControllerId != item.ControllerId || !CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            card.UntilEndOfTurnPowerBonus += 1;
            if (!card.UntilEndOfTurnKeywords.Contains("Haste")) card.UntilEndOfTurnKeywords.Add("Haste");
        }
    }

    public static void ResolveMinusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        CreateCadet(state, item.ControllerId, events);
        var player = state.GetPlayer(item.ControllerId);
        foreach (var cardId in player.Hand.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Graveyard));
        }

        var creatures = state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, card);
        });
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, creatures, 0, events);
    }

    public static void ResolveMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        CreateCadet(state, item.ControllerId, events);
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (!CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            if (card.IsToken && card.ControllerId == item.ControllerId) continue;
            var damage = DamageReplacementCalculator.ComputeModifiedDamage(state, source, card.ControllerId, 4, isCombatDamage: false);
            card.DamageMarked += damage;
            events.Add(new DamageDealtEvent(item.SourceInstanceId, id, damage, false, false));
        }
    }

    private static void CreateCadet(GameState state, int controllerId, List<GameEvent> events) =>
        ResourceEffectHandlers.CreateToken(state, controllerId, "Cadet", 2, 2, events, "Creature Token — Wizard Soldier");
}
