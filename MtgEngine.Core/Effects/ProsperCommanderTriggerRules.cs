using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class ProsperCommanderTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-24: registra el exilio al final del turno y la recompensa al jugar desde el exilio.
        map["Prosper, Tome-Bound"] =
        [
            new TriggerDefinition("prosper_end_step", TriggerKind.EndStep,
                "Al comienzo de tu paso final: exilia la primera carta de tu biblioteca y puedes jugarla hasta el final de tu próximo turno",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, item, events) => PermanentLifecycleHelper.ExileTopPlayable(
                    s, item.ControllerId, 1, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, events)),
            new TriggerDefinition("prosper_play_from_exile", TriggerKind.CardPlayedFromExile,
                "Juegas una carta desde el exilio: crea un Treasure",
                (s, self, ev) => ev switch
                {
                    SpellPutOnStackEvent spell => spell.ControllerId == self.ControllerId
                        && spell.FromZone == Zone.Exile
                        && NewDeckCommanderTriggerRules.IsNotCopy(s, spell),
                    LandPlayedFromExileEvent land => land.PlayerId == self.ControllerId,
                    _ => false
                },
                (s, item, events) => ResourceEffectHandlers.CreateToken(
                    s, item.ControllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure"))
        ];
    }
}