using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Datos que recibe una continuación al ejecutarse después de resolver una elección de cartas.
/// </summary>
public sealed record CardChoiceContinuationContext(
    GameState State,
    CardChoiceContinuation Continuation,
    string SourceName,
    IReadOnlyList<int> ChosenCardIds,
    List<GameEvent> Events)
{
    public int ControllerId => Continuation.ControllerId;
    public IReadOnlyList<int> Args => Continuation.Args;
}

/// <summary>
/// Registro de continuaciones por clave: el resto de un efecto que sigue a una elección de cartas.
/// </summary>
public static class CardChoiceContinuations
{
    public const string DestroyAllCreatures = "destroy_all_creatures";
    public const string RampLandSearch = "ramp_land_search";
    public const string DrawAfterDiscard = "draw_after_discard";
    public const string MarkKickCounters = "mark_kick_counters";
    public const string SacrificeSourceUnlessChosen = "sacrifice_source_unless_chosen";
    public const string ScapeshiftSearch = "scapeshift_search";
    public const string DrawChosenPlusOne = "draw_chosen_plus_one";
    public const string CreateCatWarriorTokens = "create_cat_warrior_tokens";
    public const string PumpUntilEndOfTurn = "pump_until_end_of_turn";
    public const string UntapChosen = "untap_chosen";
    public const string UntapControlledLandsAfter = "untap_controlled_lands_after";
    public const string WorldsoulsRageGraveyardLands = "worldsouls_rage_gy_lands";
    public const string DrawCardsAfter = "draw_cards_after";
    public const string AnimateLandsPermanently = "animate_lands_permanently";
    public const string LegendRuleKeepChosen = "legend_rule_keep_chosen";
    public const string FinishCleanupAndStartNextTurn = "finish_cleanup_next_turn";
    public const string SacrificeUnchosenLands = "sacrifice_unchosen_lands";
    public const string HideawayLinkAndBottomRest = "hideaway_link_and_bottom";
    public const string CrewVehicle = "crew_vehicle";
    public const string GrantIndestructibleEot = "grant_indestructible_eot";
    public const string ConniveCounter = "connive_counter";
    public const string StationPermanent = "station_permanent";
    public const string CounterWardUnlessFoodSacrificed = "counter_ward_unless_food_sacrificed";

