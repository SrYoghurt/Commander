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
    public void P25_AlternativeCost_ShouldPromptForRequiredCardAndSendItSeparately()
    {
        var spell = HandSpell(1) with
        {
            Name = "Alternative spell",
            AlternativeCost = new SpellAlternativeCostDefinition("{1}", LifeCost: 1,
                CardPaymentKind: SpellAlternativeCostCardPaymentKind.ExileFromHand, RequiredCardColor: "U")
        };
        var blueCard = HandSpell(2) with { Name = "Blue card", Colors = ["U"] };
        var state = StateWith() with { ViewerHand = [spell, blueCard] };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, spell, out var initialAction));
        Assert.Null(initialAction);
        var castOptions = SpellCastPromptBuilder.Build(state, prompts).Options;
        Assert.Contains(castOptions, option => option.Text.Contains("coste alternativo", StringComparison.OrdinalIgnoreCase));
        Assert.Null(prompts.SpellCast.SelectCastOption(0, CastOptionKind.Alternative));
        Assert.True(prompts.SpellCast.NeedsCostCard);

        var costPrompt = SpellCastPromptBuilder.Build(state, prompts);
        Assert.Contains(costPrompt.Options, option => option.Text.Contains("Blue card", StringComparison.Ordinal));
        Assert.DoesNotContain(costPrompt.Options, option => option.Text.Contains("Alternative spell", StringComparison.Ordinal));
        Assert.True(prompts.TryResolveCardClick(state, blueCard, out var castAction));

        var cast = Assert.IsType<CastSpellAction>(castAction);
        Assert.Equal(CastOptionKind.Alternative, cast.CastOption);
        Assert.Equal(blueCard.InstanceId, cast.AlternativeCostCardId);
        Assert.Null(cast.AdditionalCostCardId);
    }

    [Fact]
    public void P21_ToxicDeluge_ShouldPromptForLifePaidXAndIncludeItInCastAction()
    {
        var deluge = HandSpell(1) with
        {
            Name = "Toxic Deluge",
            ManaCost = "{2}{B}",
            XCount = 1,
            MaxAffordableX = 12,
            CanAffordWithAutoTap = true
        };
        var state = StateWith() with { ViewerHand = [deluge] };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, deluge, out var initialAction));
        Assert.Null(initialAction);
        Assert.True(prompts.SpellCast.NeedsX);

        var xPrompt = SpellCastPromptBuilder.Build(state, prompts);
        var cast = Assert.IsType<CastSpellAction>(xPrompt.Options.Single(option => option.Text == "X = 6").Execute());

        Assert.Equal(6, cast.XValue);
    }

    [Fact]
    public void P25_AlternativeCostWithMultipleCards_ShouldCollectDistinctCardsAndSendTheFullSelection()
    {
        var spell = HandSpell(1) with
        {
            Name = "Gush",
            AlternativeCost = new("", CardPaymentKind: SpellAlternativeCostCardPaymentKind.ReturnToHand,
                RequiredCardCount: 2, RequiredCardSubtype: "Island")
        };
        var firstIsland = BattlefieldCreature(20, 0) with { Name = "Island A", TypeLine = "Land — Island" };
        var secondIsland = BattlefieldCreature(21, 0) with { Name = "Island B", TypeLine = "Land — Island" };
        var mountain = BattlefieldCreature(22, 0) with { Name = "Mountain", TypeLine = "Land — Mountain" };
        var state = StateWith(firstIsland, secondIsland, mountain) with { ViewerHand = [spell] };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, spell, out _));
        Assert.Null(prompts.SpellCast.SelectCastOption(0, CastOptionKind.Alternative));
        var firstPrompt = SpellCastPromptBuilder.Build(state, prompts);
        Assert.Contains(firstPrompt.Options, option => option.Text.Contains("Island A", StringComparison.Ordinal));
        Assert.DoesNotContain(firstPrompt.Options, option => option.Text.Contains("Mountain", StringComparison.Ordinal));
        Assert.True(prompts.TryResolveCardClick(state, firstIsland, out var firstAction));
        Assert.Null(firstAction);

        var secondPrompt = SpellCastPromptBuilder.Build(state, prompts);
        Assert.DoesNotContain(secondPrompt.Options, option => option.Text.Contains("Island A", StringComparison.Ordinal));
        Assert.True(prompts.TryResolveCardClick(state, secondIsland, out var action));

        var cast = Assert.IsType<CastSpellAction>(action);
        Assert.Equal(new[] { firstIsland.InstanceId, secondIsland.InstanceId }, cast.AlternativeCostCardIds);
        Assert.Null(cast.AlternativeCostCardId);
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

    [Fact]
    public void P21_PrototypeSpellInHandAndExile_ShouldPromptAndSendPrototypeCastOption()
    {
        var battalion = HandSpell(10) with
        {
            Name = "Skitterbeam Battalion",
            ManaCost = "{9}",
            TypeLine = "Artifact Creature — Construct",
            CanAffordWithAutoTap = false,
            HasPrototype = true,
            PrototypeCostText = "{3}{R}{R}",
            PrototypeStatsText = "2/2",
            CanAffordPrototypeWithAutoTap = true
        };
        var state = StateWith() with { ViewerHand = [battalion] };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, battalion, out var immediate));
        Assert.Null(immediate);
        Assert.True(prompts.SpellCast.NeedsCastOption);

        var prompt = ActionPromptOptionBuilder.Build(state, prompts);
        Assert.True(prompt.Options[0].Disabled);
        var protoOption = Assert.Single(prompt.Options, o => o.Text == "Lanzar Prototype {3}{R}{R} (2/2)");
        Assert.False(protoOption.Disabled);

        var cast = Assert.IsType<CastSpellAction>(protoOption.Execute());
        Assert.Equal(CastOptionKind.Prototype, cast.CastOption);
        Assert.Equal(battalion.InstanceId, cast.CardInstanceId);

        // Desde exilio jugable tambien ofrece Prototype
        var exiledBattalion = battalion with { CurrentZone = Zone.Exile };
        var exileState = StateWith() with { ViewerPlayableExile = [exiledBattalion] };
        Assert.True(prompts.TryResolveCardClick(exileState, exiledBattalion, out _));
        var exileMenu = ActionPromptOptionBuilder.Build(exileState, prompts);
        var exileProto = Assert.Single(exileMenu.Options, o => o.Text == "Lanzar Prototype {3}{R}{R} (2/2)");
        var exileCast = Assert.IsType<CastSpellAction>(exileProto.Execute());
        Assert.Equal(CastOptionKind.Prototype, exileCast.CastOption);
    }

    [Fact]
    public void P21_ImpendingAndOffspringSpells_ShouldPromptAndSendCorrespondingCastOption()
    {
        var overlord = HandSpell(11) with
        {
            Name = "Overlord of the Boilerbilges",
            CanAffordWithAutoTap = false,
            HasImpending = true,
            ImpendingCounters = 4,
            ImpendingCostText = "{2}{R}{R}",
            CanAffordImpendingWithAutoTap = true
        };
        var bandit = HandSpell(12) with
        {
            Name = "Prosperous Bandit",
            CanAffordWithAutoTap = true,
            HasOffspring = true,
            OffspringCostText = "{1}",
            CanAffordOffspringWithAutoTap = true
        };
        var state = StateWith() with { ViewerHand = [overlord, bandit] };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, overlord, out _));
        var impPrompt = ActionPromptOptionBuilder.Build(state, prompts);
        var impOpt = Assert.Single(impPrompt.Options, o => o.Text == "Lanzar Impending 4 — {2}{R}{R}");
        Assert.False(impOpt.Disabled);
        Assert.Equal(CastOptionKind.Impending, Assert.IsType<CastSpellAction>(impOpt.Execute()).CastOption);

        Assert.True(prompts.TryResolveCardClick(state, bandit, out _));
        var offPrompt = ActionPromptOptionBuilder.Build(state, prompts);
        var offOpt = Assert.Single(offPrompt.Options, o => o.Text == "Lanzar con Offspring {1}");
        Assert.False(offOpt.Disabled);
        Assert.Equal(CastOptionKind.Offspring, Assert.IsType<CastSpellAction>(offOpt.Execute()).CastOption);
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