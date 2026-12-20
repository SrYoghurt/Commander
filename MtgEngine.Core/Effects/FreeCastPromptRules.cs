using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

public enum FreeCastDeclineDestination
{
    Hand = 0,
    BottomOfLibrary = 1,
    StayInExile = 2
}

/// <summary>
/// Prompts autoritativos (OptionChoice + TargetChoice) para efectos inmediatos de lanzar gratis
/// desde el exilio (Discover, Tibalt's Trickery, Hideaway) o poner en campo/mano (N'Yami-Class Mother Ship).
/// </summary>
internal static class FreeCastPromptRules
{
    public const string FreeCastOptionKey = "free_cast_exiled_prompt";
    public const string PermanentToBattlefieldOrHandKey = "permanent_to_battlefield_or_hand_prompt";

    public static void QueueFreeCastPrompt(
        GameState state, int controllerId, CardInstance card, string sourceName,
        FreeCastDeclineDestination onDecline, List<GameEvent> events)
    {
        var cardName = CardFaceHelper.GetName(card);
        var isLand = CardTypeHelper.IsLand(card.Definition);
        var acceptLabel = isLand
            ? $"Jugar {cardName} sin pagar su coste"
            : $"Lanzar {cardName} sin pagar su coste de maná";
        var declineLabel = onDecline switch
        {
            FreeCastDeclineDestination.Hand => $"Poner {cardName} en tu mano",
            FreeCastDeclineDestination.BottomOfLibrary => $"No lanzar (enviar {cardName} al fondo de la biblioteca)",
            _ => $"No jugar (dejar {cardName} en el exilio)"
        };
        var promptText = isLand
            ? $"¿Quieres jugar {cardName} ahora sin pagar su coste?"
            : $"¿Quieres lanzar {cardName} sin pagar su coste de maná?";

        OptionChoiceManager.Queue(
            state, controllerId, sourceName, promptText,
            [acceptLabel, declineLabel],
            new OptionChoiceContinuation(FreeCastOptionKey, controllerId, [card.InstanceId, (int)onDecline]),
            events);
    }

    public static void QueuePermanentToBattlefieldOrHandPrompt(
        GameState state, int controllerId, CardInstance topCard, string sourceName, List<GameEvent> events)
    {
        var cardName = CardFaceHelper.GetName(topCard);
        OptionChoiceManager.Queue(
            state, controllerId, sourceName,
            $"Carta superior revelada: {cardName}. ¿Ponerla en el campo de batalla o en tu mano?",
            [$"Poner {cardName} en el campo de batalla", $"Poner {cardName} en tu mano"],
            new OptionChoiceContinuation(PermanentToBattlefieldOrHandKey, controllerId, [topCard.InstanceId]),
            events);
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key == FreeCastOptionKey)
        {
            ResolveFreeCastOption(state, continuation, selectedOptionIndex, events);
            return true;
        }

        if (continuation.Key == PermanentToBattlefieldOrHandKey)
        {
            ResolvePermanentToBattlefieldOrHand(state, continuation, selectedOptionIndex, events);
            return true;
        }

