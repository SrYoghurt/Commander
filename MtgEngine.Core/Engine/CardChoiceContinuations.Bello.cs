using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

public static partial class CardChoiceContinuations
{
    public const string BelloSylvanPayLife = "bello_sylvan_pay_life";
    public const string BelloDrawIfChosen = "bello_draw_if_chosen";

    public static CardChoiceContinuation BelloSylvanPayLifeFor(int controllerId, int mustHandleCount) =>
        new(BelloSylvanPayLife, controllerId, [mustHandleCount]);

    public static CardChoiceContinuation BelloDrawIfChosenFor(int controllerId) =>
        new(BelloDrawIfChosen, controllerId, []);

    private static bool TryRunBelloContinuation(CardChoiceContinuationContext context)
    {
        if (context.Continuation.Key == BelloDrawIfChosen)
        {
            if (context.ChosenCardIds.Count > 0)
                ResourceEffectHandlers.DrawCards(context.State, context.ControllerId, 1, 0, context.Events);
            return true;
        }

        if (context.Continuation.Key != BelloSylvanPayLife) return false;
        var mustHandle = context.Args.Count > 0 ? context.Args[0] : 0;
        var keptCount = Math.Max(0, mustHandle - context.ChosenCardIds.Count);
        if (keptCount > 0)
            ResourceEffectHandlers.AdjustLife(context.State.GetPlayer(context.ControllerId), -4 * keptCount, context.Events);
        return true;
    }
}