    private static readonly Dictionary<string, Action<CardChoiceContinuationContext>> Handlers = new()
    {
        [DestroyAllCreatures] = ctx => InteractionEffectHandlers.DestroyAllMatching(
            ctx.State, (CardInstance card) => CardCharacteristicEvaluator.IsCreature(ctx.State, card), ctx.Events),
        [RampLandSearch] = ctx => ResourceEffectHandlers.RampLands(
            ctx.State, ctx.ControllerId, ctx.Args[0], 0, ctx.Args[1] == 1, null, ctx.Events, ctx.SourceName),
        [DrawAfterDiscard] = ctx =>
        {
            var discardedLand = ctx.ChosenCardIds.Any(id => CardTypeHelper.IsLand(ctx.State.GetCard(id).Definition));
            ResourceEffectHandlers.DrawCards(ctx.State, ctx.ControllerId, discardedLand ? 2 : 1, 0, ctx.Events);
        },
        [MarkKickCounters] = ctx =>
        {
            foreach (var id in ctx.ChosenCardIds)
            {
                ctx.State.GetCard(id).Counters[CounterType.Kick] = 1;
            }
        },
        [SacrificeSourceUnlessChosen] = ctx =>
        {
            if (ctx.ChosenCardIds.Count > 0) return;
            var sourceId = ctx.Args[0];
            if (ctx.State.Cards.TryGetValue(sourceId, out var source) && source.CurrentZone == Zone.Battlefield)
                PermanentLifecycleHelper.SacrificePermanent(ctx.State, sourceId, ctx.Events);
        },
        [ScapeshiftSearch] = ctx =>
        {
            if (ctx.ChosenCardIds.Count == 0) return;
            LibrarySearchManager.QueueSearch(
                ctx.State, ctx.ControllerId, ctx.SourceName,
                $"Elige hasta {ctx.ChosenCardIds.Count} tierra(s) cualesquiera (entran giradas)",
                LibrarySearchFilterKind.AnyLand, LibrarySearchDestination.BattlefieldTapped, ctx.ChosenCardIds.Count, ctx.Events);
        },
        [DrawChosenPlusOne] = ctx =>
            ResourceEffectHandlers.DrawCards(ctx.State, ctx.ControllerId, ctx.ChosenCardIds.Count + 1, 0, ctx.Events),
        [CreateCatWarriorTokens] = ctx => CreateCatWarriors(ctx.State, ctx.ControllerId, ctx.Args[0], ctx.Events),
        [PumpUntilEndOfTurn] = ctx => ApplyPump(ctx.State, ctx.ChosenCardIds, ctx.Args[0], ctx.Args[1], ctx.Args[2] == 1, ctx.Events),
        [UntapChosen] = ctx => UntapSelected(ctx.State, ctx.ChosenCardIds, ctx.Events),
        [UntapControlledLandsAfter] = ctx => DeckSpellHandlers.UntapControlledLands(ctx.State, ctx.ControllerId, ctx.Args[0], ctx.Events, ctx.SourceName),
        [WorldsoulsRageGraveyardLands] = ctx =>
        {
            var remaining = ctx.Args[0] - ctx.ChosenCardIds.Count;
            if (remaining <= 0) return;
            CardChoiceManager.Queue(
                ctx.State, ctx.ControllerId, ctx.SourceName,
                $"Elige hasta {remaining} tierra(s) de tu cementerio para ponerlas al campo giradas",
                Zone.Graveyard, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                CardChoiceOperation.ReturnToBattlefieldTapped, 0, remaining, ctx.Events);
        },
        [DrawCardsAfter] = ctx =>
            ResourceEffectHandlers.DrawCards(ctx.State, ctx.ControllerId, ctx.Args[0], 0, ctx.Events),
        [AnimateLandsPermanently] = ctx => AnimatePermanently(ctx.State, ctx.ChosenCardIds, ctx.Args[0], ctx.Args[1], ctx.Events),
        [LegendRuleKeepChosen] = ctx => ApplyLegendRuleKeepChosen(ctx.State, ctx.Args, ctx.ChosenCardIds, ctx.Events),
        [FinishCleanupAndStartNextTurn] = ctx => TurnMachine.FinishCleanupTransition(ctx.State, ctx.Events),
        [SacrificeUnchosenLands] = ctx => ApplySacrificeUnchosen(ctx.State, ctx.Args, ctx.ChosenCardIds, ctx.Events),
        [HideawayLinkAndBottomRest] = ctx => ApplyHideawayLink(ctx.State, ctx.Args, ctx.ChosenCardIds, ctx.Events),
        [CrewVehicle] = ctx => VehicleCrewRules.ApplyCrewSelection(ctx.State, ctx.Args[0], ctx.Args[1], ctx.ChosenCardIds, ctx.Events),
        [GrantIndestructibleEot] = ctx => { foreach (var id in ctx.ChosenCardIds) if (ctx.State.Cards.TryGetValue(id, out var c) && c.CurrentZone == Zone.Battlefield) c.UntilEndOfTurnKeywords.Add("Indestructible"); },
        [ConniveCounter] = ctx => Mana.ConvokeRules.ApplyConniveDiscardResult(ctx.State, ctx.ControllerId, ctx.Args[0], ctx.ChosenCardIds, ctx.Events),
        [StationPermanent] = ctx => StationRules.ApplyStationSelection(ctx.State, ctx.ControllerId, ctx.Args[0], ctx.ChosenCardIds, ctx.Events),
        [CounterWardUnlessFoodSacrificed] = CounterWardSpellUnlessFoodSacrificed
    };

    public static IReadOnlyCollection<string> Keys => Handlers.Keys;

