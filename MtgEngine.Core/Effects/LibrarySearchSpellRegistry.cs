using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class LibrarySearchSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        RegisterBeseechTheMirror(map);
        RegisterNaturesRhythm(map);
    }

    private static void RegisterBeseechTheMirror(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Beseech the Mirror"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Beseech the Mirror",
            "Sin Bargain: elige una carta de tu biblioteca (va a tu mano)",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, e));
    }

    private static void RegisterNaturesRhythm(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Nature's Rhythm"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Nature's Rhythm",
            $"Elige hasta 1 criatura con valor de maná {i.XValue} o menos (va al campo)",
            LibrarySearchFilterKind.CreatureMaxManaValue, LibrarySearchDestination.BattlefieldUntapped, 1, e,
            maxNumericValue: i.XValue));
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);
}