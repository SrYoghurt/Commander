using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class GalvanicRelayTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-24: Storm captura los hechizos anteriores de todos los jugadores.
        map["Galvanic Relay"] =
        [
            CreateStormTrigger("galvanic_relay_storm", allowNewTargetChoice: false)
        ];
        map["Tendrils of Agony"] =
        [
            CreateStormTrigger("tendrils_of_agony_storm", allowNewTargetChoice: true)
        ];
    }

    private static TriggerDefinition CreateStormTrigger(string triggerKey, bool allowNewTargetChoice) =>
        new(triggerKey, TriggerKind.SpellCast,
            "Storm: copia este hechizo por cada hechizo lanzado antes este turno",
            (s, self, ev) => ev is SpellPutOnStackEvent spell
                && spell.CardInstanceId == self.InstanceId
                && NewDeckCommanderTriggerRules.IsNotCopy(s, spell),
            (s, item, events) => ResolveStormCopies(s, item, events, allowNewTargetChoice),
            GetTriggerValue: (s, _, ev) => ev is SpellPutOnStackEvent
                ? Math.Max(0, s.Players.Sum(player => player.SpellsCastThisTurn) - 1)
                : 0);

    private static void ResolveStormCopies(GameState state, StackItem item, List<GameEvent> events, bool allowNewTargetChoice)
    {
        var originalSpellId = state.Stack
            .FirstOrDefault(candidate => candidate.SourceInstanceId == item.SourceInstanceId
                && candidate.IsSpell && !candidate.IsCopy)?.StackItemId;
        if (originalSpellId is not int stackItemId) return;

        for (var copy = 0; copy < item.TriggerValue; copy++)
            StackManipulationRules.CopySpellOnStack(state, item.ControllerId, stackItemId,
                "Storm", events, allowNewTargetChoice: allowNewTargetChoice);
    }
}