using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class TargetChoiceManager
{
    private static void ExileColoredPermanent(GameState state, int targetId, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(targetId, out var permanent)
            || permanent.CurrentZone != Zone.Battlefield
            || !CardTypeHelper.IsColored(permanent.Definition)) return;

        state.MoveCardZone(targetId, Zone.Exile);
        events.Add(new ZoneChangedEvent(targetId, Zone.Battlefield, Zone.Exile));
    }
}