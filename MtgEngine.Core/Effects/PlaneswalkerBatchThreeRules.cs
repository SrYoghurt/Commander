using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: resoluciones de Elspeth Storm Slayer, Ugin the Spirit Dragon y Vraska Betrayal's Sting.
/// </summary>
internal static class PlaneswalkerBatchThreeRules
{
    /// <summary>
    /// +1 de Elspeth. Su efecto de reemplazo (duplicar fichas) se aplica aquí: siempre está en juego al activarse.
    /// </summary>
    public static void ResolveElspethPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        for (var created = 0; created < 2; created++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Soldier", 1, 1, events, "Creature Token — Soldier", colors: ["W"]);
    }

    /// <summary>
    /// 0 de Elspeth. Aproximación: el vuelo dura hasta el final del turno, no hasta tu próximo turno.
    /// </summary>
    public static void ResolveElspethZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (card.ControllerId != item.ControllerId || !CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            PermanentLifecycleHelper.AddCounters(card, item.ControllerId, CounterType.PlusOnePlusOne, 1, events);
            if (!card.UntilEndOfTurnKeywords.Contains("Flying")) card.UntilEndOfTurnKeywords.Add("Flying");
        }
    }

    public static void ResolveUginSpiritDragonMinusX(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (!card.Definition.Colors.Any() || card.Definition.ManaValue > item.XValue) continue;
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Exile));
        }
    }

    /// <summary>
    /// 0 de Vraska. Pendiente: proliferar.
    /// </summary>
    public static void ResolveVraskaZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 1, events);

    public static void ResolveVraskaMinusNine(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Players.FirstOrDefault(player => player.PlayerId == item.TargetIds[0]);
        if (target is null || target.PoisonCounters >= 9) return;
        target.PoisonCounters = 9;
    }
}
