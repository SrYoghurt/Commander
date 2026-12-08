using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona búsquedas interactivas en biblioteca (tutores y ramp) respetando CR 701.19,
/// reglas de entrada de tierras e intercepción de Opposition Agent.
/// </summary>
public sealed partial class LibrarySearchManager
{
    public static void QueueSearch(
        GameState state, int playerId, string sourceName, string promptText,
        LibrarySearchFilterKind filterKind, LibrarySearchDestination destination, int maxSelect,
        List<GameEvent> events, IReadOnlyList<string>? allowedSubtypes = null, int maxNumericValue = 0,
        bool requireDifferentNames = false, bool shuffleAfter = true,
        int postResolveLifeDelta = 0, int postResolveBonusBlackMana = 0, bool? allowFailToFind = null,
        bool revealSelected = false, PlayFromExilePermission? grantedExilePlayPermission = null,
        int? controlTransferPermanentId = null)
    {
        var libraryOwner = state.GetPlayer(playerId);
        var eligible = LibrarySearchFilterEvaluator.GetEligibleCardIds(state, libraryOwner, filterKind, allowedSubtypes, maxNumericValue);
        if (eligible.Count == 0 || maxSelect <= 0)
        {
            FinishEmptySearch(state, libraryOwner, shuffleAfter, postResolveLifeDelta, postResolveBonusBlackMana, events);
            if (controlTransferPermanentId is int sourceId)
                QueueControlTransfer(state, playerId, sourceId, sourceName, events);
            return;
        }

        var chooserId = FindOppositionAgentController(state, playerId, filterKind) ?? playerId;
        var isIntercepted = chooserId != playerId;
        var effectiveDest = isIntercepted ? LibrarySearchDestination.Exile : destination;
        var effectivePrompt = isIntercepted
            ? $"[Opposition Agent] Elige hasta {Math.Min(maxSelect, eligible.Count)} carta(s) de la biblioteca de {libraryOwner.Name} (se exilian)"
            : promptText;

        // CR 701.19b: si busca con cualidad específica puede fallar (MinSelect=0); "a card" sin restricción exige 1.
        var canFail = allowFailToFind ?? (filterKind != LibrarySearchFilterKind.AnyCard || isIntercepted);
        var effectiveMax = Math.Min(maxSelect, eligible.Count);
        var minSelect = canFail ? 0 : Math.Min(1, effectiveMax);

        var search = new PendingLibrarySearch(
            state.AllocateSearchId(), chooserId, sourceName, effectivePrompt, filterKind,
            allowedSubtypes ?? [], maxNumericValue, minSelect, effectiveMax, effectiveDest,
            requireDifferentNames, shuffleAfter, postResolveLifeDelta, postResolveBonusBlackMana,
            eligible, LibraryOwnerId: playerId, RevealSelected: revealSelected,
            GrantedExilePlayPermission: grantedExilePlayPermission,
            ControlTransferPermanentId: controlTransferPermanentId,
            ControlTransferChooserPlayerId: controlTransferPermanentId is null ? null : playerId);

        state.PendingLibrarySearches.Add(search);
        events.Add(new LibrarySearchRequestedEvent(chooserId, search.SearchId, sourceName, effectiveMax));
    }

    public static string? Validate(GameState state, ResolveLibrarySearchAction action)
    {
        var pending = state.PendingLibrarySearches.FirstOrDefault(
            s => s.SearchId == action.SearchId && s.PlayerId == action.PlayerId);
        if (pending is null) return "No existe una búsqueda en biblioteca pendiente para este jugador.";

        var selected = action.SelectedCardIds ?? [];
        if (selected.Count < pending.MinSelect || selected.Count > pending.MaxSelect)
            return $"Debes elegir entre {pending.MinSelect} y {pending.MaxSelect} carta(s).";

        var seenIds = new HashSet<int>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var shocklandCount = 0;

        foreach (var cardId in selected)
        {
            if (!seenIds.Add(cardId) || !pending.EligibleCardInstanceIds.Contains(cardId))
                return "Selección inválida o duplicada para esta búsqueda en biblioteca.";

            var card = state.GetCard(cardId);
            if (card.CurrentZone != Zone.Library || card.OwnerId != pending.EffectiveLibraryOwnerId)
                return "La carta seleccionada ya no está en la biblioteca objetivo.";

            if (pending.RequireDifferentNames && !seenNames.Add(card.Definition.Name))
                return "Debes elegir cartas con nombres diferentes.";

            if (action.PayLifeForShocklands && pending.Destination == LibrarySearchDestination.BattlefieldUntapped
                && LandEntryRules.IsShockland(card.Definition))
                shocklandCount++;
        }

        if (shocklandCount > 0 && state.GetPlayer(pending.EffectiveLibraryOwnerId).Life < shocklandCount * LandEntryRules.ShocklandLifeCost)
            return "Vida insuficiente para pagar 2 vidas por Shockland.";

        return null;
    }

