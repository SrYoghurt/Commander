using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class ModalDoubleFacedLandPromptTests
{
    [Fact]
    public void P27_ModalDfc_ShouldOfferFrontSpellAndBackLandAsSeparateActions()
    {
        var card = new CardView
        {
            InstanceId = 1,
            Name = "Malakir Rebirth // Malakir Mire",
            TypeLine = "Instant",
            OwnerId = 0,
            ControllerId = 0,
            CurrentZone = Zone.Hand,
            CanPlayBackFaceAsLand = true,
            BackFace = new CardFaceView("Malakir Mire", string.Empty, "Land", "{T}: Add {B}.", 0, 0, "back.jpg")
        };
        var state = StateWith(card);
        var prompt = new TableActionPromptState();

        Assert.True(prompt.TryResolveCardClick(state, card, out var initialAction));
        Assert.Null(initialAction);
        var options = ActionPromptOptionBuilder.Build(state, prompt).Options;
        Assert.Equal("Lanzar: Malakir Rebirth // Malakir Mire", options[0].Text);
        Assert.Equal("Jugar tierra: Malakir Mire", options[1].Text);
        Assert.IsType<CastSpellAction>(options[0].Execute());

        var landPrompt = new TableActionPromptState();
        Assert.True(landPrompt.TryResolveCardClick(state, card, out _));
        var playLand = Assert.IsType<PlayLandAction>(ActionPromptOptionBuilder.Build(state, landPrompt).Options[1].Execute());

        Assert.True(playLand.PlayBackFace);
    }

    private static PlayerViewState StateWith(CardView card) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerHand = [card],
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players =
        [
            new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 },
            new PlayerPublicView { PlayerId = 1, Name = "Opponent" }
        ]
    };
}