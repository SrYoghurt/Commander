using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableActionPromptStateExileTests
{
    [Fact]
    public void PlayableExiledSpell_ShouldCreateCastAction()
    {
        var card = ExiledCard(1);
        var prompts = new TableActionPromptState();

        var handled = prompts.TryResolveCardClick(StateWithPlayableExile(card), card, out var action);

        Assert.True(handled);
        Assert.Equal(new CastSpellAction(0, card.InstanceId), action);
    }

    [Fact]
    public void PlayableExiledSpellWithTarget_ShouldKeepPromptAndResolveTarget()
    {
        var card = ExiledCard(1) with { RequiredTargetKind = TargetKind.Player };
        var state = StateWithPlayableExile(card);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);

        prompts.Sync(state);
        var cast = Assert.IsType<CastSpellAction>(prompts.SelectExplicitTarget(0, 1));

        Assert.Equal(card.InstanceId, cast.CardInstanceId);
        Assert.Equal(new[] { 1 }, cast.TargetIds);
    }

    [Fact]
    public void PlayableExiledLand_ShouldCreatePlayLandAction()
    {
        var card = ExiledCard(1) with { TypeLine = "Basic Land — Mountain" };
        var prompts = new TableActionPromptState();

        var handled = prompts.TryResolveCardClick(StateWithPlayableExile(card), card, out var action);

        Assert.True(handled);
        Assert.Equal(new PlayLandAction(0, card.InstanceId), action);
    }

    [Fact]
    public void PlayableExiledShockland_ShouldKeepOptionalPaymentPrompt()
    {
        var card = ExiledCard(1) with
        {
            TypeLine = "Land",
            HasOptionalPayLifeOnEnter = true
        };
        var state = StateWithPlayableExile(card);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);

        prompts.Sync(state);
        Assert.Same(card, prompts.PendingShockland);
        Assert.Equal(new PlayLandAction(0, card.InstanceId, PayLifeToEnterUntapped: true), prompts.SelectShocklandPayment(0, true));
    }

    [Fact]
    public void ExiledCardWithoutViewerPermission_ShouldNotBeHandledAsPlayable()
    {
        var card = ExiledCard(1);
        var prompts = new TableActionPromptState();

        var handled = prompts.TryResolveCardClick(StateWithPlayableExile(), card, out var action);

        Assert.False(handled);
        Assert.Null(action);
    }

    private static CardView ExiledCard(int instanceId) => new()
    {
        InstanceId = instanceId,
        Name = "Exiled spell",
        TypeLine = "Instant",
        OwnerId = 2,
        CurrentZone = Zone.Exile
    };

    private static PlayerViewState StateWithPlayableExile(params CardView[] cards) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 }],
        ViewerPlayableExile = cards
    };
}