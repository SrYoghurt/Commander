using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class CullingRitualManaChoiceRules
{
    internal const string ContinuationKey = "culling_ritual_mana_choice";

    public static void Queue(GameState state, int controllerId, int destroyedCount, List<GameEvent> events)
    {
        // P-21: el texto permite elegir {B} o {G} por cada permanente destruido.
        if (destroyedCount <= 0) return;
        var options = Enumerable.Range(0, destroyedCount + 1)
            .Select(blackCount => $"{blackCount} negro, {destroyedCount - blackCount} verde")
            .ToArray();
        OptionChoiceManager.Queue(state, controllerId, "Culling Ritual",
            "Elige cuántos manás agregar de cada color", options,
            new OptionChoiceContinuation(ContinuationKey, controllerId, [destroyedCount]), events);
    }

    public static void ResolveChoice(
        GameState state, OptionChoiceContinuation continuation, int blackCount, List<GameEvent> events)
    {
        if (continuation.Args.Count == 0) return;
        var total = continuation.Args[0];
        if (blackCount < 0 || blackCount > total) return;
        var greenCount = total - blackCount;
        if (blackCount > 0) ResourceEffectHandlers.AddMana(state, continuation.ControllerId, ManaColor.Black, blackCount, events);
        if (greenCount > 0) ResourceEffectHandlers.AddMana(state, continuation.ControllerId, ManaColor.Green, greenCount, events);
    }
}