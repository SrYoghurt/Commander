using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

/// <summary>
/// Entrada de jugador y mazo para inicializar una partida de Commander.
/// </summary>
public sealed record PlayerDeckSetup(string PlayerName, DeckList Deck);

/// <summary>
/// Construye un <see cref="GameState"/> inicial de 2 a 4 jugadores a partir de sus mazos y el catálogo.
/// </summary>
public static class GameStateFactory
{
    public const int OpeningHandSize = 7;

    public static GameState CreateCommanderMatch(
        IReadOnlyList<PlayerDeckSetup> setups,
        CardCatalog catalog,
        Random? rng = null,
        bool drawOpeningHands = true)
    {
        ArgumentNullException.ThrowIfNull(setups);
        ArgumentNullException.ThrowIfNull(catalog);
        if (setups.Count is < GameState.MinPlayerCount or > GameState.MaxPlayerCount)
        {
            throw new ArgumentException($"Se requieren entre {GameState.MinPlayerCount} y {GameState.MaxPlayerCount} mazos.", nameof(setups));
        }

        var players = setups.Select((s, index) => new PlayerState(index, s.PlayerName)).ToList();
        var state = new GameState(players);
        var random = rng ?? new Random();

        for (var i = 0; i < setups.Count; i++)
        {
            PopulatePlayerCards(state, players[i], setups[i].Deck, catalog);
            ShuffleList(players[i].Library, random);
            if (drawOpeningHands)
            {
                DrawInitialCards(state, players[i], OpeningHandSize);
            }
        }

        return state;
    }

    private static void PopulatePlayerCards(GameState state, PlayerState player, DeckList deck, CardCatalog catalog)
    {
        foreach (var commanderEntry in deck.Commanders)
        {
            var def = ResolveDefinition(catalog, commanderEntry.CardName);
            for (var q = 0; q < commanderEntry.Quantity; q++)
            {
                var card = state.CreateCardInstance(def, player.PlayerId, Zone.Command, isCommander: true);
                player.CommanderIds.Add(card.InstanceId);
            }
        }

        foreach (var mainEntry in deck.Mainboard)
        {
            var def = ResolveDefinition(catalog, mainEntry.CardName);
            for (var q = 0; q < mainEntry.Quantity; q++)
            {
                state.CreateCardInstance(def, player.PlayerId, Zone.Library);
            }
        }
    }

    private static CardDefinition ResolveDefinition(CardCatalog catalog, string cardName)
    {
        if (catalog.TryGetByName(cardName, out var definition) && definition is not null)
        {
            return definition;
        }

        throw new KeyNotFoundException($"No se encontró '{cardName}' en el catálogo local.");
    }

    private static void ShuffleList(List<int> ids, Random rng)
    {
        for (var i = ids.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (ids[i], ids[j]) = (ids[j], ids[i]);
        }
    }

    private static void DrawInitialCards(GameState state, PlayerState player, int count)
    {
        var toDraw = Math.Min(count, player.Library.Count);
        for (var i = 0; i < toDraw; i++)
        {
            var topCardId = player.Library[^1];
            state.MoveCardZone(topCardId, Zone.Hand);
        }
    }
}
