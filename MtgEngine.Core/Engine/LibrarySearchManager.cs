using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Gestiona búsquedas interactivas en biblioteca (tutores y ramp) respetando CR 701.19 y reglas de entrada de tierras.
/// </summary>
public sealed class LibrarySearchManager
{
    public static void QueueSearch(
        GameState state,
        int playerId,
        string sourceName,
        string promptText,
        LibrarySearchFilterKind filterKind,
        LibrarySearchDestination destination,
        int maxSelect,
        List<GameEvent> events,
        IReadOnlyList<string>? allowedSubtypes = null,
        int maxNumericValue = 0,
        bool requireDifferentNames = false,
        bool shuffleAfter = true,
        int postResolveLifeDelta = 0,
        int postResolveBonusBlackMana = 0,
        bool? allowFailToFind = null)
    {
        var player = state.GetPlayer(playerId);
        var eligible = LibrarySearchFilterEvaluator.GetEligibleCardIds(state, player, filterKind, allowedSubtypes, maxNumericValue);
        if (eligible.Count == 0 || maxSelect <= 0)
        {
            FinishEmptySearch(state, player, shuffleAfter, postResolveLifeDelta, postResolveBonusBlackMana, events);
            return;
        }

        // CR 701.19b: si busca cartas con una cualidad específica puede fallar en encontrar (MinSelect=0);
        // si busca "a card" sin restricción y hay cartas en biblioteca, debe elegir al menos 1.
        var canFail = allowFailToFind ?? (filterKind != LibrarySearchFilterKind.AnyCard);
        var effectiveMax = Math.Min(maxSelect, eligible.Count);
        var minSelect = canFail ? 0 : Math.Min(1, effectiveMax);

        var search = new PendingLibrarySearch(
            state.AllocateSearchId(),
            playerId,
            sourceName,
            promptText,
            filterKind,
            allowedSubtypes ?? [],
            maxNumericValue,
            minSelect,
            effectiveMax,
            destination,
            requireDifferentNames,
            shuffleAfter,
            postResolveLifeDelta,
            postResolveBonusBlackMana,
            eligible);

        state.PendingLibrarySearches.Add(search);
        events.Add(new LibrarySearchRequestedEvent(playerId, search.SearchId, sourceName, effectiveMax));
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
            if (card.CurrentZone != Zone.Library || card.OwnerId != action.PlayerId)
                return "La carta seleccionada ya no está en tu biblioteca.";

            if (pending.RequireDifferentNames && !seenNames.Add(card.Definition.Name))
                return "Debes elegir cartas con nombres diferentes.";

            if (action.PayLifeForShocklands && pending.Destination == LibrarySearchDestination.BattlefieldUntapped
                && LandEntryRules.IsShockland(card.Definition))
                shocklandCount++;
        }

        if (shocklandCount > 0 && state.GetPlayer(action.PlayerId).Life < shocklandCount * LandEntryRules.ShocklandLifeCost)
            return "Vida insuficiente para pagar 2 vidas por Shockland.";

        return null;
    }

    public static void Execute(GameState state, ResolveLibrarySearchAction action, List<GameEvent> events)
    {
        var pending = state.PendingLibrarySearches.First(s => s.SearchId == action.SearchId && s.PlayerId == action.PlayerId);
        state.PendingLibrarySearches.Remove(pending);

        var player = state.GetPlayer(action.PlayerId);
        var selected = action.SelectedCardIds ?? [];

        if (pending.Destination == LibrarySearchDestination.TopOfLibrary)
        {
            ResolveTopOfLibrary(state, player, pending, selected, events);
        }
        else
        {
            var enteredIds = MoveSelectedCards(state, player, pending, selected, action.PayLifeForShocklands, events);
            if (pending.ShuffleAfter) ResourceEffectHandlers.ShuffleList(player.Library);
            ApplyFabledPassageUntapIfEligible(state, player, pending, enteredIds, events);
        }

        ApplyPostResolveEffects(player, pending.PostResolveLifeDelta, pending.PostResolveBonusBlackMana, events);
        events.Add(new LibrarySearchResolvedEvent(player.PlayerId, pending.SearchId, selected.Count));
    }

    private static void FinishEmptySearch(
        GameState state, PlayerState player, bool shuffleAfter, int lifeDelta, int bonusBlackMana, List<GameEvent> events)
    {
        if (shuffleAfter) ResourceEffectHandlers.ShuffleList(player.Library);
        ApplyPostResolveEffects(player, lifeDelta, bonusBlackMana, events);
        _ = state;
    }

    private static void ResolveTopOfLibrary(
        GameState state, PlayerState player, PendingLibrarySearch pending, IReadOnlyList<int> selected, List<GameEvent> events)
    {
        foreach (var id in selected) player.Library.Remove(id);
        if (pending.ShuffleAfter) ResourceEffectHandlers.ShuffleList(player.Library);
        foreach (var id in selected) player.Library.Add(id);
        _ = state;
        _ = events;
    }

    private static List<int> MoveSelectedCards(
        GameState state,
        PlayerState player,
        PendingLibrarySearch pending,
        IReadOnlyList<int> selected,
        bool payLifeForShocklands,
        List<GameEvent> events)
    {
        var enteredBattlefield = new List<int>();
        for (var i = 0; i < selected.Count; i++)
        {
            var card = state.GetCard(selected[i]);
            var (dest, forceTapped) = ResolveTargetZone(pending.Destination, i);
            state.MoveCardZone(card.InstanceId, dest);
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
        _ => (Zone.Hand, false)
    };

    private static void EnterPermanentFromLibrary(
        GameState state,
        PlayerState player,
        CardInstance card,
        bool forceTapped,
        bool payLifeForShocklands,
        List<GameEvent> events)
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

    private static void ApplyPostResolveEffects(PlayerState player, int lifeDelta, int bonusBlackMana, List<GameEvent> events)
    {
        if (lifeDelta != 0) ResourceEffectHandlers.AdjustLife(player, lifeDelta, events);
        if (bonusBlackMana > 0)
        {
            player.ManaPool.Add(ManaColor.Black, bonusBlackMana);
            events.Add(new ManaAddedEvent(player.PlayerId, ManaColor.Black, bonusBlackMana));
        }
    }
}
