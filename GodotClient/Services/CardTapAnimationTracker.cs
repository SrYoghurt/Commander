using System.Collections.Generic;

namespace GodotClient.Services;

/// <summary>
/// Recuerda el estado de giro previo por instancia para animar transiciones Tap/Untap aunque la carta cambie de fila.
/// </summary>
public static class CardTapAnimationTracker
{
    private static readonly Dictionary<int, bool> LastTappedByInstance = [];

    public static bool ConsumeTransition(int instanceId, bool isTapped)
    {
        var changed = LastTappedByInstance.TryGetValue(instanceId, out var prev) && prev != isTapped;
        LastTappedByInstance[instanceId] = isTapped;
        return changed;
    }

    public static void Reset() => LastTappedByInstance.Clear();
}
