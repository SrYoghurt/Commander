using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class LibrarySearchActivatedAbilityRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        RegisterDemolitionField(map);
        RegisterLilianaOfTheDarkRealms(map);
        WishclawTalismanRules.Register(map);
    }

    private static void RegisterDemolitionField(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Demolition Field"] =
        [
            new(0, "{T}: Agregar {C}", RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Colorless, 1, e)),
            new(1, "{2}, {T}, Sacrificar: Destruir tierra no básica de un oponente y buscar básica",
                ManaCost: "{2}", RequiresTap: true, SacrificeSelf: true, TargetKind: TargetKind.OpponentNonbasicLand,
                Resolve: ResolveDemolitionField)
        ];
    }

    private static void RegisterLilianaOfTheDarkRealms(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Liliana of the Dark Realms"] =
        [
            new(0, "+1: Buscar una carta Swamp y ponerla en tu mano", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => LibrarySearchManager.QueueSearch(
                    s, i.ControllerId, "Liliana of the Dark Realms",
                    "Elige hasta 1 carta Swamp (va a tu mano)",
                    LibrarySearchFilterKind.LandWithSubtypes, LibrarySearchDestination.Hand, 1, e,
                    allowedSubtypes: ["Swamp"]))
        ];
    }

    private static void ResolveDemolitionField(GameState state, StackItem item, ManaColor? _, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)) return;
        var targetControllerId = target.ControllerId;
        InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
        LibrarySearchManager.QueueSearch(state, targetControllerId, "Demolition Field",
            "Puedes buscar una tierra básica (entra al campo), luego baraja",
            LibrarySearchFilterKind.BasicLand, LibrarySearchDestination.BattlefieldUntapped, 1, events,
            allowFailToFind: true);
        LibrarySearchManager.QueueSearch(state, item.ControllerId, "Demolition Field",
            "Puedes buscar una tierra básica (entra al campo), luego baraja",
            LibrarySearchFilterKind.BasicLand, LibrarySearchDestination.BattlefieldUntapped, 1, events,
            allowFailToFind: true);
    }
}