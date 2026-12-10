using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableActionPromptStateExileTests
{
    [Fact]
    public void P27_PlayableExiledSpell_ShouldOpenCardAnchoredCastMenu()
    {
        var card = ExiledCard(1);
        var prompts = new TableActionPromptState();

        var handled = prompts.TryResolveCardClick(StateWithPlayableExile(card), card, out var action);

        Assert.True(handled);
        Assert.Null(action);
        Assert.True(prompts.HasPendingPrompt);
        Assert.Contains("Lanzar normalmente", Assert.Single(ActionPromptOptionBuilder.Build(StateWithPlayableExile(card), prompts).Options).Text);
    }

    [Fact]
    public void PlayableExiledSpellWithTarget_ShouldKeepPromptAndResolveTarget()
    {
        var card = ExiledCard(1) with { RequiredTargetKind = TargetKind.Player };
        var state = StateWithPlayableExile(card);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);
        Assert.Null(Assert.Single(ActionPromptOptionBuilder.Build(state, prompts).Options).Execute());

        prompts.Sync(state);
        var cast = Assert.IsType<CastSpellAction>(prompts.SelectExplicitTarget(0, 1));

        Assert.Equal(card.InstanceId, cast.CardInstanceId);
        Assert.Equal(new[] { 1 }, cast.TargetIds);
    }

    [Fact]
    public void P27_PlayableExiledLand_ShouldOfferPlayLandAction()
    {
        var card = ExiledCard(1) with { TypeLine = "Basic Land — Mountain" };
        var prompts = new TableActionPromptState();

        var handled = prompts.TryResolveCardClick(StateWithPlayableExile(card), card, out var action);

        Assert.True(handled);
        Assert.Null(action);
        Assert.True(prompts.HasPendingPrompt);
        Assert.IsType<PlayLandAction>(Assert.Single(ActionPromptOptionBuilder.Build(StateWithPlayableExile(card), prompts).Options).Execute());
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
        Assert.Null(Assert.Single(ActionPromptOptionBuilder.Build(state, prompts).Options).Execute());

        prompts.Sync(state);
        Assert.Same(card, prompts.PendingShockland);
        Assert.Equal(new PlayLandAction(0, card.InstanceId, PayLifeToEnterUntapped: true), prompts.SelectShocklandPayment(0, true));
    }

    [Fact]
    public void P27_PlayableExiledSpellWithAlternativeCost_ShouldOfferBothCostOptions()
    {
        var card = ExiledCard(1) with
        {
            AlternativeCost = new SpellAlternativeCostDefinition("", LifeCost: 1,
                CardPaymentKind: SpellAlternativeCostCardPaymentKind.ExileFromHand)
        };
        var state = StateWithPlayableExile(card);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out _));

        var options = ActionPromptOptionBuilder.Build(state, prompts).Options;
        Assert.Equal(2, options.Count);
        Assert.Contains(options, option => option.Text.Contains("Lanzar normalmente", StringComparison.Ordinal));
        Assert.Contains(options, option => option.Text.Contains("alternativo", StringComparison.OrdinalIgnoreCase));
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