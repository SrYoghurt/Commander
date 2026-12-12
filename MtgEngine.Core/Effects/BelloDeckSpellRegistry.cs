using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Hechizos nuevos y ampliados del mazo Bello (P-21):
/// Kindred Charge, Take Out the Trash (objetivo correcto + rummage con Raccoon) y Tibalt's Trickery completo.
/// </summary>
internal static class BelloDeckSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        // P-21: Kindred Charge — elige tipo de criatura, crea copias con Haste y las exilia al final del turno.
        map["Kindred Charge"] = new(TargetKind.None, string.Empty, ResolveKindredCharge);
    }

    public static void ResolveTakeOutTheTrash(GameState state, StackItem item, List<GameEvent> events)
    {
        InteractionEffectHandlers.DamageTarget(state, item, 3, events);
        var controlsRaccoon = state.Battlefield.Any(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == item.ControllerId
                && CardCharacteristicEvaluator.IsCreature(state, card)
                && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card)
                    .Any(sub => sub.Equals("Raccoon", StringComparison.OrdinalIgnoreCase));
        });
        if (!controlsRaccoon || state.GetPlayer(item.ControllerId).Hand.Count == 0) return;

        CardChoiceManager.Queue(
            state, item.ControllerId, "Take Out the Trash",
            "Controlas un Raccoon: puedes descartar 1 carta para robar 1 carta",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.Discard, 0, 1, events,
            CardChoiceContinuations.BelloDrawIfChosenFor(item.ControllerId));
    }

    public static void ResolveTibaltsTrickery(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var targetStackItem = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetStackItem is null) return;

        var targetControllerId = targetStackItem.ControllerId;
        var counteredName = CardFaceHelper.GetName(state.GetCard(targetStackItem.SourceInstanceId));
        var stackCountBefore = state.Stack.Count;
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        if (state.Stack.Count == stackCountBefore) return;

        var targetPlayer = state.GetPlayer(targetControllerId);
        var millCount = Random.Shared.Next(1, 4);
        PermanentLifecycleHelper.MillCards(state, targetControllerId, millCount, events);

        var exiledOther = new List<int>();
        int? castableId = null;
        while (targetPlayer.Library.Count > 0)
        {
            var topId = targetPlayer.Library[^1];
            var topCard = state.GetCard(topId);
            state.MoveCardZone(topId, Zone.Exile);
            events.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));

            var isDifferentNonland = !CardTypeHelper.IsLand(topCard.Definition)
                && !CardFaceHelper.GetName(topCard).Equals(counteredName, StringComparison.OrdinalIgnoreCase);
            if (isDifferentNonland)
            {
                castableId = topId;
                break;
            }
            exiledOther.Add(topId);
        }

        ResourceEffectHandlers.ShuffleList(exiledOther);
        foreach (var cardId in exiledOther)
        {
            state.MoveCardToBottomOfLibrary(cardId);
            events.Add(new ZoneChangedEvent(cardId, Zone.Exile, Zone.Library));
        }

        if (castableId is int foundId)
        {
            FreeCastPromptRules.QueueFreeCastPrompt(
                state, targetControllerId, state.GetCard(foundId), "Tibalt's Trickery",
                FreeCastDeclineDestination.BottomOfLibrary, events);
        }
    }

    private static void ResolveKindredCharge(GameState state, StackItem item, List<GameEvent> events)
    {
        var creatureTypes = state.Battlefield
            .Select(state.GetCard)
            .Where(card => card.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, card))
            .SelectMany(card => CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(sub => sub, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (creatureTypes.Length == 0) return;

        OptionChoiceManager.Queue(
            state, item.ControllerId, "Kindred Charge",
            "Elige un tipo de criatura para crear copias con Haste",
            creatureTypes,
            new OptionChoiceContinuation(BelloOptionChoiceRules.KindredCharge, item.ControllerId, [item.SourceInstanceId]),
            events);
    }
}
