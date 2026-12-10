using GodotClient.Services;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class CardActionPromptContextTests
{
    [Fact]
    public void P27_UnaffordableSpell_ShouldOpenCardMenuWithDisabledCastOption()
    {
        var card = Card(1, "Force of Will", Zone.Hand) with
        {
            ManaCost = "{3}{U}{U}",
            CanAffordWithAutoTap = false
        };
        var state = StateWith(hand: [card]);
        var prompt = new TableActionPromptState();

        Assert.True(prompt.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);
        Assert.Same(card, prompt.PendingHandMenu);

        var option = Assert.Single(ActionPromptOptionBuilder.Build(state, prompt).Options);
        Assert.True(option.Disabled);
        Assert.Contains("Lanzar", option.Text);
    }

    [Fact]
    public void P27_SingleColorManaSource_ShouldOpenPromptInsteadOfTappingImmediately()
    {
        var source = Card(1, "Plains", Zone.Battlefield) with
        {
            AvailableTapManaColors = [ManaColor.White]
        };
        var state = StateWith(battlefield: [source]);
        var prompt = new TableActionPromptState();

        Assert.True(prompt.TryResolveCardClick(state, source, out var action));

        Assert.Null(action);
        Assert.Same(source, prompt.PendingManaSource);
        var option = Assert.Single(ActionPromptOptionBuilder.Build(state, prompt).Options);
        Assert.True(option.ManaSymbolOnly);
        Assert.DoesNotContain("Agregar", option.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void P27_UnaffordableActivatedAbility_ShouldRemainVisibleAsDisabledCardOption()
    {
        var source = Card(1, "Utility Creature", Zone.Battlefield) with
        {
            AvailableAbilities = [new ActivatedAbilityView(0, "{5}: Draw a card", TargetKind.None, false, false)]
        };
        var state = StateWith(battlefield: [source]);
        var prompt = new TableActionPromptState();

        Assert.True(prompt.TryResolveCardClick(state, source, out _));

        var option = Assert.Single(ActionPromptOptionBuilder.Build(state, prompt).Options);
        Assert.True(option.Disabled);
        Assert.Contains("Draw a card", option.Text);
    }

    private static CardView Card(int id, string name, Zone zone) => new()
    {
        InstanceId = id,
        Name = name,
        TypeLine = zone == Zone.Battlefield ? "Creature" : "Instant",
        OwnerId = 0,
        ControllerId = 0,
        CurrentZone = zone
    };

    private static PlayerViewState StateWith(
        IReadOnlyList<CardView>? hand = null,
        IReadOnlyList<CardView>? battlefield = null) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerHand = hand ?? [],
        Battlefield = battlefield ?? [],
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 }]
    };
}