    public static CardChoiceContinuation DestroyAllCreaturesFor(int controllerId) => new(DestroyAllCreatures, controllerId, []);
    public static CardChoiceContinuation RampLandSearchFor(int controllerId, int searchCount, bool entersTapped) => new(RampLandSearch, controllerId, [searchCount, entersTapped ? 1 : 0]);
    public static CardChoiceContinuation DrawAfterDiscardFor(int controllerId) => new(DrawAfterDiscard, controllerId, []);
    public static CardChoiceContinuation MarkKickCountersFor(int controllerId) => new(MarkKickCounters, controllerId, []);
    public static CardChoiceContinuation SacrificeSourceUnlessChosenFor(int controllerId, int sourceInstanceId) => new(SacrificeSourceUnlessChosen, controllerId, [sourceInstanceId]);
    public static CardChoiceContinuation ScapeshiftSearchFor(int controllerId) => new(ScapeshiftSearch, controllerId, []);
    public static CardChoiceContinuation DrawChosenPlusOneFor(int controllerId) => new(DrawChosenPlusOne, controllerId, []);
    public static CardChoiceContinuation CreateCatWarriorTokensFor(int controllerId, int count) => new(CreateCatWarriorTokens, controllerId, [count]);
    public static CardChoiceContinuation PumpUntilEndOfTurnFor(int controllerId, int power, int toughness, bool untap = false) => new(PumpUntilEndOfTurn, controllerId, [power, toughness, untap ? 1 : 0]);
    public static CardChoiceContinuation UntapChosenFor(int controllerId) => new(UntapChosen, controllerId, []);
    public static CardChoiceContinuation UntapControlledLandsAfterFor(int controllerId, int count) => new(UntapControlledLandsAfter, controllerId, [count]);
    public static CardChoiceContinuation WorldsoulsRageGraveyardLandsFor(int controllerId, int maxTotal) => new(WorldsoulsRageGraveyardLands, controllerId, [maxTotal]);
    public static CardChoiceContinuation DrawCardsAfterFor(int controllerId, int count) => new(DrawCardsAfter, controllerId, [count]);
    public static CardChoiceContinuation AnimateLandsPermanentlyFor(int controllerId, int power, int toughness) => new(AnimateLandsPermanently, controllerId, [power, toughness]);
    public static CardChoiceContinuation LegendRuleKeepChosenFor(int controllerId, IReadOnlyList<int> duplicateIds) => new(LegendRuleKeepChosen, controllerId, duplicateIds);
    public static CardChoiceContinuation FinishCleanupAndStartNextTurnFor(int controllerId) => new(FinishCleanupAndStartNextTurn, controllerId, []);
    public static CardChoiceContinuation SacrificeUnchosenLandsFor(int controllerId, IReadOnlyList<int> allLandIds) => new(SacrificeUnchosenLands, controllerId, allLandIds);
    public static CardChoiceContinuation HideawayLinkAndBottomRestFor(int controllerId, int sourceLandId, IReadOnlyList<int> topIds) =>
        new(HideawayLinkAndBottomRest, controllerId, [sourceLandId, .. topIds]);
    public static CardChoiceContinuation CrewVehicleFor(int controllerId, int vehicleId, int crewPower) =>
        new(CrewVehicle, controllerId, [vehicleId, crewPower]);
    public static CardChoiceContinuation GrantIndestructibleEotFor(int controllerId) => new(GrantIndestructibleEot, controllerId, []);
    public static CardChoiceContinuation ConniveCounterFor(int controllerId, int creatureId) => new(ConniveCounter, controllerId, [creatureId]);
    public static CardChoiceContinuation StationPermanentFor(int controllerId, int stationId) => new(StationPermanent, controllerId, [stationId]);
    public static CardChoiceContinuation CounterWardUnlessFoodSacrificedFor(
        int chooserId, int targetStackItemId, int sourceId, int wardControllerId) =>
        new(CounterWardUnlessFoodSacrificed, chooserId, [targetStackItemId, sourceId, wardControllerId]);

    private static void CounterWardSpellUnlessFoodSacrificed(CardChoiceContinuationContext context)
    {
        if (context.ChosenCardIds.Count > 0 || context.Args.Count < 3) return;
        var counter = new StackItem
        {
            StackItemId = context.State.AllocateStackItemId(),
            SourceInstanceId = context.Args[1],
            ControllerId = context.Args[2],
            TargetIds = [context.Args[0]]
        };
        InteractionEffectHandlers.CounterTargetSpell(context.State, counter, 0, context.Events);
    }

