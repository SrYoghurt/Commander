using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona elecciones de cartas pendientes en zonas públicas (cementerio, mano, exilio o campo de batalla).
/// Si la elección es forzosa (hay que elegir todas las elegibles) se aplica de inmediato, sin prompt.
/// La continuación opcional se ejecuta tras la elección, incluso si no había cartas elegibles.
/// </summary>
public static class CardChoiceManager
{
    public static void Queue(
        GameState state, int chooserId, string sourceName, string promptText,
        Zone sourceZone, CardChoiceScope scope, CardChoiceFilter filter, CardChoiceOperation operation,
        int minSelect, int maxSelect, List<GameEvent> events, CardChoiceContinuation? then = null,
        PlayFromExilePermission? grantedExilePlayPermission = null)
    {
        EnsureOperationMatchesZone(operation, sourceZone);
        var eligible = CardChoiceFilterEvaluator.GetEligibleCardIds(state, chooserId, sourceZone, scope, filter);
        var effectiveMax = Math.Min(maxSelect, eligible.Count);
        if (effectiveMax <= 0)
        {
            CardChoiceContinuations.Run(then, state, sourceName, [], events);
            return;
        }

        var choice = new PendingCardChoice(
            state.AllocateChoiceId(), chooserId, sourceName, promptText, sourceZone, scope, filter, operation,
            Math.Clamp(minSelect, 0, effectiveMax), effectiveMax, eligible, then, grantedExilePlayPermission);

        if (choice.MinSelect == eligible.Count
            && !(choice.Operation == CardChoiceOperation.ReorderTopOfLibrary && eligible.Count > 1))
        {
            Apply(state, choice, eligible, events);
            CardChoiceContinuations.Run(then, state, sourceName, eligible, events);
            return;
        }

        state.PendingCardChoices.Add(choice);
    }

    public static void QueueScry(
        GameState state, int controllerId, string sourceName, int count, List<GameEvent> events, CardChoiceContinuation? then = null) =>
        QueueTopLibraryChoice(state, controllerId, sourceName, count, CardChoiceOperation.PutOnBottomOfLibrary,
            $"Scry {count}: elige cartas para enviar al fondo de la biblioteca (el resto queda arriba)", events, then);

    public static void QueueSurveil(
        GameState state, int controllerId, string sourceName, int count, List<GameEvent> events, CardChoiceContinuation? then = null) =>
        QueueTopLibraryChoice(state, controllerId, sourceName, count, CardChoiceOperation.PutIntoGraveyard,
            $"Surveil {count}: elige cartas para enviar al cementerio (el resto queda arriba)", events, then);

