using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class WarstormSurgeRules
{
    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: conserva la criatura que entró para atribuir correctamente el daño al resolver.
        map["Warstorm Surge"] =
        [
            new TriggerDefinition("warstorm_surge_creature_etb", TriggerKind.EntersBattlefield,
                "Criatura propia entra: daño igual a su fuerza",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.ControllerId == self.ControllerId
                    && s.Cards.TryGetValue(entered.PermanentId, out var creature)
                    && CardCharacteristicEvaluator.IsCreature(s, creature),
                ResolveDamage,
                GetTriggerValue: (s, _, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && s.Cards.TryGetValue(entered.PermanentId, out var creature)
                    ? Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(s, creature))
                    : 0,
                TargetChoiceKind: TargetKind.CreatureOrPlayer,
                TargetChoicePrompt: "Elige cualquier objetivo para recibir daño igual a la fuerza de la criatura",
                GetTriggeredPermanentId: (_, _, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    ? entered.PermanentId
                    : null)
        ];
    }

    private static void ResolveDamage(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TriggeredPermanentId is not int creatureId
            || !state.Cards.TryGetValue(creatureId, out var creature)
            || item.TargetIds.Count == 0)
            return;

        var amount = creature.CurrentZone == Zone.Battlefield
            ? CardCharacteristicEvaluator.GetEffectivePower(state, creature)
            : item.TriggerValue;
        var targetId = item.TargetIds[0];
        var targetKind = state.Players.Any(player => player.PlayerId == targetId)
            ? TargetKind.Player
            : TargetKind.CreatureOrPlaneswalker;
        if (amount > 0 && SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, targetKind, targetId))
            InteractionEffectHandlers.DamageTarget(state, item with { SourceInstanceId = creatureId }, amount, events);
    }
}