        return false;
    }

    public static void ApplyDeclineById(GameState state, int cardId, int declineCode, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(cardId, out var card) || card.CurrentZone != Zone.Exile) return;
        ApplyDecline(state, card, (FreeCastDeclineDestination)declineCode, events);
    }

    public static void CastExiledCardFreeOnStack(
        GameState state, int controllerId, CardInstance card, IReadOnlyList<int> targetIds, List<GameEvent> events)
    {
        if (card.CurrentZone != Zone.Exile) return;
        var player = state.GetPlayer(controllerId);
        player.SpellsCastThisTurn++;
        if (!CardTypeHelper.IsCreature(card.Definition)) player.NoncreatureSpellsCastThisTurn++;
        if (CardTypeHelper.IsInstantOrSorcery(card.Definition))
        {
            player.InstantSorceryCastThisTurn++;
            player.MaxInstantSorceryManaValueThisTurn = Math.Max(
                player.MaxInstantSorceryManaValueThisTurn, (int)card.Definition.ManaValue);
        }
        if (CardTypeHelper.HasColor(card.Definition, "U") || CardTypeHelper.HasColor(card.Definition, "B"))
            player.CastBlueOrBlackSpellThisTurn = true;

        state.MoveCardZone(card.InstanceId, Zone.Stack);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Stack));

        var stackItem = new StackItem
        {
            StackItemId = state.AllocateStackItemId(),
            SourceInstanceId = card.InstanceId,
            ControllerId = controllerId,
            IsSpell = true,
            TargetIds = [.. targetIds],
            CastFromZone = Zone.Exile
        };
        state.Stack.Add(stackItem);
        events.Add(new SpellPutOnStackEvent(stackItem.StackItemId, card.InstanceId, controllerId, stackItem.TargetIds, Zone.Exile, NoManaSpent: true));
        StackManipulationRules.ConsumePendingSpellCopies(state, stackItem, events);
    }

    private static void ResolveFreeCastOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Args.Count < 2 || !state.Cards.TryGetValue(continuation.Args[0], out var card)
            || card.CurrentZone != Zone.Exile) return;

        var onDecline = (FreeCastDeclineDestination)continuation.Args[1];
        if (selectedOptionIndex != 0) { ApplyDecline(state, card, onDecline, events); return; }

        if (CardTypeHelper.IsLand(card.Definition))
        {
            PlayExiledLandFree(state, continuation.ControllerId, card, events);
            return;
        }

        if (state.SpellsCantBeCastThisTurn || StaticPermissionRules.IsRestrictedToOwnTurnCasting(state, continuation.ControllerId))
        {
            ApplyDecline(state, card, onDecline, events);
            return;
        }

        var targetKind = ResolveRequiredTargetKind(card.Definition);
        if (targetKind != TargetKind.None)
        {
            TargetChoiceManager.Queue(
                state, continuation.ControllerId, card.InstanceId,
                $"Lanzar gratis: {CardFaceHelper.GetName(card)}",
                $"Elige objetivo para lanzar {CardFaceHelper.GetName(card)} sin pagar su coste",
                targetKind, TargetChoiceEffectKind.CastFreeExiledSpell, (int)onDecline, isOptional: true, events);
            return;
        }

        CastExiledCardFreeOnStack(state, continuation.ControllerId, card, [], events);
    }

    private static void ResolvePermanentToBattlefieldOrHand(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Args.Count == 0 || !state.Cards.TryGetValue(continuation.Args[0], out var card)
            || card.CurrentZone != Zone.Library) return;

        var toBattlefield = selectedOptionIndex == 0 && !CardTypeHelper.IsInstantOrSorcery(card.Definition);
        var dest = toBattlefield ? Zone.Battlefield : Zone.Hand;
        state.MoveCardZone(card.InstanceId, dest);
        if (toBattlefield)
        {
            card.ControllerId = continuation.ControllerId;
            card.HasSummoningSickness = CardFaceHelper.IsCreature(card)
                && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
            PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, state: state);
        }
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Library, dest));
        if (toBattlefield)
            events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped));
    }

    private static void PlayExiledLandFree(GameState state, int controllerId, CardInstance card, List<GameEvent> events)
    {
        var player = state.GetPlayer(controllerId);
        state.MoveCardZone(card.InstanceId, Zone.Battlefield);
        card.ControllerId = controllerId;
        card.IsTapped = LandEntryRules.ShouldEnterTapped(state, player, card, payLifeToEnterUntapped: false);
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, state: state);
        events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), controllerId, card.IsTapped, PlayedAsLand: true));
        events.Add(new LandPlayedFromExileEvent(controllerId, card.InstanceId));
    }

    private static void ApplyDecline(GameState state, CardInstance card, FreeCastDeclineDestination onDecline, List<GameEvent> events)
    {
        if (onDecline == FreeCastDeclineDestination.Hand)
        {
            state.MoveCardZone(card.InstanceId, Zone.Hand);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Hand));
        }
        else if (onDecline == FreeCastDeclineDestination.BottomOfLibrary)
        {
            state.MoveCardToBottomOfLibrary(card.InstanceId);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Exile, Zone.Library));
        }
    }

    private static TargetKind ResolveRequiredTargetKind(CardDefinition def) =>
        SpellEffectRegistry.GetDefinition(def.Name)?.TargetKind
        ?? (AuraRules.IsAura(def) ? AuraRules.GetEnchantTargetKind(def) : TargetKind.None);
}
