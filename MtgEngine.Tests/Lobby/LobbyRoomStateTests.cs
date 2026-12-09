using MtgEngine.Core.Lobby;

namespace MtgEngine.Tests.Lobby;

public sealed class LobbyRoomStateTests
{
    [Fact]
    public void TryAddPlayer_ShouldAssignSequentialSeatsUpToFourAndRejectFifth()
    {
        var room = new LobbyRoomState();

        Assert.True(room.TryAddPlayer(1, "Host", isHost: true));
        Assert.True(room.TryAddPlayer(10, "Amigo 2", isHost: false));
        Assert.True(room.TryAddPlayer(20, "Amigo 3", isHost: false));
        Assert.True(room.TryAddPlayer(30, "Amigo 4", isHost: false));
        Assert.False(room.TryAddPlayer(40, "Extra", isHost: false));

        var players = room.GetOrderedPlayers();
        Assert.Equal(4, players.Count);
        Assert.Equal([0, 1, 2, 3], players.Select(p => p.SeatIndex).ToArray());
        Assert.True(players[0].IsHost);
    }

    [Fact]
    public void RemovePlayer_ShouldFreeSeatForNextJoiner()
    {
        var room = new LobbyRoomState();
        room.TryAddPlayer(1, "Host", isHost: true);
        room.TryAddPlayer(10, "Amigo 2", isHost: false);
        room.TryAddPlayer(20, "Amigo 3", isHost: false);

        Assert.True(room.RemovePlayer(10));
        Assert.True(room.TryAddPlayer(99, "Nuevo", isHost: false));

        var players = room.GetOrderedPlayers();
        Assert.Equal(3, players.Count);
        Assert.Equal(1, players.Single(p => p.PeerId == 99).SeatIndex);
    }

    [Fact]
    public void TrySetReady_ShouldRequireCardsReadyBeforeMarkingReadyToPlay()
    {
        var room = new LobbyRoomState();
        room.TryAddPlayer(1, "Host", isHost: true);

        Assert.True(room.TrySetReady(1, true));
        Assert.False(room.GetOrderedPlayers()[0].IsReadyToPlay);

        room.TryUpdateSelection(1, new LobbyDeckSelection(
            "Player One",
            "Korvold.txt",
            ["Korvold, Fae-Cursed King"],
            ["images/korvold.jpg"],
            100,
            CardsReady: true));

        Assert.True(room.TrySetReady(1, true));
        var player = room.GetOrderedPlayers()[0];
        Assert.True(player.IsReadyToPlay);
        Assert.Equal("Player One", player.PlayerName);
        Assert.Equal(["Korvold, Fae-Cursed King"], player.CommanderNames);
    }

    [Fact]
    public void CanStartFourPlayerMatch_ShouldBeTrueOnlyWhenFourPlayersHaveValidDecksAndReadyStatus()
    {
        var room = new LobbyRoomState();
        for (var i = 1; i <= 4; i++)
        {
            room.TryAddPlayer(i, $"P{i}", isHost: i == 1);
            room.TryUpdateSelection(i, new LobbyDeckSelection(
                $"Jugador {i}",
                $"Deck{i}.txt",
                [$"Cmdr {i}"],
                [$"images/cmdr{i}.jpg"],
                100,
                CardsReady: true));
            room.TrySetReady(i, true);
        }

        Assert.True(room.CanStartFourPlayerMatch());

        room.TrySetReady(3, false);
        Assert.False(room.CanStartFourPlayerMatch());
    }

    [Fact]
    public void CanStartMatch_ShouldAllowTwoThreeOrFourReadyPlayersAndRejectOne()
    {
        var room = new LobbyRoomState();
        AddReadyPlayer(room, 1, isHost: true);
        Assert.False(room.CanStartMatch());

        AddReadyPlayer(room, 2, isHost: false);
        Assert.True(room.CanStartMatch());

        AddReadyPlayer(room, 3, isHost: false);
        Assert.True(room.CanStartMatch());

        AddReadyPlayer(room, 4, isHost: false);
        Assert.True(room.CanStartMatch());
    }

