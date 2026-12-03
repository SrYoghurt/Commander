using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Support;

/// <summary>
/// Conduce un <see cref="GameEngine"/> desde los tests pasando prioridad de a un jugador por vez
/// hasta alcanzar una condición explícita (fase, turno, pila), en lugar de contar pases fijos.
/// </summary>
internal static class EngineTestDriver
{
    private const int DefaultMaxPasses = 600;

    /// <summary>
    /// Ejecuta la acción, exige éxito (mostrando el motivo si falla) y devuelve sus eventos.
    /// </summary>
    public static IReadOnlyList<GameEvent> Run(GameEngine engine, PlayerAction action)
    {
        var result = engine.ExecuteAction(action);
        Assert.True(result.IsSuccess, $"{action.GetType().Name} rechazada ({result.ErrorCode}): {result.ErrorReason}");
        Assert.Equal(ActionErrorCode.None, result.ErrorCode);
        return result.Events;
    }

    /// <summary>
    /// Ejecuta la acción y exige que sea rechazada con el código indicado y un motivo legible.
    /// </summary>
    public static void AssertRejected(GameEngine engine, PlayerAction action, ActionErrorCode expected)
    {
        var result = engine.ExecuteAction(action);
        Assert.False(result.IsSuccess, $"{action.GetType().Name} debía ser rechazada con {expected}.");
        Assert.Equal(expected, result.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorReason));
        Assert.Empty(result.Events);
    }

    /// <summary>
    /// El titular actual de prioridad pasa una vez.
    /// </summary>
    public static IReadOnlyList<GameEvent> PassPriority(GameEngine engine)
    {
        var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
        return Run(engine, new PassPriorityAction(holderId));
    }

    /// <summary>
    /// Pasa prioridad de a uno hasta que se cumpla la condición; falla con contexto si nunca se cumple.
    /// </summary>
    public static IReadOnlyList<GameEvent> PassUntil(
        GameEngine engine, Func<GameState, bool> condition, string description, int maxPasses = DefaultMaxPasses)
    {
        var events = new List<GameEvent>();
        for (var passes = 0; !condition(engine.State); passes++)
        {
            Assert.True(passes < maxPasses, $"No se alcanzó '{description}' tras {maxPasses} pases. {Describe(engine.State)}");
            events.AddRange(PassPriority(engine));
        }

        return events;
    }

    public static IReadOnlyList<GameEvent> AdvanceToStep(GameEngine engine, TurnStep step) =>
        PassUntil(engine, s => s.CurrentStep == step, $"paso {step}");

    public static IReadOnlyList<GameEvent> AdvanceToTurnStep(GameEngine engine, int turnNumber, TurnStep step) =>
        PassUntil(engine, s => s.TurnNumber == turnNumber && s.CurrentStep == step, $"turno {turnNumber}, paso {step}");

    /// <summary>
    /// Pasa prioridad hasta que el tope actual de la pila se resuelva (la pila baja en 1 elemento).
    /// </summary>
    public static IReadOnlyList<GameEvent> ResolveTopOfStack(GameEngine engine)
    {
        var target = engine.State.Stack.Count - 1;
        Assert.True(target >= 0, "La pila está vacía; no hay nada que resolver.");
        return PassUntil(engine, s => s.Stack.Count == target, $"pila con {target} elementos");
    }

    private static string Describe(GameState state) =>
        $"Estado: turno {state.TurnNumber}, paso {state.CurrentStep}, prioridad J{state.PriorityPlayerIndex}, pila {state.Stack.Count}.";
}
