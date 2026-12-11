using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: resoluciones de Dack Fayden, Teferi Temporal Archmage, The Eternal Wanderer, Will Kenrith y -10 de Ugin the Spirit Dragon.
/// </summary>
internal static class PlaneswalkerBatchFourRules
{
    public static void ResolveDackPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var targetId = item.TargetIds[0];
        if (state.Players.All(player => player.PlayerId != targetId)) return;

        var source = state.GetCard(item.SourceInstanceId);
        ResourceEffectHandlers.DrawCards(state, targetId, 2, 0, events);
        var cardsToDiscard = Math.Min(2, state.GetPlayer(targetId).Hand.Count);
        if (cardsToDiscard == 0) return;

        CardChoiceManager.Queue(state, targetId, source.Definition.Name,
            $"Elige {cardsToDiscard} carta(s) de tu mano para descartar",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard,
            cardsToDiscard, cardsToDiscard, events);
    }

    public static void ResolveGainControlOfTarget(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield || target.ControllerId == item.ControllerId)
            return;

        var oldControllerId = target.ControllerId;
        target.ControllerId = item.ControllerId;
        target.HasSummoningSickness = CardCharacteristicEvaluator.IsCreature(state, target)
            && !CardCharacteristicEvaluator.HasKeyword(state, target, "Haste");
        events.Add(new PermanentControlChangedEvent(target.InstanceId, oldControllerId, item.ControllerId));
    }

    /// <summary>
    /// +1 de Teferi. Las dos cartas pasan a la mano y el jugador elige cuál va al fondo de la biblioteca.
    /// </summary>
    public static void ResolveTeferiPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        var library = state.GetPlayer(item.ControllerId).Library;
        if (library.Count == 0) return;

        var lookedAt = Enumerable.Range(1, Math.Min(2, library.Count)).Select(offset => library[^offset]).ToArray();
        foreach (var cardId in lookedAt)
        {
            state.MoveCardZone(cardId, Zone.Hand);
            events.Add(new ZoneChangedEvent(cardId, Zone.Library, Zone.Hand));
        }

        if (lookedAt.Length < 2) return;
        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige la carta que va al fondo de tu biblioteca; la otra queda en tu mano",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: lookedAt, OnlyIncludedIds: true),
            CardChoiceOperation.PutOnBottomOfLibrary, 1, 1, events);
    }

    public static void ResolveEternalWandererZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Samurai", 2, 2, events,
            "Creature Token — Samurai", keywords: ["Double strike"], colors: ["W"]);

    /// <summary>
    /// -2 de Will Kenrith. Pendiente: la reducción de coste de {2} hasta tu próximo turno.
    /// </summary>
    public static void ResolveWillMinusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || state.Players.All(player => player.PlayerId != item.TargetIds[0])) return;
        ResourceEffectHandlers.DrawCards(state, item.TargetIds[0], 2, 0, events);
    }

    public static void ResolveUginSpiritDragonMinusTen(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        var player = state.GetPlayer(item.ControllerId);
        ResourceEffectHandlers.AdjustLife(state, player, 7, events);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 7, 0, events);

        var permanentCardIds = player.Hand
            .Where(id => !CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition))
            .ToArray();
        if (permanentCardIds.Length == 0) return;

        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige hasta 7 cartas de permanente de tu mano para ponerlas en el campo de batalla",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: permanentCardIds, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToBattlefield, 0, 7, events);
    }
}