    private static void AddReadyPlayer(LobbyRoomState room, int peerId, bool isHost)
    {
        room.TryAddPlayer(peerId, $"P{peerId}", isHost);
        room.TryUpdateSelection(peerId, new LobbyDeckSelection(
            $"Jugador {peerId}",
            $"Deck{peerId}.txt",
            [$"Cmdr {peerId}"],
            [$"images/cmdr{peerId}.jpg"],
            100,
            CardsReady: true));
        room.TrySetReady(peerId, true);
    }

    [Fact]
    public void LobbyJsonSerializer_ShouldRoundTripPlayersAndSelection()
    {
        var selection = new LobbyDeckSelection(
            "Ana",
            "Kuja.txt",
            ["Kuja, Genome Sorcerer"],
            ["images/kuja.jpg"],
            100,
            CardsReady: true);

        var selectionJson = LobbyJsonSerializer.SerializeSelection(selection);
        var restoredSelection = LobbyJsonSerializer.DeserializeSelection(selectionJson);
        Assert.NotNull(restoredSelection);
        Assert.Equal("Ana", restoredSelection.PlayerName);
        Assert.Equal(["Kuja, Genome Sorcerer"], restoredSelection.CommanderNames);

        var room = new LobbyRoomState();
        room.TryAddPlayer(1, "Host", isHost: true);
        room.TryUpdateSelection(1, selection);

        var playersJson = LobbyJsonSerializer.SerializePlayers(room.GetOrderedPlayers());
        var restoredPlayers = LobbyJsonSerializer.DeserializePlayers(playersJson);
        Assert.Single(restoredPlayers);
        Assert.Equal("Kuja.txt", restoredPlayers[0].DeckName);
    }

    [Fact]
    public void TryUpdateSelection_ShouldBlockReadyAndStartWhenProtocolOrCatalogDiffersFromHost()
    {
        var room = new LobbyRoomState();
        room.TryAddPlayer(1, "Host", isHost: true);
        room.TryAddPlayer(2, "Guest", isHost: false);

        room.TryUpdateSelection(1, new LobbyDeckSelection("Host", "Deck1.txt", ["Korvold"], [], 100, true, "1.1", "abc123def456"));
        room.TrySetReady(1, true);

        // Protocolo distinto -> incompatible y no puede marcarse listo
        room.TryUpdateSelection(2, new LobbyDeckSelection("Guest", "Deck2.txt", ["Kuja"], [], 100, true, "1.0", "abc123def456"));
        room.TrySetReady(2, true);
        var guest = room.GetOrderedPlayers().Single(p => p.PeerId == 2);
        Assert.False(guest.IsVersionCompatible);
        Assert.Contains("Versión distinta", guest.CompatibilityWarning);
        Assert.False(guest.IsReadyToPlay);
        Assert.False(room.CanStartMatch());

        // Catálogo distinto -> incompatible
        room.TryUpdateSelection(2, new LobbyDeckSelection("Guest", "Deck2.txt", ["Kuja"], [], 100, true, "1.1", "ffffff000000"));
        guest = room.GetOrderedPlayers().Single(p => p.PeerId == 2);
        Assert.False(guest.IsVersionCompatible);
        Assert.Contains("Catálogo distinto", guest.CompatibilityWarning);
        Assert.False(room.CanStartMatch());

        // Misma versión y catálogo -> compatible y listo para iniciar
        room.TryUpdateSelection(2, new LobbyDeckSelection("Guest", "Deck2.txt", ["Kuja"], [], 100, true, "1.1", "abc123def456"));
        room.TrySetReady(2, true);
        guest = room.GetOrderedPlayers().Single(p => p.PeerId == 2);
        Assert.True(guest.IsVersionCompatible);
        Assert.True(guest.IsReadyToPlay);
        Assert.True(room.CanStartMatch());
    }
}
