using MtgEngine.Core.Cards;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.State;

public sealed class GameStateTests
{
    [Fact]
    public void CreateCommanderMatch_ShouldInitializeFourPlayersCommandZoneAndOpeningHands()
    {
        var (setups, catalog) = BuildFourPlayerTestSetups();

        var stateA = GameStateFactory.CreateCommanderMatch(setups, catalog, new Random(42));
        var stateB = GameStateFactory.CreateCommanderMatch(setups, catalog, new Random(42));

        Assert.Equal(4, stateA.Players.Count);
        foreach (var player in stateA.Players)
        {
            Assert.Equal(PlayerState.StartingLife, player.Life);
            Assert.Single(player.CommandZone);
            Assert.Single(player.CommanderIds);
            Assert.Equal(7, player.Hand.Count);
            Assert.Equal(92, player.Library.Count);
        }

        // Misma semilla debe producir exactamente el mismo orden de biblioteca y mano
        Assert.Equal(stateA.Players[0].Hand, stateB.Players[0].Hand);
        Assert.Equal(stateA.Players[0].Library, stateB.Players[0].Library);
    }

    [Fact]
    public void MoveCardZone_ShouldResetPermanentStateAndReturnToOwnersGraveyard()
    {
        var (setups, catalog) = BuildFourPlayerTestSetups();
        var state = GameStateFactory.CreateCommanderMatch(setups, catalog, new Random(7), drawOpeningHands: false);
        var cardId = state.Players[0].Library[0];
        var auraId = state.Players[1].Library[0];

        state.MoveCardZone(cardId, Zone.Battlefield);
        state.MoveCardZone(auraId, Zone.Battlefield);

        var card = state.GetCard(cardId);
        var aura = state.GetCard(auraId);
        card.ControllerId = 2; // Controlado por otro jugador
        card.IsTapped = true;
        card.DamageMarked = 4;
        card.Counters[CounterType.PlusOnePlusOne] = 3;
        aura.AttachedToId = cardId;
        card.Attachments.Add(auraId);

        state.MoveCardZone(cardId, Zone.Graveyard);

        Assert.Equal(Zone.Graveyard, card.CurrentZone);
        Assert.Equal(0, card.ControllerId);
        Assert.False(card.IsTapped);
        Assert.Equal(0, card.DamageMarked);
        Assert.Empty(card.Counters);
        Assert.Empty(card.Attachments);
        Assert.Null(aura.AttachedToId);
        Assert.Contains(cardId, state.Players[0].Graveyard);
        Assert.DoesNotContain(cardId, state.Battlefield);
        Assert.DoesNotContain(cardId, state.Players[2].Graveyard);
    }

    [Fact]
    public void PlayerState_ShouldTrackCommanderTaxAndLethalCommanderDamage()
    {
        var player = new PlayerState(0, "Player One");
        const int commanderId = 101;

        Assert.Equal(0, player.GetCommanderTax(commanderId));
        player.IncrementCommanderCastCount(commanderId);
        player.IncrementCommanderCastCount(commanderId);
        Assert.Equal(4, player.GetCommanderTax(commanderId));

        player.RecordCommanderDamage(commanderId, 15);
        Assert.False(player.HasLethalCommanderDamage());

        player.RecordCommanderDamage(commanderId, 6);
        Assert.True(player.HasLethalCommanderDamage());
    }

    [Fact]
    public void Clone_ShouldCreateIsolatedSnapshotForUndo()
    {
        var (setups, catalog) = BuildFourPlayerTestSetups();
        var original = GameStateFactory.CreateCommanderMatch(setups, catalog, new Random(1));
        var cardId = original.Players[0].Hand[0];
        original.MoveCardZone(cardId, Zone.Battlefield);
        original.GetCard(cardId).Counters[CounterType.PlusOnePlusOne] = 2;
        original.Players[0].ManaPool.Add(ManaColor.Green, 2);

        var snapshot = original.Clone();

        // Mutar el estado original tras el snapshot
        original.TurnNumber = 5;
        original.Players[0].Life = 12;
        original.Players[0].ManaPool.Empty();
        original.GetCard(cardId).Counters[CounterType.PlusOnePlusOne] = 99;
        original.MoveCardZone(cardId, Zone.Exile);

        Assert.Equal(1, snapshot.TurnNumber);
        Assert.Equal(40, snapshot.Players[0].Life);
        Assert.Equal(2, snapshot.Players[0].ManaPool.Green);
        Assert.Equal(Zone.Battlefield, snapshot.GetCard(cardId).CurrentZone);
        Assert.Equal(2, snapshot.GetCard(cardId).Counters[CounterType.PlusOnePlusOne]);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void CreateCommanderMatch_ShouldSupportTwoAndThreePlayers(int playerCount)
    {
        var (setups, catalog) = BuildFourPlayerTestSetups();

        var state = GameStateFactory.CreateCommanderMatch(
            setups.Take(playerCount).ToArray(),
            catalog,
            new Random(99));

        Assert.Equal(playerCount, state.Players.Count);
        Assert.All(state.Players, player =>
        {
            Assert.Equal(40, player.Life);
            Assert.Equal(7, player.Hand.Count);
            Assert.Single(player.CommanderIds);
        });
    }

    [Fact]
    public void CreateCommanderMatch_ShouldRejectSinglePlayer()
    {
        var (setups, catalog) = BuildFourPlayerTestSetups();

        Assert.Throws<ArgumentException>(() =>
            GameStateFactory.CreateCommanderMatch(setups.Take(1).ToArray(), catalog, new Random(99)));
    }

    private static (IReadOnlyList<PlayerDeckSetup> Setups, CardCatalog Catalog) BuildFourPlayerTestSetups()
    {
        var commanderDef = CreateDefinition("cmdr", "Sol Ring Commander", "Creature");
        var forestDef = CreateDefinition("forest", "Forest", "Basic Land — Forest");
        var catalog = new CardCatalog([commanderDef, forestDef]);

        var setups = Enumerable.Range(1, 4)
            .Select(i => new PlayerDeckSetup(
                $"Jugador {i}",
                new DeckList(
                    $"Deck {i}",
                    [new DeckEntry(1, commanderDef.Name)],
                    [new DeckEntry(99, forestDef.Name)],
                    [],
                    [])))
            .ToArray();

        return (setups, catalog);
    }

    private static CardDefinition CreateDefinition(string id, string name, string typeLine) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = typeLine
    };
}
