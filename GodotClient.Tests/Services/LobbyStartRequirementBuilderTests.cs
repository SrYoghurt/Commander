using GodotClient.Services;
using MtgEngine.Core.Lobby;

namespace GodotClient.Tests.Services;

public sealed class LobbyStartRequirementBuilderTests
{
    [Fact]
    public void P27_StartRequirements_ShouldExplainWhichPlayerIsNotReady()
    {
        var players = new[]
        {
            Player("Host", isHost: true, isReady: true),
            Player("Guest", isReady: false)
        };

        Assert.Equal("Esperando a Guest.", LobbyStartRequirementBuilder.Build(true, true, players));
    }

    [Fact]
    public void P27_StartRequirements_ShouldPrioritizeSessionHostAndPlayerCount()
    {
        Assert.Equal("Crea o únete a una sala para iniciar.", LobbyStartRequirementBuilder.Build(false, false, []));
        Assert.Equal("Solo el anfitrión puede iniciar la partida.", LobbyStartRequirementBuilder.Build(true, false, []));
        Assert.Equal("Se necesitan al menos 2 jugadores.", LobbyStartRequirementBuilder.Build(true, true, [Player("Host", isHost: true, isReady: true)]));
    }

    private static LobbyPlayerInfo Player(string name, bool isHost = false, bool isReady = false) => new()
    {
        PeerId = name == "Host" ? 1 : 2,
        SeatIndex = name == "Host" ? 0 : 1,
        PlayerName = name,
        IsHost = isHost,
        CardsReady = true,
        IsReadyToPlay = isReady
    };
}