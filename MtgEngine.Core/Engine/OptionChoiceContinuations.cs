using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal static class OptionChoiceContinuations
{
    public const string TirelessProvisionerToken = "tireless_provisioner_token";
    public const string Fabricate = "fabricate";

    public static void Run(GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (selectedOptionIndex is < 0 or > 1) return;
        if (continuation.Key == TirelessProvisionerToken)
        {
            var name = selectedOptionIndex == 0 ? "Food" : "Treasure";
            ResourceEffectHandlers.CreateToken(state, continuation.ControllerId, name, 0, 0, events, $"Artifact Token — {name}");
            return;
        }

        if (continuation.Key != Fabricate || continuation.Args.Count < 2) return;
        var sourceId = continuation.Args[0];
        var amount = continuation.Args[1];
        if (selectedOptionIndex == 0 && state.Cards.TryGetValue(sourceId, out var source)
            && source.CurrentZone == Zone.Battlefield)
        {
            PermanentLifecycleHelper.AddCounters(source, continuation.ControllerId, CounterType.PlusOnePlusOne, amount, events);
            return;
        }

        ResourceEffectHandlers.CreateTokens(state, continuation.ControllerId, amount, "Servo", 1, 1, events,
            "Artifact Creature Token — Servo", colorIdentity: []);
    }
}