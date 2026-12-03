using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Views;

/// <summary>
/// Proyector puro (CQS) de <see cref="GameState"/> a <see cref="PlayerViewState"/> filtrando información oculta.
/// </summary>
public static class PlayerViewStateBuilder
{
    public static IReadOnlyList<GameEvent> FilterEventsForViewer(IReadOnlyList<GameEvent> events, int viewerPlayerId)
    {
        var hiddenCardIds = events
            .OfType<CardDrawnEvent>()
            .Where(d => d.PlayerId != viewerPlayerId)
            .Select(d => d.CardInstanceId)
            .ToHashSet();
        var opponentResolvedSearch = events.OfType<LibrarySearchResolvedEvent>().Any(s => s.PlayerId != viewerPlayerId);

        return events.Select(e => e switch
            {
                CardDrawnEvent drawn when drawn.PlayerId != viewerPlayerId => new CardDrawnEvent(drawn.PlayerId, -1),
                ZoneChangedEvent zc when hiddenCardIds.Contains(zc.CardInstanceId) => new ZoneChangedEvent(-1, zc.FromZone, zc.ToZone),
                ZoneChangedEvent { FromZone: Zone.Library, ToZone: Zone.Hand } when opponentResolvedSearch => new ZoneChangedEvent(-1, Zone.Library, Zone.Hand),
                _ => e
            })
            .ToArray();
    }

    public static PlayerViewState Build(GameState state, int viewerPlayerId, int undoCount = 0)
    {
        ArgumentNullException.ThrowIfNull(state);
        var viewer = state.GetPlayer(viewerPlayerId);
        var layerCtx = BattlefieldLayerContext.Create(state);

        return new PlayerViewState
        {
            ViewerPlayerId = viewerPlayerId,
            IsInMulliganPhase = state.IsInMulliganPhase,
            ViewerMulligansTaken = viewer.MulligansTaken,
            ViewerHasKeptOpeningHand = viewer.HasKeptOpeningHand,
            ViewerRequiredBottomCount = state.IsInMulliganPhase ? MulliganManager.GetRequiredBottomCount(viewer) : 0,
            TurnNumber = state.TurnNumber,
            ActivePlayerId = state.Players[state.ActivePlayerIndex].PlayerId,
            PriorityPlayerId = state.Players[state.PriorityPlayerIndex].PlayerId,
            CurrentPhase = state.CurrentPhase,
            CurrentStep = state.CurrentStep,
            ViewerHand = viewer.Hand.Select(id => BuildCardView(state, state.GetCard(id), layerCtx)).ToArray(),
            ViewerManaPool = BuildManaPoolView(viewer),
            Players = state.Players.Select(p => BuildPublicPlayer(state, p, layerCtx)).ToArray(),
            Battlefield = state.Battlefield.Select(id => BuildCardView(state, state.GetCard(id), layerCtx)).ToArray(),
            Stack = state.Stack.Select(item => StackItemViewBuilder.Build(state, item)).ToArray(),
            AttackerToDefender = new Dictionary<int, int>(state.Combat.AttackerToDefender),
            BlockerToAttacker = new Dictionary<int, int>(state.Combat.BlockerToAttacker),
            AttackersDeclared = state.Combat.AttackersDeclared,
            PendingCommanderReplacements = state.PendingCommanderReplacements
                .Where(p => p.PlayerId == viewerPlayerId)
                .ToArray(),
            PendingLibrarySearch = BuildPendingLibrarySearch(state, viewerPlayerId, layerCtx),
            WaitingForLibrarySearchPlayerName = state.PendingLibrarySearches.Count > 0
                ? state.GetPlayer(state.PendingLibrarySearches[0].PlayerId).Name
                : null,
            PendingCardChoice = BuildPendingCardChoice(state, viewerPlayerId, layerCtx),
            WaitingForCardChoicePlayerName = state.PendingCardChoices.Count > 0
                ? state.GetPlayer(state.PendingCardChoices[0].PlayerId).Name
                : null,
            ViewerTopLibraryCard = viewer.Library.Count > 0 && StaticPermissionRules.CanLookAtTopOfLibrary(state, viewerPlayerId)
                ? BuildCardView(state, state.GetCard(viewer.Library[^1]), layerCtx)
                : null,
            UndoCount = undoCount
        };
    }

