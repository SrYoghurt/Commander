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
            PendingLibrarySearch = PendingChoiceViewBuilder.BuildLibrarySearch(state, viewerPlayerId, layerCtx, BuildCardView),
            WaitingForLibrarySearchPlayerName = state.PendingLibrarySearches.Count > 0
                ? state.GetPlayer(state.PendingLibrarySearches[0].PlayerId).Name
                : null,
            PendingCardChoice = PendingChoiceViewBuilder.BuildCardChoice(state, viewerPlayerId, layerCtx, BuildCardView),
            WaitingForCardChoicePlayerName = state.PendingCardChoices.Count > 0
                ? state.GetPlayer(state.PendingCardChoices[0].PlayerId).Name
                : null,
            PendingOptionChoice = PendingChoiceViewBuilder.BuildOptionChoice(state, viewerPlayerId),
            WaitingForOptionChoicePlayerName = state.PendingOptionChoices.Count > 0
                ? state.GetPlayer(state.PendingOptionChoices[0].PlayerId).Name
                : null,
            PendingTargetChoice = PendingChoiceViewBuilder.BuildTargetChoice(state, viewerPlayerId),
            WaitingForTargetChoicePlayerName = state.PendingTargetChoices.Count > 0
                ? state.GetPlayer(state.PendingTargetChoices[0].PlayerId).Name
                : null,
            ViewerTopLibraryCard = viewer.Library.Count > 0 && StaticPermissionRules.CanLookAtTopOfLibrary(state, viewerPlayerId)
                ? BuildCardView(state, state.GetCard(viewer.Library[^1]), layerCtx)
                : null,
            ViewerPlayableExile = state.Cards.Values
                .Where(c => StaticPermissionRules.CanPlayFromExile(c, viewerPlayerId))
                .Select(c => BuildCardView(state, c, layerCtx))
                .ToArray(),
            UndoCount = undoCount
        };
    }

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
        viewer.ManaPool.White + viewer.CreatureSpellManaPool.White + viewer.ArtifactSpellManaPool.White,
        viewer.ManaPool.Blue + viewer.CreatureSpellManaPool.Blue + viewer.ArtifactSpellManaPool.Blue,
        viewer.ManaPool.Black + viewer.CreatureSpellManaPool.Black + viewer.ArtifactSpellManaPool.Black,
        viewer.ManaPool.Red + viewer.CreatureSpellManaPool.Red + viewer.ArtifactSpellManaPool.Red,
        viewer.ManaPool.Green + viewer.CreatureSpellManaPool.Green + viewer.ArtifactSpellManaPool.Green,
        viewer.ManaPool.Colorless + viewer.CreatureSpellManaPool.Colorless + viewer.ArtifactSpellManaPool.Colorless,
        viewer.ManaPool.Total + viewer.CreatureSpellManaPool.Total + viewer.ArtifactSpellManaPool.Total);

    private static CardView BuildCardView(GameState state, CardInstance card, BattlefieldLayerContext layerCtx)
    {
        var controller = state.GetPlayer(card.ControllerId);
        var owner = state.GetPlayer(card.OwnerId);
        var manaCostText = card.IsTransformed && card.Definition.BackFace is { } bfCost ? bfCost.ManaCost : card.Definition.ManaCost;
        var spellDef = SpellEffectRegistry.GetDefinition(card.Definition.Name);
        var canCastZone = StaticPermissionRules.CanCastSpellFromZone(state, owner, card);
        var payer = card.CurrentZone == Zone.Exile && card.ExilePlayPermission is { } ep ? state.GetPlayer(ep.AllowedPlayerId) : owner;
        var autoTapPlan = canCastZone && !CardFaceHelper.IsLand(card)
            ? AutoTapSolver.SolveForSpell(state, payer, card, card.CurrentZone)
            : AutoTapPlan.CannotAfford;
        var hasKicker = SpellCastOptionResolver.TryGetKickerInfo(card.Definition, out _, out var kickerCostText, out var isMultikicker);
        var hasProto = BelloCastOptionRules.TryGetPrototypeInfo(card.Definition, out _, out var protoPow, out var protoTgh, out var protoCostText);
        var hasImp = BelloCastOptionRules.TryGetImpendingInfo(card.Definition, out var impCounters, out _, out var impCostText);
        var hasOff = BelloCastOptionRules.TryGetOffspringInfo(card.Definition, out _, out var offCostText);
        var canPaySpecial = canCastZone && !CardFaceHelper.IsLand(card) && !(card.CurrentZone == Zone.Exile && card.ExilePlayPermission is { FreeCast: true });
        var chars = LayerEvaluator.Evaluate(state, card, layerCtx);

        return new()
        {
            InstanceId = card.InstanceId,
            Name = card.CurrentZone == Zone.Battlefield ? CardFaceHelper.GetDisplayName(card) : CardFaceHelper.GetName(card),
            ManaCost = manaCostText,
            ManaValue = card.Definition.ManaValue,
            Colors = [.. new[] { "W", "U", "B", "R", "G" }.Where(color => CardTypeHelper.HasColor(card.Definition, color))],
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
            HasStaticAbilities = CardAbilityClassifier.HasStaticAbilities(CardFaceHelper.GetOracleText(card), chars.Keywords),
            AffectedByContinuousEffectIds = chars.AffectingSourceIds ?? [],
            DamageMarked = card.DamageMarked,
            EffectivePower = chars.Power,
            EffectiveToughness = chars.Toughness,
            Counters = new Dictionary<CounterType, int>(card.Counters),
            Keywords = chars.Keywords,
            AttachedToId = card.AttachedToId,
            AvailableTapManaColors = ManaProductionRules.GetAvailableTapColors(state, card),
            AvailableAbilities = BuildBattlefieldAbilities(state, controller, card),
            AvailableHandAbilities = BuildHandAbilities(state, owner, card),
            RequiredTargetKind = spellDef?.TargetKind
                ?? (AuraRules.IsAura(card.Definition) ? AuraRules.GetEnchantTargetKind(card.Definition) : TargetKind.None),
            RequiredAdditionalCost = spellDef?.AdditionalCost ?? SpellAdditionalCostKind.None,
            AlternativeCost = spellDef?.AlternativeCost,
            XCount = Math.Max(ManaCostParser.Parse(manaCostText).XCount, spellDef?.LifeCostPerX > 0 ? 1 : 0),
            MaxAffordableX = GetMaxAffordableX(state, payer, card, card.CurrentZone, manaCostText, spellDef, canCastZone, autoTapPlan.CanAfford),
            HasKicker = hasKicker,
            IsMultikicker = isMultikicker,
            KickerCostText = kickerCostText,
            MaxAffordableKicker = canCastZone && hasKicker ? SpellCostCalculator.GetMaxAffordableKicker(state, payer, card, card.CurrentZone) : 0,
            KickedTargetKind = spellDef?.KickedTargetKind,
            CanAffordWithAutoTap = autoTapPlan.CanAfford,
            AutoTapPreviewIds = autoTapPlan.Taps.Select(t => t.PermanentId).ToArray(),
            AvailableModes = BuildSpellModes(spellDef),
            HasOptionalPayLifeOnEnter = LandEntryRules.IsShockland(card.Definition),
            IsTransformed = card.IsTransformed,
            CanPlayBackFaceAsLand = CardFaceHelper.CanPlayBackFaceAsLand(card.Definition),
            BackFace = BuildBackFaceView(card.Definition.BackFace),
            GraveyardLandPlayPermissionSources = StaticPermissionRules.GetGraveyardLandPlaySources(state, owner, card),
            CanCastWithFlashbackFromGraveyard = StaticPermissionRules.CanCastWithFlashbackFromGraveyard(owner, card),
            GraveyardCastPermissions = StaticPermissionRules.GetGraveyardCastPermissions(state, owner, card),
            HasPrototype = hasProto, PrototypeCostText = protoCostText, PrototypeStatsText = hasProto ? $"{protoPow}/{protoTgh}" : string.Empty,
            CanAffordPrototypeWithAutoTap = hasProto && canPaySpecial && AutoTapSolver.SolveForSpell(state, payer, card, card.CurrentZone, castOption: Actions.CastOptionKind.Prototype).CanAfford,
            HasImpending = hasImp, ImpendingCostText = impCostText, ImpendingCounters = impCounters,
            CanAffordImpendingWithAutoTap = hasImp && canPaySpecial && AutoTapSolver.SolveForSpell(state, payer, card, card.CurrentZone, castOption: Actions.CastOptionKind.Impending).CanAfford,
            HasOffspring = hasOff, OffspringCostText = offCostText,
            CanAffordOffspringWithAutoTap = hasOff && canCastZone && !CardFaceHelper.IsLand(card) && AutoTapSolver.SolveForSpell(state, payer, card, card.CurrentZone, castOption: Actions.CastOptionKind.Offspring).CanAfford
        };
    }

    private static ActivatedAbilityView[] BuildBattlefieldAbilities(GameState state, PlayerState controller, CardInstance card) =>
        card.CurrentZone != Zone.Battlefield ? [] : ActivatedAbilityRegistry.GetAbilities(state, card)
            .Select(a => new ActivatedAbilityView(
                a.Index, a.Label, a.TargetKind, a.RequiresManaColorChoice,
                AbilityValidator.CanActivateCosts(state, controller, card, a),
                a.DiscardFromHandCount, a.DiscardLandOnly, a.SacrificeControlledType, a.SacrificeCannotBeSelf,
                a.SacrificeControlledCount, a.ForageCost,
                a.ManaChoiceCount?.Invoke(state, card) ?? 1, a.ResolveManaChoices is not null,
                a.TapControlledTypeCost, a.TapControlledTypeCount))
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

    private static int GetMaxAffordableX(
        GameState state, PlayerState payer, CardInstance card, Zone sourceZone, string manaCostText,
        SpellEffectDefinition? spellDef, bool canCastZone, bool canAffordBaseCost)
    {
        if (!canCastZone) return 0;
        var lifeCostPerX = Math.Max(0, spellDef?.LifeCostPerX ?? 0);
        if (lifeCostPerX == 0) return SpellCostCalculator.GetMaxAffordableX(state, payer, card, sourceZone);
        if (!canAffordBaseCost || payer.LifeTotalCantChangeUntilNextTurn) return 0;

        var lifeMax = payer.Life / lifeCostPerX;
        var manaXCount = ManaCostParser.Parse(manaCostText).XCount;
        return manaXCount == 0
            ? lifeMax
            : Math.Min(lifeMax, SpellCostCalculator.GetMaxAffordableX(state, payer, card, sourceZone));
    }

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
