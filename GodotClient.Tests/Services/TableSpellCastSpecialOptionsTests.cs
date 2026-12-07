using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableSpellCastSpecialOptionsTests
{
    [Fact]
    public void PendingOptionChoice_ShouldCreateResolveActionsForEachOption()
    {
        var state = StateWith() with { PendingOptionChoice = new PendingOptionChoiceView(17, "Tireless Provisioner", "Elige un token", ["Food", "Treasure"]) };

        var prompt = PendingOptionPromptBuilder.Build(state, state.PendingOptionChoice);

        Assert.Equal("Tireless Provisioner: Elige un token", prompt.Title);
        Assert.Equal(new[] { "Food", "Treasure" }, prompt.Options.Select(option => option.Text));
        Assert.Equal(new ResolveOptionChoiceAction(0, 17, 0), prompt.Options[0].Execute());
        Assert.Equal(new ResolveOptionChoiceAction(0, 17, 1), prompt.Options[1].Execute());
    }

    [Fact]
    public void HazelManaAbility_ShouldCollectOneColorPerControlledToken()
    {
        var hazel = BattlefieldCreature(20, 0) with
        {
            Name = "Hazel of the Rootbloom",
            AvailableAbilities =
            [
                new ActivatedAbilityView(0, "Add X mana", TargetKind.None, true, true,
                    ManaChoiceCount: 2, UsesManaChoiceDistribution: true)
            ]
        };
        var state = StateWith(hazel);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, hazel, out _));
        Assert.Null(prompts.SelectAbility(0, 0));
        var firstPrompt = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Equal("Elige color 1 de 2 para Hazel of the Rootbloom", firstPrompt.Title);
        Assert.Null(firstPrompt.Options.Single(option => option.AccentMana == ManaColor.Red).Execute());

        var secondPrompt = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Equal("Elige color 2 de 2 para Hazel of the Rootbloom", secondPrompt.Title);
        var action = Assert.IsType<ActivateAbilityAction>(
            secondPrompt.Options.Single(option => option.AccentMana == ManaColor.Green).Execute());

        Assert.Equal(new[] { ManaColor.Red, ManaColor.Green }, action.ManaChoices);
        Assert.Null(action.ManaChoice);
    }

    [Fact]
    public void Gift_ShouldAskForRecipientAndIncludeItInCastAction()
    {
        var card = HandSpell(1) with { OracleText = "Gift a card. Draw two cards." };
        var state = StateWith(battlefield: []);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);
        Assert.True(prompts.SpellCast.NeedsCastOption);
        Assert.Null(prompts.SpellCast.SelectCastOption(0, CastOptionKind.Gift));
        Assert.True(prompts.SpellCast.NeedsGiftRecipient);

        var recipient = Assert.Single(SpellCastPromptBuilder.Build(state, prompts).Options);
        Assert.Equal("Opponent", recipient.Text);
        var cast = Assert.IsType<CastSpellAction>(recipient.Execute());

        Assert.Equal(CastOptionKind.Gift, cast.CastOption);
        Assert.Equal(1, cast.GiftRecipientPlayerId);
    }

    [Fact]
    public void Adventure_ShouldOfferBackFaceAndSendAdventureCastOption()
    {
        var card = HandSpell(1) with
        {
            BackFace = new CardFaceView("Fetch Quest", "{5}{G}{G}", "Sorcery — Adventure", "Mill seven cards.", 0, 0, "")
        };
        var state = StateWith(battlefield: []);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out _));
        var options = SpellCastPromptBuilder.Build(state, prompts).Options;
        Assert.Contains(options, option => option.Text == "Lanzar Adventure: Fetch Quest");

        var cast = Assert.IsType<CastSpellAction>(prompts.SpellCast.SelectCastOption(0, CastOptionKind.Adventure));

        Assert.Equal(CastOptionKind.Adventure, cast.CastOption);
        Assert.Equal(card.InstanceId, cast.CardInstanceId);
    }

    [Fact]
    public void Room_ShouldOfferBackFaceAndSendRoomBackHalfCastOption()
    {
        var card = HandSpell(1) with
        {
            TypeLine = "Enchantment — Room",
            BackFace = new CardFaceView("Torture Pit", "{3}{R}", "Enchantment — Room", "", 0, 0, "")
        };
        var state = StateWith(battlefield: []);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out _));
        var options = SpellCastPromptBuilder.Build(state, prompts).Options;
        Assert.Contains(options, option => option.Text == "Lanzar cara Room: Torture Pit");

        var cast = Assert.IsType<CastSpellAction>(prompts.SpellCast.SelectCastOption(0, CastOptionKind.RoomBackHalf));

        Assert.Equal(CastOptionKind.RoomBackHalf, cast.CastOption);
    }

    [Fact]
    public void Convoke_ShouldAllowSelectingCreaturesAndIncludeThemInCastAction()
    {
        var card = HandSpell(1) with { OracleText = "Convoke. Draw a card." };
        var creature = BattlefieldCreature(20, 0);
        var state = StateWith(creature);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var action));
        Assert.Null(action);
        Assert.True(prompts.SpellCast.NeedsConvoke);
        Assert.Null(prompts.SpellCast.ToggleConvokeCreature(state, creature.InstanceId));

        var cast = Assert.IsType<CastSpellAction>(prompts.SpellCast.ConfirmConvoke(0));

        Assert.Equal(new[] { creature.InstanceId }, cast.ConvokeCreatureIds);
    }

    [Fact]
    public void Convoke_ShouldRejectTappedOrOpponentCreatures()
    {
        var card = HandSpell(1) with { OracleText = "Convoke." };
        var tappedCreature = BattlefieldCreature(20, 0) with { IsTapped = true };
        var opponentCreature = BattlefieldCreature(21, 1);
        var state = StateWith(tappedCreature, opponentCreature);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out _));

        Assert.Null(prompts.SpellCast.ToggleConvokeCreature(state, tappedCreature.InstanceId));
        Assert.Null(prompts.SpellCast.ToggleConvokeCreature(state, opponentCreature.InstanceId));
        Assert.Empty(prompts.SpellCast.Current!.ChosenConvokeCreatureIds ?? []);
    }

    [Fact]
    public void ExplorationBroodshipGraveyardCast_ShouldPromptToSacrificeAControlledLand()
    {
        var card = HandSpell(1) with
        {
            Name = "Graveyard Artifact",
            TypeLine = "Artifact",
            CurrentZone = Zone.Graveyard,
            GraveyardCastPermissions =
            [
                new GraveyardCastPermissionView("Exploration Broodship", CastOptionKind.ExplorationBroodship,
                    SpellAdditionalCostKind.SacrificeLand)
            ]
        };
        var land = BattlefieldCreature(20, 0) with { Name = "Forest", TypeLine = "Basic Land — Forest" };
        var state = StateWith(land) with
        {
            Players =
            [
                new PlayerPublicView { PlayerId = 0, Name = "Local", Graveyard = [card] },
                new PlayerPublicView { PlayerId = 1, Name = "Opponent" }
            ]
        };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, card, out var menuAction));
        Assert.Null(menuAction);
        var menu = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Contains(menu.Options, option => option.Text.Contains("Exploration Broodship", StringComparison.Ordinal));
        Assert.Null(menu.Options.Single().Execute());
        Assert.True(prompts.SpellCast.NeedsCostCard);

        var costPrompt = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.Contains("sacrificar", costPrompt.Title, StringComparison.OrdinalIgnoreCase);
        Assert.True(prompts.TryResolveCardClick(state, land, out var castAction));
        var cast = Assert.IsType<CastSpellAction>(castAction);

        Assert.Equal(CastOptionKind.ExplorationBroodship, cast.CastOption);
        Assert.Equal(land.InstanceId, cast.AdditionalCostCardId);
    }

    private static CardView HandSpell(int instanceId) => new()
    {
        InstanceId = instanceId,
        Name = "Test spell",
        TypeLine = "Sorcery",
        OwnerId = 0,
        ControllerId = 0,
        CurrentZone = Zone.Hand
    };

    private static CardView BattlefieldCreature(int instanceId, int controllerId) => new()
    {
        InstanceId = instanceId,
        Name = $"Creature {instanceId}",
        TypeLine = "Creature — Human",
        ControllerId = controllerId,
        OwnerId = controllerId,
        CurrentZone = Zone.Battlefield
    };

    private static PlayerViewState StateWith(params CardView[] battlefield) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Players =
        [
            new PlayerPublicView { PlayerId = 0, Name = "Local" },
            new PlayerPublicView { PlayerId = 1, Name = "Opponent" }
        ],
        Battlefield = battlefield
    };
}