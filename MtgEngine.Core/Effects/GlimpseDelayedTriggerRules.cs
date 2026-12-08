using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class GlimpseDelayedTriggerRules
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-24: conserva este disparador diferido cuando el conjuro sale de la pila.
        map["Glimpse the Impossible"] =
        [
            new TriggerDefinition("glimpse_delayed_cleanup", TriggerKind.EndStep,
                "Pon en tu cementerio las cartas restantes del exilio y crea un Eldrazi Spawn por cada una",
                MatchesDelayedCleanup, ResolveDelayedCleanup,
                GetTriggeredPlayerId: (_, source, _) => source.ControllerId,
                GetTargetIds: GetRemainingExiledCards)
        ];
    }

    private static bool MatchesDelayedCleanup(GameState state, CardInstance source, GameEvent gameEvent) =>
        gameEvent is PhaseChangedEvent { Step: TurnStep.EndStep }
        && state.Players[state.ActivePlayerIndex].PlayerId == source.ControllerId
        && state.PendingDelayedEffects.Any(effect => effect.TriggerKey == "glimpse_delayed_cleanup"
            && effect.SourceInstanceId == source.InstanceId
            && effect.CreatedOnTurnNumber <= state.TurnNumber
            && GetRemainingExiledCards(state, source, gameEvent).Count > 0);

    private static IReadOnlyList<int> GetRemainingExiledCards(GameState state, CardInstance source, GameEvent _) =>
        state.PendingDelayedEffects
            .Where(effect => effect.TriggerKey == "glimpse_delayed_cleanup" && effect.SourceInstanceId == source.InstanceId)
            .SelectMany(effect => effect.CardInstanceIds)
            .Where(id => state.Cards.TryGetValue(id, out var card)
                && card.CurrentZone == Zone.Exile
                && card.ExilePlayPermission?.LinkedSourceId == source.InstanceId)
            .Distinct()
            .ToArray();

    private static void ResolveDelayedCleanup(GameState state, StackItem item, List<GameEvent> events)
    {
        var spawnCount = 0;
        foreach (var cardId in item.TargetIds)
        {
            if (!state.Cards.TryGetValue(cardId, out var card) || card.CurrentZone != Zone.Exile
                || card.ExilePlayPermission?.LinkedSourceId != item.SourceInstanceId) continue;
            state.MoveCardZone(cardId, Zone.Graveyard);
            events.Add(new ZoneChangedEvent(cardId, Zone.Exile, Zone.Graveyard));
            spawnCount++;
        }

        ResourceEffectHandlers.CreateTokens(state, item.ControllerId, spawnCount, "Eldrazi Spawn", 0, 1, events,
            "Creature Token — Eldrazi Spawn", applyReplacement: true);
    }
}