using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class GraveyardAuraTriggerRules
{
    internal const string UpkeepTriggerKey = "graveyard_aura_upkeep_untap";

    private static readonly ManaCost UpkeepCost = ManaCostParser.Parse("{1}{B}");
    private static readonly TriggerDefinition UpkeepTrigger = new(
        UpkeepTriggerKey,
        TriggerKind.Upkeep,
        "Mantenimiento: pagar {1}{B} para enderezar la criatura encantada",
        MatchesEnchantedCreatureControllerUpkeep,
        ResolveUpkeep,
        GetEnchantedCreatureControllerId);

    public static IReadOnlyList<TriggerDefinition> GetTriggers(CardDefinition definition) =>
        AuraRules.HasOptionalUpkeepUntap(definition) ? [UpkeepTrigger] : [];

    public static TriggerDefinition? FindByKey(string triggerKey) =>
        triggerKey == UpkeepTriggerKey ? UpkeepTrigger : null;

    private static bool MatchesEnchantedCreatureControllerUpkeep(GameState state, CardInstance aura, GameEvent gameEvent) =>
        gameEvent is PhaseChangedEvent { Step: TurnStep.Upkeep }
        && TryGetAttachedCreature(state, aura, out var creature)
        && state.Players[state.ActivePlayerIndex].PlayerId == creature.ControllerId;

    private static int? GetEnchantedCreatureControllerId(GameState state, CardInstance aura, GameEvent _) =>
        TryGetAttachedCreature(state, aura, out var creature) ? creature.ControllerId : null;

    private static void ResolveUpkeep(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var aura)
            || !TryGetAttachedCreature(state, aura, out var creature)) return;

        var payerId = item.TriggeredPlayerId ?? creature.ControllerId;
        if (!ManaPaymentSolver.CanPay(state.GetPlayer(payerId).ManaPool, UpkeepCost)) return;

        OptionChoiceManager.Queue(
            state,
            payerId,
            CardFaceHelper.GetName(aura),
            "¿Pagar {1}{B} para enderezar la criatura encantada?",
            ["Pagar {1}{B} y enderezar", "No pagar"],
            new OptionChoiceContinuation(
                OptionChoiceContinuations.GraveyardAuraUpkeepUntap,
                payerId,
                [aura.InstanceId, creature.InstanceId]),
            events);
    }

    private static bool TryGetAttachedCreature(GameState state, CardInstance aura, out CardInstance creature)
    {
        creature = null!;
        if (aura.CurrentZone != Zone.Battlefield
            || !AuraRules.HasOptionalUpkeepUntap(aura.Definition)
            || aura.AttachedToId is not int creatureId
            || !state.Cards.TryGetValue(creatureId, out var attached)
            || attached.CurrentZone != Zone.Battlefield
            || !CardCharacteristicEvaluator.IsCreature(state, attached)) return false;

        creature = attached;
        return true;
    }
}