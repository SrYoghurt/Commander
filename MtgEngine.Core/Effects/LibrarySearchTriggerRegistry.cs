using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class LibrarySearchTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Archaeomancer's Map"] =
        [
            new("archaeomancers_map_etb", TriggerKind.EntersBattlefield,
                "Al entrar: buscar hasta dos Plains básicas a la mano",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent entered && entered.PermanentId == self.InstanceId,
                (s, item, events) => LibrarySearchManager.QueueSearch(
                    s, item.ControllerId, "Archaeomancer's Map",
                    "Elige hasta dos cartas Plains básicas (van a tu mano)",
                    LibrarySearchFilterKind.BasicLandWithSubtypes, LibrarySearchDestination.Hand, 2, events,
                    allowedSubtypes: ["Plains"])),
            new("archaeomancers_map_opponent_landfall", TriggerKind.Landfall,
                "Un oponente con más tierras que tú juega una tierra: puedes poner una tierra de tu mano en el campo",
                ShouldOfferLandFromHand,
                (s, item, events) => CardChoiceManager.Queue(
                    s, item.ControllerId, "Archaeomancer's Map",
                    "Puedes poner una carta de tierra de tu mano en el campo de batalla",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Land"]),
                    CardChoiceOperation.ReturnToBattlefield, 0, 1, events))
        ];
    }

    private static bool ShouldOfferLandFromHand(GameState state, CardInstance self, GameEvent gameEvent)
    {
        if (gameEvent is not PermanentEnteredBattlefieldEvent entered
            || entered.ControllerId == self.ControllerId
            || !state.Cards.TryGetValue(entered.PermanentId, out var land)
            || !CardFaceHelper.IsLand(land))
            return false;

        var opponentLands = state.Battlefield.Count(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == entered.ControllerId && CardFaceHelper.IsLand(permanent);
        });
        var controllerLands = state.Battlefield.Count(id =>
        {
            var permanent = state.GetCard(id);
            return permanent.ControllerId == self.ControllerId && CardFaceHelper.IsLand(permanent);
        });
        return opponentLands > controllerLands;
    }
}