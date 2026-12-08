using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

// P-24: reúne el disparador por hechizo y la habilidad de daño con pago de vida.
internal static class AetherfluxReservoirRules
{
    public static void RegisterActivatedAbility(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Aetherflux Reservoir"] =
        [
            new ActivatedAbilityDefinition(0, "Girar, pagar 50 vidas: hacer 50 daños a cualquier objetivo",
                RequiresTap: true, LifeCost: 50, TargetKind: TargetKind.CreatureOrPlayer,
                Resolve: (state, item, _, events) => InteractionEffectHandlers.DamageTarget(state, item, 50, events))
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Aetherflux Reservoir"] =
        [
            new TriggerDefinition("aetherflux_reservoir_spell_cast", TriggerKind.SpellCast,
                "Al lanzar un hechizo: ganar vidas según los hechizos lanzados este turno",
                (state, self, gameEvent) => gameEvent is SpellPutOnStackEvent spell
                    && spell.ControllerId == self.ControllerId
                    && NewDeckCommanderTriggerRules.IsNotCopy(state, spell),
                (state, item, events) => ResourceEffectHandlers.AdjustLife(
                    state, state.GetPlayer(item.ControllerId), state.GetPlayer(item.ControllerId).SpellsCastThisTurn, events))
        ];
    }
}