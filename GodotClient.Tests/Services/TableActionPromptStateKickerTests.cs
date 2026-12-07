using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableActionPromptStateKickerTests
{
    [Fact]
    public void ZethiInCommandZone_ShouldPromptMultikickerAndEmitNormalCastWhenChoosingZero()
    {
        var zethi = ZethiView(maxAffordableKicker: 2);
        var state = BuildState(commandZone: [zethi]);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, zethi, out var immediate));
        Assert.Null(immediate);
        Assert.True(prompts.SpellCast.NeedsKicker);

        var content = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Equal(3, content.Options.Count);
        Assert.Equal("Sin Multikicker (0)", content.Options[0].Text);
        Assert.Equal("Multikicker x1", content.Options[1].Text);
        Assert.Equal("Multikicker x2", content.Options[2].Text);

        var action = Assert.IsType<CastSpellAction>(content.Options[0].Execute());
        Assert.Equal(zethi.InstanceId, action.CardInstanceId);
        Assert.Equal(CastOptionKind.Normal, action.CastOption);
        Assert.Equal(0, action.KickerCount);
    }

    [Fact]
    public void ZethiInCommandZone_ShouldEmitKickerOptionWithSelectedCount()
    {
        var zethi = ZethiView(maxAffordableKicker: 3);
        var state = BuildState(commandZone: [zethi]);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, zethi, out _));
        var content = ActionPromptOptionBuilder.Build(state, prompts);

        var action = Assert.IsType<CastSpellAction>(content.Options[2].Execute());
        Assert.Equal(zethi.InstanceId, action.CardInstanceId);
        Assert.Equal(CastOptionKind.Kicker, action.CastOption);
        Assert.Equal(2, action.KickerCount);
    }

    [Fact]
    public void SimpleKickerSpell_ShouldSwitchTargetKindWhenKicked()
    {
        var tearAsunder = new CardView
        {
            InstanceId = 20,
            Name = "Tear Asunder",
            ManaCost = "{1}{G}",
            TypeLine = "Instant",
            OwnerId = 0,
            ControllerId = 0,
            CurrentZone = Zone.Hand,
            HasKicker = true,
            IsMultikicker = false,
            KickerCostText = "{1}{B}",
            MaxAffordableKicker = 1,
            RequiredTargetKind = TargetKind.ArtifactOrEnchantment,
            KickedTargetKind = TargetKind.NonlandPermanent
        };
        var state = BuildState(hand: [tearAsunder]);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, tearAsunder, out var immediate));
        Assert.Null(immediate);
        var content = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Equal(2, content.Options.Count);
        Assert.False(content.Options[1].Disabled);

        Assert.Null(content.Options[1].Execute()); // pasa al paso de objetivo
        Assert.True(prompts.SpellCast.NeedsTarget);
        Assert.Equal(TargetKind.NonlandPermanent, prompts.SpellCast.Current!.EffectiveTargetKind);

        var cast = Assert.IsType<CastSpellAction>(prompts.SelectExplicitTarget(0, 99));
        Assert.Equal(CastOptionKind.Kicker, cast.CastOption);
        Assert.Equal(1, cast.KickerCount);
        Assert.Equal([99], cast.TargetIds);
    }

    private static CardView ZethiView(int maxAffordableKicker) => new()
    {
        InstanceId = 10,
        Name = "Zethi, Arcane Blademaster",
        ManaCost = "{1}{W}{U}",
        TypeLine = "Legendary Creature — Human Soldier",
        OwnerId = 0,
        ControllerId = 0,
        CurrentZone = Zone.Command,
        IsCommander = true,
        HasKicker = true,
        IsMultikicker = true,
        KickerCostText = "{W/U}",
        MaxAffordableKicker = maxAffordableKicker
    };

    private static PlayerViewState BuildState(CardView[]? hand = null, CardView[]? commandZone = null) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        ViewerHand = hand ?? [],
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1, CommandZone = commandZone ?? [] }]
    };
}
