using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Efectos de TargetChoice para cartas del mazo Bello (P-21):
/// Thickest in the Thicket, Nautiloid Ship y Glorious Sunrise.
/// </summary>
internal static class BelloTargetChoiceRules
{
    public static bool TryApply(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        switch (choice.EffectKind)
        {
            case TargetChoiceEffectKind.DoublePowerAsCounters when !isPlayer:
                ApplyDoublePowerCounters(state, choice.PlayerId, targetId, events);
                return true;
            case TargetChoiceEffectKind.ExileGraveyardLinked when isPlayer:
                ApplyExileGraveyardLinked(state, choice.SourceInstanceId, targetId, events);
                return true;
            case TargetChoiceEffectKind.GrantTripleGreenMana when !isPlayer:
                if (state.Cards.TryGetValue(targetId, out var land) && land.CurrentZone == Zone.Battlefield)
                    land.UntilEndOfTurnTripleGreenMana = true;
                return true;
            default:
                return false;
        }
    }

    private static void ApplyDoublePowerCounters(GameState state, int controllerId, int targetId, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(targetId, out var creature) || creature.CurrentZone != Zone.Battlefield) return;
        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, creature));
        if (power > 0)
            PermanentLifecycleHelper.AddCounters(creature, controllerId, CounterType.PlusOnePlusOne, power, events);
    }

    private static void ApplyExileGraveyardLinked(
        GameState state, int sourceInstanceId, int targetPlayerId, List<GameEvent> events)
    {
        var targetPlayer = state.GetPlayer(targetPlayerId);
        state.Cards.TryGetValue(sourceInstanceId, out var ship);
        foreach (var cardId in targetPlayer.Graveyard.ToArray())
        {
            state.MoveCardZone(cardId, Zone.Exile);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Exile));
            if (ship is not null && !ship.ExiledLinkedCardIds.Contains(cardId))
                ship.ExiledLinkedCardIds.Add(cardId);
        }
    }
}