    private static PendingLibrarySearchView? BuildPendingLibrarySearch(
        GameState state, int viewerPlayerId, BattlefieldLayerContext layerCtx)
    {
        var pending = state.PendingLibrarySearches.FirstOrDefault(s => s.PlayerId == viewerPlayerId);
        if (pending is null) return null;

        // Ordenar alfabéticamente para NO filtrar el orden real de la biblioteca antes de barajar.
        var options = pending.EligibleCardInstanceIds
            .Where(id => state.Cards.TryGetValue(id, out var c) && c.CurrentZone == Zone.Library)
            .Select(id => BuildCardView(state, state.GetCard(id), layerCtx))
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new PendingLibrarySearchView(
            pending.SearchId,
            pending.SourceName,
            pending.PromptText,
            pending.MinSelect,
            pending.MaxSelect,
            pending.Destination == LibrarySearchDestination.BattlefieldUntapped,
            pending.RequireDifferentNames,
            options,
            pending.Destination == LibrarySearchDestination.SplitBattlefieldTappedAndHand);
    }

    private static PendingCardChoiceView? BuildPendingCardChoice(
        GameState state, int viewerPlayerId, BattlefieldLayerContext layerCtx)
    {
        var pending = state.PendingCardChoices.FirstOrDefault(c => c.PlayerId == viewerPlayerId);
        if (pending is null) return null;

        var options = pending.EligibleCardInstanceIds
            .Where(id => state.Cards.TryGetValue(id, out var c) && c.CurrentZone == pending.SourceZone)
            .Select(id => BuildCardView(state, state.GetCard(id), layerCtx))
            .ToArray();

        return new PendingCardChoiceView(
            pending.ChoiceId,
            pending.SourceName,
            pending.PromptText,
            GetZoneLabel(pending.SourceZone),
            pending.MinSelect,
            pending.MaxSelect,
            options);
    }

    private static string GetZoneLabel(Zone zone) => zone switch
    {
        Zone.Graveyard => "Cementerio",
        Zone.Hand => "Mano",
        Zone.Exile => "Exilio",
        Zone.Battlefield => "Campo de batalla",
        _ => zone.ToString()
    };

    private static PlayerPublicView BuildPublicPlayer(GameState state, PlayerState player, BattlefieldLayerContext layerCtx) => new()
    {
        PlayerId = player.PlayerId,
        Name = player.Name,
        Life = player.Life,
        HasLost = player.HasLost,
        HandCount = player.Hand.Count,
        LibraryCount = player.Library.Count,
        PoisonCounters = player.PoisonCounters,
        LandsPlayedThisTurn = player.LandsPlayedThisTurn,
        MaxLandsPerTurn = LandEntryRules.GetEffectiveMaxLandsPerTurn(state, player),
        AutoPassTurn = player.AutoPassTurn,
        MulligansTaken = player.MulligansTaken,
        HasKeptOpeningHand = player.HasKeptOpeningHand,
        Graveyard = player.Graveyard.Select(id => BuildCardView(state, state.GetCard(id), layerCtx)).ToArray(),
        Exile = player.Exile.Select(id => BuildCardView(state, state.GetCard(id), layerCtx)).ToArray(),
        CommandZone = player.CommandZone.Select(id => BuildCardView(state, state.GetCard(id), layerCtx)).ToArray(),
        CommanderIds = [.. player.CommanderIds],
        CommanderCastCount = new Dictionary<int, int>(player.CommanderCastCount),
        CommanderDamageReceived = new Dictionary<int, int>(player.CommanderDamageReceived)
    };

    private static ManaPoolView BuildManaPoolView(PlayerState viewer) => new(
        viewer.ManaPool.White,
        viewer.ManaPool.Blue,
        viewer.ManaPool.Black,
        viewer.ManaPool.Red,
        viewer.ManaPool.Green,
        viewer.ManaPool.Colorless,
        viewer.ManaPool.Total);

