using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class NecromancyTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: el objetivo se elige para el disparador ETB, no al lanzar el encantamiento.
        map["Necromancy"] =
        [
            new TriggerDefinition(
                "necromancy_etb",
                TriggerKind.EntersBattlefield,
                "ETB: convertir en Aura y reanimar una criatura",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered
                    && entered.PermanentId == self.InstanceId,
                ResolveEntersBattlefield,
                TargetChoiceKind: TargetKind.CreatureInGraveyard,
                TargetChoicePrompt: "Elige una carta de criatura de cualquier cementerio para devolver al campo")
        ];
    }

    private static void ResolveEntersBattlefield(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var aura)
            || aura.CurrentZone != Zone.Battlefield) return;

        aura.HasBecomeAura = true;
        if (item.TargetIds.Count == 0
            || !SpellTargetValidator.IsTargetStillLegal(
                state, item.ControllerId, TargetKind.CreatureInGraveyard, item.TargetIds[0])) return;

        var creatureId = item.TargetIds[0];
        if (!PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(
                state, creatureId, item.ControllerId, entersTapped: false, events)) return;

        PermanentLifecycleHelper.AttachEquipment(state, aura.InstanceId, creatureId, events);
    }
}