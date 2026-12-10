using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: resoluciones de Commodore Guff. Referencia de comportamiento: script de Forge.
/// </summary>
internal static class PlaneswalkerBatchSixRules
{
    /// <summary>
    /// +1 de Guff. Aproximación: la ficha Mago 1/1 roja no tiene su habilidad de maná restringida a planeswalkers.
    /// </summary>
    public static void ResolveGuffPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Wizard", 1, 1, events, "Creature Token — Wizard", colors: ["R"]);

    public static void ResolveGuffMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var planeswalkers = state.Battlefield
            .Select(state.GetCard)
            .Count(card => card.ControllerId == item.ControllerId && CardFaceHelper.IsPlaneswalker(card));
        if (planeswalkers <= 0) return;

        ResourceEffectHandlers.DrawCards(state, item.ControllerId, planeswalkers, 0, events);
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var opponent in state.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
        {
            var damage = DamageReplacementCalculator.ComputeModifiedDamage(
                state, source, opponent.PlayerId, planeswalkers, isCombatDamage: false, targetIsPlayer: true);
            ResourceEffectHandlers.AdjustLife(opponent, -damage, events);
            events.Add(new DamageDealtEvent(item.SourceInstanceId, opponent.PlayerId, damage, IsCombatDamage: false, IsCommanderDamage: false));
        }
    }
}
