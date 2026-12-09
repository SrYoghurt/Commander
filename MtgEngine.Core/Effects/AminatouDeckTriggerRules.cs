using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class AminatouDeckTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: la elección conserva el límite de cinco tierras y permite elegir menos.
        map["Peregrine Drake"] =
        [
            new TriggerDefinition("peregrine_drake_etb", TriggerKind.EntersBattlefield,
                "Al entrar, puedes enderezar hasta cinco tierras",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (state, item, events) => CardChoiceManager.Queue(
                    state, item.ControllerId, "Peregrine Drake", "Elige hasta cinco tierras para enderezarlas",
                    Zone.Battlefield, CardChoiceScope.AnyPlayer, new CardChoiceFilter(Types: ["Land"]),
                    CardChoiceOperation.SelectOnly, 0, 5, events,
                    CardChoiceContinuations.UntapChosenFor(item.ControllerId)))
        ];
    }
}