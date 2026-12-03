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
            if (ctx.ChosenCardIds.Count > 0)
            {
                return;
            }

            var sourceId = ctx.Args[0];
            if (ctx.State.Cards.TryGetValue(sourceId, out var source) && source.CurrentZone == Zone.Battlefield)
            {
                PermanentLifecycleHelper.SacrificePermanent(ctx.State, sourceId, ctx.Events);
            }
        }
    };

    public static IReadOnlyCollection<string> Keys => Handlers.Keys;

    public static CardChoiceContinuation DestroyAllCreaturesFor(int controllerId) =>
        new(DestroyAllCreatures, controllerId, []);

    public static CardChoiceContinuation RampLandSearchFor(int controllerId, int searchCount, bool entersTapped) =>
        new(RampLandSearch, controllerId, [searchCount, entersTapped ? 1 : 0]);

    /// <summary>Roba una carta, o dos si la carta descartada era una tierra (Lord Windgrace +2).</summary>
    public static CardChoiceContinuation DrawAfterDiscardFor(int controllerId) =>
        new(DrawAfterDiscard, controllerId, []);

    /// <summary>Marca con un contador Kick las cartas elegidas (Zethi, Arcane Blademaster).</summary>
    public static CardChoiceContinuation MarkKickCountersFor(int controllerId) =>
        new(MarkKickCounters, controllerId, []);

    /// <summary>Sacrifica la fuente si no se eligió ninguna carta (The Gitrog Monster).</summary>
    public static CardChoiceContinuation SacrificeSourceUnlessChosenFor(int controllerId, int sourceInstanceId) =>
        new(SacrificeSourceUnlessChosen, controllerId, [sourceInstanceId]);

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
