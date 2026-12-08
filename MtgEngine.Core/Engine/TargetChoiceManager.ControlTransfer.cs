using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class TargetChoiceManager
{
    private static void TransferPermanentControl(GameState state, int permanentId, int controllerId)
    {
        if (state.Cards.TryGetValue(permanentId, out var permanent) && permanent.CurrentZone == Zone.Battlefield)
            permanent.ControllerId = controllerId;
    }
}