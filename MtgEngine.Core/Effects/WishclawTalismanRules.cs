using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class WishclawTalismanRules
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        // P-24: conserva los contadores Wish como coste y transfiere el control tras la búsqueda.
        map["Wishclaw Talisman"] =
        [
            new ActivatedAbilityDefinition(0, "{1}, {T}, quitar un contador de deseo: buscar una carta y un oponente gana el control",
                ManaCost: "{1}", RequiresTap: true, CounterCostType: CounterType.Wish, CounterCostAmount: 1,
                ExtraValidator: ValidateActiveTurn, Resolve: ResolveWishclaw)
        ];
    }

    public static void InitializeCounters(CardInstance card)
    {
        if (card.Definition.Name.Equals("Wishclaw Talisman", StringComparison.OrdinalIgnoreCase))
            card.Counters[CounterType.Wish] = 3;
    }

    private static string? ValidateActiveTurn(GameState state, CardInstance card) =>
        state.Players[state.ActivePlayerIndex].PlayerId == card.ControllerId
            ? null
            : "Esta habilidad solo puede activarse durante tu turno.";

    private static void ResolveWishclaw(GameState state, StackItem item, ManaColor? _, List<GameEvent> events) =>
        LibrarySearchManager.QueueSearch(state, item.ControllerId, "Wishclaw Talisman",
            "Elige una carta de tu biblioteca para poner en tu mano",
            LibrarySearchFilterKind.AnyCard, LibrarySearchDestination.Hand, 1, events,
            controlTransferPermanentId: item.SourceInstanceId);
}