    private static void QueueTopLibraryChoice(
        GameState state, int controllerId, string sourceName, int count, CardChoiceOperation operation,
        string promptText, List<GameEvent> events, CardChoiceContinuation? then)
    {
        var lib = state.GetPlayer(controllerId).Library;
        var take = Math.Min(count, lib.Count);
        var topIds = Enumerable.Range(1, take).Select(offset => lib[^offset]).ToArray();
        Queue(state, controllerId, sourceName, promptText, Zone.Library, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true), operation, 0, take, events, then);
    }

    public static string? Validate(GameState state, ResolveCardChoiceAction action)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId);
        if (pending is null) return "No existe una elección de cartas pendiente para este jugador.";

        var selected = action.SelectedCardIds ?? [];
        if (selected.Count < pending.MinSelect || selected.Count > pending.MaxSelect)
            return $"Debes elegir entre {pending.MinSelect} y {pending.MaxSelect} carta(s).";

        var seenIds = new HashSet<int>();
        foreach (var cardId in selected)
        {
            if (!seenIds.Add(cardId) || !pending.EligibleCardInstanceIds.Contains(cardId))
                return "Selección inválida o duplicada para esta elección de cartas.";

            if (!state.Cards.TryGetValue(cardId, out var card) || card.CurrentZone != pending.SourceZone)
                return "La carta seleccionada ya no está en la zona de origen.";
        }

        return null;
    }

    public static void Execute(GameState state, ResolveCardChoiceAction action, List<GameEvent> events)
    {
        var pending = Find(state, action.ChoiceId, action.PlayerId)
            ?? throw new InvalidOperationException("Elección de cartas pendiente inexistente.");
        state.PendingCardChoices.Remove(pending);

        var selected = action.SelectedCardIds ?? [];
        Apply(state, pending, selected, events);
        CardChoiceContinuations.Run(pending.Then, state, pending.SourceName, selected, events);
    }

    private static PendingCardChoice? Find(GameState state, int choiceId, int playerId) =>
        state.PendingCardChoices.FirstOrDefault(c => c.ChoiceId == choiceId && c.PlayerId == playerId);

    private static void Apply(GameState state, PendingCardChoice choice, IReadOnlyList<int> selected, List<GameEvent> events)
    {
        if (choice.Operation == CardChoiceOperation.Sacrifice)
        {
            PermanentLifecycleHelper.SacrificePermanents(state, selected, events);
            return;
        }

        if (choice.Operation == CardChoiceOperation.ReorderTopOfLibrary)
        {
            ReorderTopOfLibrary(state, choice.PlayerId, selected);
            return;
        }

        foreach (var cardId in selected)
        {
            switch (choice.Operation)
            {
                case CardChoiceOperation.Destroy:
                    DestroyPermanent(state, cardId, events);
                    break;
                case CardChoiceOperation.ReturnToBattlefield:
                    MoveToBattlefield(state, cardId, choice.PlayerId, entersTapped: false, events);
                    break;
                case CardChoiceOperation.ReturnToBattlefieldTapped:
                    MoveToBattlefield(state, cardId, choice.PlayerId, entersTapped: true, events);
                    break;
                case CardChoiceOperation.PutOnBottomOfLibrary:
                    MoveToBottomOfLibrary(state, cardId, events);
                    break;
                case CardChoiceOperation.SelectOnly:
                    break;
                case CardChoiceOperation.GrantExilePlayPermission:
                    if (choice.GrantedExilePlayPermission is { } permission)
                        state.GetCard(cardId).ExilePlayPermission = permission;
                    break;
                default:
                    MoveCard(state, cardId, DestinationFor(choice.Operation), events);
                    break;
            }
        }
    }

    private static void DestroyPermanent(GameState state, int cardId, List<GameEvent> events)
    {
        var card = state.GetCard(cardId);
        if (CardCharacteristicEvaluator.HasKeyword(state, card, "Indestructible")) return;
        MoveCard(state, cardId, Zone.Graveyard, events);
    }

    private static void MoveToBattlefield(GameState state, int cardId, int controllerId, bool entersTapped, List<GameEvent> events)
    {
        var card = state.GetCard(cardId);
        if (card.CurrentZone == Zone.Graveyard)
        {
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, cardId, controllerId, entersTapped, events);
            return;
        }

        var fromZone = card.CurrentZone;
        state.MoveCardZone(cardId, Zone.Battlefield);
        card.ControllerId = controllerId;
        card.IsTapped = entersTapped;
        card.HasSummoningSickness = CardFaceHelper.IsCreature(card)
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, state: state);
        events.Add(new ZoneChangedEvent(cardId, fromZone, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(cardId, card.Definition.Name, controllerId, card.IsTapped));
    }

    private static void ReorderTopOfLibrary(GameState state, int playerId, IReadOnlyList<int> topToBottomOrder)
    {
        var library = state.GetPlayer(playerId).Library;
        foreach (var cardId in topToBottomOrder) library.Remove(cardId);
        for (var i = topToBottomOrder.Count - 1; i >= 0; i--) library.Add(topToBottomOrder[i]);
    }

    private static void MoveToBottomOfLibrary(GameState state, int cardId, List<GameEvent> events)
    {
        var fromZone = state.GetCard(cardId).CurrentZone;
        state.MoveCardToBottomOfLibrary(cardId);
        events.Add(new ZoneChangedEvent(cardId, fromZone, Zone.Library));
    }

    private static void MoveCard(GameState state, int cardId, Zone destination, List<GameEvent> events)
    {
        var fromZone = state.GetCard(cardId).CurrentZone;
        state.MoveCardZone(cardId, destination);
        events.Add(new ZoneChangedEvent(cardId, fromZone, destination));
    }

    private static Zone DestinationFor(CardChoiceOperation operation) => operation switch
    {
        CardChoiceOperation.ReturnToHand => Zone.Hand,
        CardChoiceOperation.Discard or CardChoiceOperation.PutIntoGraveyard => Zone.Graveyard,
        CardChoiceOperation.Exile => Zone.Exile,
        CardChoiceOperation.PutOnTopOfLibrary => Zone.Library,
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Operación sin zona de destino simple.")
    };

    private static void EnsureOperationMatchesZone(CardChoiceOperation operation, Zone sourceZone)
    {
        var isValid = operation switch
        {
            CardChoiceOperation.Sacrifice or CardChoiceOperation.Destroy => sourceZone == Zone.Battlefield,
            CardChoiceOperation.ReturnToBattlefield or CardChoiceOperation.ReturnToBattlefieldTapped => sourceZone is Zone.Graveyard or Zone.Hand or Zone.Exile,
            CardChoiceOperation.Discard or CardChoiceOperation.PutOnTopOfLibrary => sourceZone == Zone.Hand,
            CardChoiceOperation.PutOnBottomOfLibrary or CardChoiceOperation.PutIntoGraveyard => sourceZone is Zone.Hand or Zone.Library,
            CardChoiceOperation.GrantExilePlayPermission => sourceZone == Zone.Exile,
            CardChoiceOperation.ReorderTopOfLibrary => sourceZone == Zone.Library,
            _ => true
        };

        if (!isValid)
        {
            throw new ArgumentException($"La operación {operation} no es válida para la zona {sourceZone}.", nameof(operation));
        }
    }
}
