using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: habilidades de <c>Jace, the Mind Sculptor</c> (0, -1 y -12).
/// </summary>
internal static class JaceMindSculptorRules
{
    public static void ResolveZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 3, 0, events);
        var cardsToPutBack = Math.Min(2, state.GetPlayer(item.ControllerId).Hand.Count);
        if (cardsToPutBack == 0) return;

        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            $"Elige {cardsToPutBack} carta(s) de tu mano para ponerlas en la parte superior de tu biblioteca",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.PutOnTopOfLibrary,
            cardsToPutBack, cardsToPutBack, events);
    }

    public static void ResolveMinusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield)
            return;

        state.MoveCardZone(target.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Hand));
    }

    public static void ResolveMinusTwelve(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Players.FirstOrDefault(player => player.PlayerId == item.TargetIds[0]);
        if (target is null) return;

        foreach (var cardId in target.Library.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Library, Zone.Exile));
        }

        foreach (var cardId in target.Hand.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Library);
            events.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Library));
        }

        ResourceEffectHandlers.ShuffleList(target.Library);
    }
}
