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

    private static readonly Dictionary<string, Action<CardChoiceContinuationContext>> Handlers = new()
    {
        [DestroyAllCreatures] = ctx => InteractionEffectHandlers.DestroyAllMatching(ctx.State, CardFaceHelper.IsCreature, ctx.Events),
        [RampLandSearch] = ctx => ResourceEffectHandlers.RampLands(
            ctx.State, ctx.ControllerId, ctx.Args[0], 0, ctx.Args[1] == 1, null, ctx.Events, ctx.SourceName)
    };

    public static IReadOnlyCollection<string> Keys => Handlers.Keys;

    public static CardChoiceContinuation DestroyAllCreaturesFor(int controllerId) =>
        new(DestroyAllCreatures, controllerId, []);

    public static CardChoiceContinuation RampLandSearchFor(int controllerId, int searchCount, bool entersTapped) =>
        new(RampLandSearch, controllerId, [searchCount, entersTapped ? 1 : 0]);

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