    public static void Execute(GameState state, ResolveLibrarySearchAction action, List<GameEvent> events)
    {
        var pending = state.PendingLibrarySearches.First(s => s.SearchId == action.SearchId && s.PlayerId == action.PlayerId);
        state.PendingLibrarySearches.Remove(pending);

        var libraryOwner = state.GetPlayer(pending.EffectiveLibraryOwnerId);
        var selected = action.SelectedCardIds ?? [];

        if (pending.RevealSelected && selected.Count > 0)
            events.Add(new CardsRevealedEvent(action.PlayerId, selected,
                selected.Select(id => state.GetCard(id).Definition.Name).ToArray()));

        if (pending.Destination == LibrarySearchDestination.TopOfLibrary)
        {
            ResolveTopOfLibrary(libraryOwner, pending, selected);
        }
        else
        {
            var enteredIds = MoveSelectedCards(state, libraryOwner, pending, selected, action.PayLifeForShocklands, events);
            if (pending.ShuffleAfter) ResourceEffectHandlers.ShuffleList(libraryOwner.Library);
            ApplyFabledPassageUntapIfEligible(state, libraryOwner, pending, enteredIds, events);
            QueueRealmsUnchartedSplitIfNeeded(state, libraryOwner, pending, selected, events);
        }

        ApplyPostResolveEffects(state, libraryOwner, pending.PostResolveLifeDelta, pending.PostResolveBonusBlackMana, events);
        events.Add(new LibrarySearchResolvedEvent(action.PlayerId, pending.SearchId, selected.Count));
        if (pending.ControlTransferPermanentId is int sourceId)
            QueueControlTransfer(state, pending.ControlTransferChooserPlayerId ?? pending.EffectiveLibraryOwnerId,
                sourceId, pending.SourceName, events);
    }


    private static void FinishEmptySearch(
        GameState state, PlayerState player, bool shuffleAfter, int lifeDelta, int bonusBlackMana, List<GameEvent> events)
    {
        if (shuffleAfter) ResourceEffectHandlers.ShuffleList(player.Library);
        ApplyPostResolveEffects(state, player, lifeDelta, bonusBlackMana, events);
        events.Add(new LibrarySearchResolvedEvent(player.PlayerId, 0, 0));
    }

    private static void ResolveTopOfLibrary(PlayerState player, PendingLibrarySearch pending, IReadOnlyList<int> selected)
    {
        foreach (var id in selected) player.Library.Remove(id);
        if (pending.ShuffleAfter) ResourceEffectHandlers.ShuffleList(player.Library);
        foreach (var id in selected) player.Library.Add(id);
    }

    private static List<int> MoveSelectedCards(
        GameState state, PlayerState player, PendingLibrarySearch pending,
        IReadOnlyList<int> selected, bool payLifeForShocklands, List<GameEvent> events)
    {
        var enteredBattlefield = new List<int>();
        for (var i = 0; i < selected.Count; i++)
        {
            var card = state.GetCard(selected[i]);
            var (dest, forceTapped) = ResolveTargetZone(pending.Destination, i);
            state.MoveCardZone(card.InstanceId, dest);
            if (dest == Zone.Exile && pending.GrantedExilePlayPermission is { } grantedPermission)
                card.ExilePlayPermission = grantedPermission;
            else if (dest == Zone.Exile && pending.PlayerId != pending.LibraryOwnerId)
                card.ExilePlayPermission = new PlayFromExilePermission(pending.PlayerId, ExilePlayExpiry.Indefinite, state.TurnNumber, SpendManaAsAnyColor: true);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Library, dest));
            if (dest != Zone.Battlefield) continue;