    private static void ApplyHideawayLink(GameState state, IReadOnlyList<int> args, IReadOnlyList<int> chosenIds, List<GameEvent> events)
    {
        if (args.Count == 0) return;
        var sourceLandId = args[0];
        var chosenId = chosenIds.Count > 0 ? chosenIds[0] : -1;
        if (chosenId > 0 && state.Cards.TryGetValue(chosenId, out var hidden)) hidden.AttachedToId = sourceLandId;
        foreach (var id in args.Skip(1))
        {
            if (id == chosenId || !state.Cards.TryGetValue(id, out var rem) || rem.CurrentZone != Zone.Library) continue;
            state.MoveCardToBottomOfLibrary(id);
            events.Add(new ZoneChangedEvent(id, Zone.Library, Zone.Library));
        }
    }

    private static void ApplySacrificeUnchosen(GameState state, IReadOnlyList<int> allIds, IReadOnlyList<int> chosenIds, List<GameEvent> events)
    {
        var kept = new HashSet<int>(chosenIds);
        foreach (var id in allIds)
            if (!kept.Contains(id)) PermanentLifecycleHelper.SacrificePermanent(state, id, events);
    }

    private static void ApplyLegendRuleKeepChosen(GameState state, IReadOnlyList<int> groupIds, IReadOnlyList<int> chosenIds, List<GameEvent> events)
    {
        var keptId = chosenIds.Count > 0 ? chosenIds[0] : (groupIds.Count > 0 ? groupIds[0] : -1);
        foreach (var id in groupIds)
        {
            if (id == keptId || !state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Battlefield) continue;
            state.MoveCardZone(id, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Graveyard));
        }
    }

    private static void AnimatePermanently(GameState state, IReadOnlyList<int> ids, int power, int toughness, List<GameEvent> events)
    {
        foreach (var id in ids)
        {
            if (!state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Battlefield) continue;
            c.AnimationEffect = new PermanentAnimationEffect(power, toughness, ["Elemental"], [], ExpiresAtEndOfTurn: false);
            if (c.IsTapped) { c.IsTapped = false; events.Add(new PermanentTappedEvent(id, false)); }
        }
    }

    private static void CreateCatWarriors(GameState state, int controllerId, int count, List<GameEvent> events)
    {
        for (var i = 0; i < count; i++)
        {
            var token = state.CreateCardInstance(new CardDefinition
            {
                OracleId = "token:cat warrior", ScryfallId = string.Empty, Name = "Cat Warrior",
                TypeLine = "Creature Token — Cat Warrior", Types = ["Creature"], Subtypes = ["Cat", "Warrior"],
                Keywords = ["Forestwalk"], BasePower = "2", BaseToughness = "2", ImagePath = "images/tokens/cat_warrior.jpg"
            }, controllerId, Zone.Battlefield, isToken: true);
            token.HasSummoningSickness = true;
            events.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
        }
    }

    private static void ApplyPump(GameState state, IReadOnlyList<int> ids, int power, int toughness, bool untap, List<GameEvent> events)
    {
        foreach (var id in ids)
        {
            if (!state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Battlefield) continue;
            c.UntilEndOfTurnPowerBonus += power;
            c.UntilEndOfTurnToughnessBonus += toughness;
            if (untap && c.IsTapped) { c.IsTapped = false; events.Add(new PermanentTappedEvent(id, false)); }
        }
    }

    private static void UntapSelected(GameState state, IReadOnlyList<int> ids, List<GameEvent> events)
    {
        foreach (var id in ids)
        {
            if (!state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Battlefield || !c.IsTapped) continue;
            c.IsTapped = false;
            events.Add(new PermanentTappedEvent(id, false));
        }
    }

    public static void Run(
        CardChoiceContinuation? continuation, GameState state, string sourceName,
        IReadOnlyList<int> chosenCardIds, List<GameEvent> events)
    {
        if (continuation is null)
        {
            return;
        }

        if (!Handlers.TryGetValue(continuation.Key, out var handler))
        {
            throw new InvalidOperationException($"Continuación de elección de cartas desconocida: '{continuation.Key}'.");
        }

        handler(new CardChoiceContinuationContext(state, continuation, sourceName, chosenCardIds, events));
    }
}
