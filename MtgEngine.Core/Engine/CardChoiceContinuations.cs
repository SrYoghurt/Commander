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
            ResourceEffectHandlers.DrawCards(ctx.State, ctx.ControllerId, ctx.Args[0], 0, ctx.Events)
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