            EnterPermanentFromLibrary(state, player, card, forceTapped, payLifeForShocklands, events);
            enteredBattlefield.Add(card.InstanceId);
        }

        return enteredBattlefield;
    }

    private static (Zone Destination, bool ForceTapped) ResolveTargetZone(LibrarySearchDestination destination, int index) => destination switch
    {
        LibrarySearchDestination.Hand => (Zone.Hand, false),
        LibrarySearchDestination.BattlefieldTapped => (Zone.Battlefield, true),
        LibrarySearchDestination.BattlefieldTappedThenUntapIfFourLands => (Zone.Battlefield, true),
        LibrarySearchDestination.BattlefieldUntapped => (Zone.Battlefield, false),
        LibrarySearchDestination.SplitBattlefieldTappedAndHand => index == 0 ? (Zone.Battlefield, true) : (Zone.Hand, false),
        LibrarySearchDestination.Graveyard => (Zone.Graveyard, false),
        LibrarySearchDestination.Exile => (Zone.Exile, false),
        _ => (Zone.Hand, false)
    };

    private static void EnterPermanentFromLibrary(
        GameState state, PlayerState player, CardInstance card,
        bool forceTapped, bool payLifeForShocklands, List<GameEvent> events)
    {
        card.ControllerId = player.PlayerId;
        var hasUntapOverride = LandEntryRules.HasUntapOverrideOnBattlefield(state, player.PlayerId);
        var isShock = !forceTapped && !hasUntapOverride && LandEntryRules.IsShockland(card.Definition);
        if (isShock && payLifeForShocklands)
            ResourceEffectHandlers.AdjustLife(player, -LandEntryRules.ShocklandLifeCost, events);

        card.IsTapped = forceTapped
            ? !hasUntapOverride
            : CardTypeHelper.IsLand(card.Definition) && LandEntryRules.ShouldEnterTapped(state, player, card, payLifeForShocklands);

        card.HasSummoningSickness = CardCharacteristicEvaluator.IsCreature(state, card)
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card);
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped));
    }

    private static void ApplyFabledPassageUntapIfEligible(
        GameState state, PlayerState player, PendingLibrarySearch pending, List<int> enteredIds, List<GameEvent> events)
    {
        if (pending.Destination != LibrarySearchDestination.BattlefieldTappedThenUntapIfFourLands || enteredIds.Count == 0)
            return;

        var totalControlledLands = state.Battlefield.Count(id =>
            state.GetCard(id).ControllerId == player.PlayerId && CardFaceHelper.IsLand(state.GetCard(id)));
        if (totalControlledLands < 4) return;

        foreach (var id in enteredIds)
        {
            var card = state.GetCard(id);
            if (!card.IsTapped) continue;
            card.IsTapped = false;
            events.Add(new PermanentTappedEvent(id, false));
        }
    }

    private static void QueueRealmsUnchartedSplitIfNeeded(
        GameState state, PlayerState libraryOwner, PendingLibrarySearch pending, IReadOnlyList<int> selected, List<GameEvent> events)
    {
        if (pending.Destination != LibrarySearchDestination.RealmsUnchartedSplit || selected.Count == 0) return;
        var opponent = state.Players.FirstOrDefault(p => p.PlayerId != libraryOwner.PlayerId && !p.HasLost);
        if (opponent is null) return;

        var gyCount = Math.Min(2, selected.Count);
        CardChoiceManager.Queue(
            state, opponent.PlayerId, pending.SourceName,
            $"Elige {gyCount} tierra(s) revelada(s) para enviar al cementerio (el resto queda en mano)",
            Zone.Hand, CardChoiceScope.AnyPlayer,
            new CardChoiceFilter(IncludeCardIds: [.. selected], OnlyIncludedIds: true),
            CardChoiceOperation.PutIntoGraveyard, gyCount, gyCount, events);
    }

    private static void ApplyPostResolveEffects(GameState state, PlayerState player, int lifeDelta, int bonusBlackMana, List<GameEvent> events)
    {
        if (lifeDelta != 0) ResourceEffectHandlers.AdjustLife(state, player, lifeDelta, events);
        if (bonusBlackMana <= 0) return;
        player.ManaPool.Add(ManaColor.Black, bonusBlackMana);
        events.Add(new ManaAddedEvent(player.PlayerId, ManaColor.Black, bonusBlackMana));
    }
}