    private static CardView BuildCardView(GameState state, CardInstance card, BattlefieldLayerContext layerCtx)
    {
        var controller = state.GetPlayer(card.ControllerId);
        var owner = state.GetPlayer(card.OwnerId);
        var manaCostText = card.IsTransformed && card.Definition.BackFace is { } bfCost ? bfCost.ManaCost : card.Definition.ManaCost;
        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var canCastZone = card.CurrentZone == Zone.Hand || (card.CurrentZone == Zone.Command && card.IsCommander);
        var autoTapPlan = canCastZone && !CardFaceHelper.IsLand(card)
            ? AutoTapSolver.SolveForSpell(state, owner, card, card.CurrentZone)
            : AutoTapPlan.CannotAfford;
        var chars = LayerEvaluator.Evaluate(state, card, layerCtx);

        return new()
        {
            InstanceId = card.InstanceId,
            Name = CardFaceHelper.GetName(card),
            ManaCost = manaCostText,
            TypeLine = chars.TypeLine,
            OracleText = CardFaceHelper.GetOracleText(card),
            ImagePath = CardFaceHelper.GetImagePath(card),
            OwnerId = card.OwnerId,
            ControllerId = card.ControllerId,
            CurrentZone = card.CurrentZone,
            IsCommander = card.IsCommander,
            IsToken = card.IsToken,
            IsTapped = card.IsTapped,
            HasSummoningSickness = card.HasSummoningSickness,
            DamageMarked = card.DamageMarked,
            EffectivePower = chars.Power,
            EffectiveToughness = chars.Toughness,
            Counters = new Dictionary<CounterType, int>(card.Counters),
            Keywords = chars.Keywords,
            AttachedToId = card.AttachedToId,
            AvailableTapManaColors = ManaProductionRules.GetAvailableTapColors(state, card),
            AvailableAbilities = BuildBattlefieldAbilities(state, controller, card),
            AvailableHandAbilities = BuildHandAbilities(state, owner, card),
            RequiredTargetKind = spellDef?.TargetKind ?? TargetKind.None,
            RequiredAdditionalCost = spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None,
            XCount = ManaCostParser.Parse(manaCostText).XCount,
            MaxAffordableX = canCastZone ? SpellCostCalculator.GetMaxAffordableX(state, owner, card, card.CurrentZone) : 0,
            CanAffordWithAutoTap = autoTapPlan.CanAfford,
            AutoTapPreviewIds = autoTapPlan.Taps.Select(t => t.PermanentId).ToArray(),
            AvailableModes = BuildSpellModes(spellDef),
            HasOptionalPayLifeOnEnter = LandEntryRules.IsShockland(card.Definition),
            IsTransformed = card.IsTransformed,
            CanPlayBackFaceAsLand = CardFaceHelper.CanPlayBackFaceAsLand(card.Definition),
            BackFace = BuildBackFaceView(card.Definition.BackFace)
        };
    }

    private static ActivatedAbilityView[] BuildBattlefieldAbilities(GameState state, PlayerState controller, CardInstance card) =>
        card.CurrentZone != Zone.Battlefield ? [] : ActivatedAbilityRegistry.GetAbilities(card)
            .Select(a => new ActivatedAbilityView(
                a.Index, a.Label, a.TargetKind, a.RequiresManaColorChoice,
                AbilityValidator.CanActivateCosts(state, controller, card, a),
                a.DiscardFromHandCount, a.DiscardLandOnly, a.SacrificeControlledType, a.SacrificeCannotBeSelf))
            .ToArray();

    private static ActivatedAbilityView[] BuildHandAbilities(GameState state, PlayerState owner, CardInstance card) =>
        card.CurrentZone != Zone.Hand ? [] : HandAbilityRegistry.GetAbilities(card.Definition)
            .Select(a => new ActivatedAbilityView(
                a.Index, a.Label, a.TargetKind, a.RequiresManaColorChoice,
                AbilityValidator.CanActivateHandCosts(state, owner, card, a)))
            .ToArray();

    private static SpellModeView[] BuildSpellModes(SpellEffectDefinition? spellDef) =>
        spellDef?.Modes is not { Count: > 0 } modes
            ? []
            : modes.Select((m, index) => new SpellModeView(index, m.Label, m.TargetKind)).ToArray();

    private static CardFaceView? BuildBackFaceView(CardFaceDefinition? back) =>
        back is null ? null : new CardFaceView(
            back.Name,
            back.ManaCost,
            back.TypeLine,
            back.OracleText,
            int.TryParse(back.BasePower, out var p) ? p : 0,
            int.TryParse(back.BaseToughness, out var t) ? t : 0,
            back.ImagePath);
}
