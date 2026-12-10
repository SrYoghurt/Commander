using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: resoluciones de Karn the Great Creator, Nicol Bolas Planeswalker, The Theorist Jace Beleren,
/// Jace Multiverse Architect y Jace Reality Sculptor. Referencia de comportamiento: scripts de Forge.
/// </summary>
internal static class PlaneswalkerBatchFiveRules
{
    /// <summary>
    /// +1 de Karn. Aproximación: el objetivo es obligatorio (la carta dice "hasta un") y no se excluyen artefactos criatura al elegirlo.
    /// </summary>
    public static void ResolveKarnPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var artifact)
            || artifact.CurrentZone != Zone.Battlefield || CardCharacteristicEvaluator.IsCreature(state, artifact))
            return;

        var manaValue = (int)artifact.Definition.ManaValue;
        artifact.AnimationEffect = new PermanentAnimationEffect(
            manaValue, manaValue, [], [], ExpiresAtEndOfTurn: false, ExpiresAtControllerTurnStartPlayerId: item.ControllerId);
    }

    /// <summary>
    /// -2 de Karn. Solo cubre artefactos propios en el exilio (no "fuera de la partida").
    /// </summary>
    public static void ResolveKarnMinusTwo(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        var player = state.GetPlayer(item.ControllerId);
        var artifactIds = player.Exile
            .Where(id => state.GetCard(id).Definition.Types.Any(type => type.Equals("Artifact", StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (artifactIds.Length == 0) return;

        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige un artefacto tuyo en el exilio para ponerlo en tu mano",
            Zone.Exile, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: artifactIds, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToHand, 0, 1, events);
    }

    public static void ResolveGainControlOfTarget(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield || target.ControllerId == item.ControllerId)
            return;

        var oldControllerId = target.ControllerId;
        target.ControllerId = item.ControllerId;
        target.HasSummoningSickness = CardFaceHelper.IsCreature(target)
            && !CardCharacteristicEvaluator.HasKeyword(state, target, "Haste");
        events.Add(new PermanentControlChangedEvent(target.InstanceId, oldControllerId, item.ControllerId));
    }

    public static void ResolveTheoristPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Illusion", 1, 1, events, "Creature Token — Illusion", colors: ["U"]);

    public static void ResolveTheoristMinusSix(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 3, 0, events);
        var counters = state.GetPlayer(item.ControllerId).Hand.Count;
        if (counters <= 0) return;

        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (card.ControllerId != item.ControllerId || !CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            PermanentLifecycleHelper.AddCounters(card, item.ControllerId, CounterType.PlusOnePlusOne, counters, events);
        }
    }

    public static void ResolveJaceArchitectPlusOne(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        var source = state.GetCard(item.SourceInstanceId);
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
        if (state.GetPlayer(item.ControllerId).Hand.Count == 0) return;

        CardChoiceManager.Queue(state, item.ControllerId, source.Definition.Name,
            "Elige una carta de tu mano para ponerla en el fondo de tu biblioteca",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.PutOnBottomOfLibrary,
            1, 1, events);
    }

    public static void ResolveJaceArchitectMinusThree(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield)
            return;

        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Exile));

        var player = state.GetPlayer(item.ControllerId);
        var revealed = new List<int>();
        int? foundId = null;
        while (player.Library.Count > 0)
        {
            var topId = player.Library[^1];
            player.Library.RemoveAt(player.Library.Count - 1);
            var definition = state.GetCard(topId).Definition;
            var isCreatureOrPlaneswalker = CardTypeHelper.IsCreature(definition)
                || definition.Types.Any(type => type.Equals("Planeswalker", StringComparison.OrdinalIgnoreCase));
            if (isCreatureOrPlaneswalker)
            {
                foundId = topId;
                break;
            }

            revealed.Add(topId);
        }

        ResourceEffectHandlers.ShuffleList(revealed);
        foreach (var cardId in revealed) player.Library.Insert(0, cardId);
        if (foundId is not int found) return;

        var foundCard = state.GetCard(found);
        player.Library.Add(found);
        state.MoveCardZone(found, Zone.Battlefield);
        foundCard.ControllerId = item.ControllerId;
        foundCard.HasSummoningSickness = CardFaceHelper.IsCreature(foundCard)
            && !CardCharacteristicEvaluator.HasKeyword(state, foundCard, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(foundCard);
        events.Add(new ZoneChangedEvent(found, Zone.Library, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(found, foundCard.Definition.Name, foundCard.ControllerId, foundCard.IsTapped));
    }

    public static string? ValidateJaceRealitySculptorZero(GameState state, CardInstance source)
    {
        var loyalty = state.Battlefield
            .Select(state.GetCard)
            .Where(card => card.ControllerId == source.ControllerId
                && card.Definition.Subtypes.Any(subtype => subtype.Equals("Jace", StringComparison.OrdinalIgnoreCase)))
            .Sum(card => card.Counters.GetValueOrDefault(CounterType.Loyalty));
        return loyalty >= 25 ? null : "Necesitas 25 o más contadores de lealtad entre los Jaces que controlas.";
    }

    public static void ResolveJaceRealitySculptorZero(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        foreach (var opponent in state.Players.Where(player => player.PlayerId != item.ControllerId && !player.HasLost))
        {
            foreach (var cardId in opponent.Library.Skip(1).ToArray())
            {
                state.MoveCardZone(cardId, Zone.Exile);
                events.Add(new ZoneChangedEvent(cardId, Zone.Library, Zone.Exile));
            }
        }
    }
}
