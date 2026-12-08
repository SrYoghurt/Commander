using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class NewDeckMissingEffectsTests
{
    [Fact]
    public void P21_BuriedAliveSearchesUpToThreeCreaturesIntoItsControllersGraveyard()
    {
        var (engine, state) = CreateMain1();
        var creatures = Enumerable.Range(0, 4)
            .Select(index => state.CreateCardInstance(
                Def($"creature-{index}", $"Creature {index}", ["Creature"], "2", "2", manaCost: "{2}", mv: 2),
                0, Zone.Library))
            .ToArray();
        var artifact = state.CreateCardInstance(Def("artifact", "Artifact", ["Artifact"]), 0, Zone.Library);
        var buriedAlive = state.CreateCardInstance(
            Def("buried-alive", "Buried Alive", ["Sorcery"], manaCost: "{2}{B}", mv: 3), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        Run(engine, new CastSpellAction(0, buriedAlive.InstanceId));
        ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.Creature, search.FilterKind);
        Assert.Equal(3, search.MaxSelect);
        Assert.All(creatures, creature => Assert.Contains(creature.InstanceId, search.EligibleCardInstanceIds));
        Assert.DoesNotContain(artifact.InstanceId, search.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(0, search.SearchId,
            creatures.Take(3).Select(creature => creature.InstanceId).ToArray()));

        Assert.All(creatures.Take(3), creature => Assert.Equal(Zone.Graveyard, creature.CurrentZone));
        Assert.Equal(Zone.Library, creatures[3].CurrentZone);
    }

    [Fact]
    public void P21_LoyalTutorFindsAPlaneswalkerAndPutsItOnTopAfterShuffling()
    {
        var (engine, state) = CreateMain1();
        var planeswalker = state.CreateCardInstance(
            Def("pw", "Test Planeswalker", ["Planeswalker"], manaCost: "{3}{U}", mv: 4), 0, Zone.Library);
        var creature = state.CreateCardInstance(
            Def("creature", "Test Creature", ["Creature"], "2", "2", manaCost: "{1}{U}", mv: 2), 0, Zone.Library);
        var tutor = state.CreateCardInstance(
            Def("loyal-tutor", "Loyal Tutor", ["Instant"], manaCost: "{W}", mv: 1), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);

        Run(engine, new CastSpellAction(0, tutor.InstanceId));
        ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(LibrarySearchFilterKind.Planeswalker, search.FilterKind);
        Assert.Contains(planeswalker.InstanceId, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(creature.InstanceId, search.EligibleCardInstanceIds);
        var resolveEvents = Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, [planeswalker.InstanceId]));

        var reveal = Assert.Single(resolveEvents.OfType<CardsRevealedEvent>());
        Assert.Equal([planeswalker.InstanceId], reveal.CardInstanceIds);
        Assert.Equal(["Test Planeswalker"], reveal.CardNames);
        Assert.Equal(planeswalker.InstanceId, state.GetPlayer(0).Library[^1]);
        Assert.Equal(Zone.Library, planeswalker.CurrentZone);
    }

    [Fact]
    public void P21_ErodeRequiresCreatureOrPlaneswalkerAndSearchesForItsControllersBasicLand()
    {
        var (engine, state) = CreateMain1();
        var erode = state.CreateCardInstance(
            Def("erode", "Erode", ["Instant"], manaCost: "{W}", mv: 1), 0, Zone.Hand);
        var enchantment = state.CreateCardInstance(
            Def("enchantment", "Enchantment", ["Enchantment"]), 1, Zone.Battlefield);
        var creature = state.CreateCardInstance(
            Def("creature", "Creature", ["Creature"], "2", "2", manaCost: "{1}{G}", mv: 2), 1, Zone.Battlefield);
        var planeswalker = state.CreateCardInstance(
            Def("planeswalker", "Planeswalker", ["Planeswalker"], manaCost: "{4}", mv: 4) with { BaseLoyalty = "4" },
            1, Zone.Battlefield);
        planeswalker.Counters[CounterType.Loyalty] = 4;
        var basic = state.CreateCardInstance(
            Def("basic", "Forest", ["Land"], subtypes: ["Forest"], supertypes: ["Basic"]), 1, Zone.Library);
        var nonbasic = state.CreateCardInstance(
            Def("nonbasic", "Forest Dual", ["Land"], subtypes: ["Forest"]), 1, Zone.Library);
        var secondErode = state.CreateCardInstance(
            Def("erode-planeswalker", "Erode", ["Instant"], manaCost: "{W}", mv: 1), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 2);

        AssertRejected(engine, new CastSpellAction(0, erode.InstanceId, [enchantment.InstanceId]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, erode.InstanceId, [creature.InstanceId]));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Graveyard, creature.CurrentZone);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(1, search.PlayerId);
        Assert.Equal(0, search.MinSelect);
        Assert.Contains(basic.InstanceId, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(nonbasic.InstanceId, search.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(1, search.SearchId, [basic.InstanceId]));

        Assert.Equal(Zone.Battlefield, basic.CurrentZone);
        Assert.True(basic.IsTapped);

        Run(engine, new CastSpellAction(0, secondErode.InstanceId, [planeswalker.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, planeswalker.CurrentZone);
    }

    [Fact]
    public void P21_UginHasThreeLoyaltyAbilities()
    {
        var ugin = Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], manaCost: "{7}", mv: 7);

        var abilities = ActivatedAbilityRegistry.GetAbilities(ugin);

        Assert.Equal(3, abilities.Count);
        Assert.Equal([2, 0, -11], abilities.Select(ability => ability.LoyaltyDelta));
    }

    [Fact]
    public void P21_UginCastTriggerCanExileAColoredPermanent()
    {
        var (engine, state) = CreateMain1();
        var coloredPermanent = state.CreateCardInstance(
            Def("colored", "Blue Creature", ["Creature"], "2", "2", manaCost: "{2}", mv: 1) with { Colors = ["U"] },
            1, Zone.Battlefield);
        var colorlessPermanent = state.CreateCardInstance(
            Def("identity-only", "Identity-only Artifact", ["Artifact"], manaCost: "{2}", mv: 2, colors: ["U"])
                with { Colors = [] }, 1, Zone.Battlefield);
        var tokenEvents = new List<GameEvent>();
        ResourceEffectHandlers.CreateToken(state, 1, "Green Beast", 3, 3, tokenEvents, colors: ["G"]);
        var greenToken = state.Battlefield.Select(state.GetCard)
            .Single(card => card.Definition.Name == "Green Beast");
        var ugin = state.CreateCardInstance(
            Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], manaCost: "{7}", mv: 7), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 7);

        Run(engine, new CastSpellAction(0, ugin.InstanceId));

        Assert.Equal(2, state.Stack.Count);
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(coloredPermanent.InstanceId, choice.EligibleCardIds);
        Assert.Contains(greenToken.InstanceId, choice.EligibleCardIds);
        Assert.DoesNotContain(colorlessPermanent.InstanceId, choice.EligibleCardIds);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, coloredPermanent.InstanceId, TargetIsPlayer: false));
        Assert.Equal(Zone.Exile, coloredPermanent.CurrentZone);
    }

    [Fact]
    public void P21_UginTriggersWhenItsControllerCastsAColorlessSpell()
    {
        var (engine, state) = CreateMain1();
        var coloredPermanent = state.CreateCardInstance(
            Def("colored", "Blue Artifact", ["Artifact"], manaCost: "{2}", mv: 1) with { Colors = ["U"] },
            1, Zone.Battlefield);
        var colorlessPermanent = state.CreateCardInstance(
            Def("identity-only", "Identity-only Artifact", ["Artifact"], manaCost: "{2}", mv: 2, colors: ["U"])
                with { Colors = [] }, 1, Zone.Battlefield);
        var ugin = state.CreateCardInstance(
            Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], mv: 7), 0, Zone.Battlefield);
        ugin.Counters[CounterType.Loyalty] = 7;
        var spell = state.CreateCardInstance(
            Def("colorless-spell", "Colorless Spell", ["Sorcery"], manaCost: "{2}", mv: 2), 0, Zone.Hand);
        var colorlessTrigger = Assert.Single(TriggerRegistry.GetTriggers(ugin.Definition),
            trigger => trigger.TriggerKey == "ugin_eye_colorless_spell");
        state.GetPlayer(0).ManaPool.Add(ManaColor.Colorless, 2);

        var events = Run(engine, new CastSpellAction(0, spell.InstanceId));

        var spellEvent = Assert.Single(events.OfType<SpellPutOnStackEvent>());
        Assert.Equal(Zone.Battlefield, ugin.CurrentZone);
        Assert.Equal(ugin.ControllerId, spellEvent.ControllerId);
        Assert.Contains(state.Stack, item => item.StackItemId == spellEvent.StackItemId && !item.IsCopy);
        Assert.True(CardTypeHelper.IsColorless(spell.Definition));
        Assert.True(colorlessTrigger.Matches(state, ugin, spellEvent));
        Assert.Equal(2, state.Stack.Count);
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Assert.Contains(coloredPermanent.InstanceId, choice.EligibleCardIds);
        Assert.DoesNotContain(colorlessPermanent.InstanceId, choice.EligibleCardIds);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, coloredPermanent.InstanceId, TargetIsPlayer: false));
        Assert.Equal(Zone.Exile, coloredPermanent.CurrentZone);
        Assert.Equal(Zone.Battlefield, ugin.CurrentZone);
    }

    [Fact]
    public void P21_UginLoyaltyAbilitiesGainLifeDrawAndAddColorlessMana()
    {
        var (engine, state) = CreateMain1();
        var cardToDraw = state.CreateCardInstance(Def("draw", "Draw Card", ["Sorcery"]), 0, Zone.Library);
        var ugin = state.CreateCardInstance(
            Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], mv: 7) with { BaseLoyalty = "7" },
            0, Zone.Battlefield);
        ugin.Counters[CounterType.Loyalty] = 7;

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(43, state.GetPlayer(0).Life);
        Assert.Equal(Zone.Hand, cardToDraw.CurrentZone);
        Assert.Equal(9, ugin.Counters[CounterType.Loyalty]);
    }

    [Fact]
    public void P21_UginZeroAbilityAddsThreeColorlessMana()
    {
        var (engine, state) = CreateMain1();
        var ugin = state.CreateCardInstance(
            Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], mv: 7) with { BaseLoyalty = "7" },
            0, Zone.Battlefield);
        ugin.Counters[CounterType.Loyalty] = 7;

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 1));
        ResolveTopOfStack(engine);
        Assert.Equal(3, state.GetPlayer(0).ManaPool.Colorless);
    }

    [Fact]
    public void P21_UginUltimateExilesColorlessNonlandsAndGrantsFreeCastPermission()
    {
        var (engine, state) = CreateMain1();
        var colorlessSpell = state.CreateCardInstance(
            Def("colorless", "Devoid Spell", ["Sorcery"], manaCost: "{B}", mv: 5, colors: ["B"])
                with { Colors = null, Keywords = ["Devoid"] }, 0, Zone.Library);
        var explicitlyColorlessSpell = state.CreateCardInstance(
            Def("explicit-colorless", "Explicitly Colorless Spell", ["Sorcery"], manaCost: "{U}", mv: 2, colors: ["U"])
                with { Colors = [] }, 0, Zone.Library);
        var coloredSpell = state.CreateCardInstance(
            Def("colored", "Blue Spell", ["Sorcery"], manaCost: "{5}", mv: 5) with { Colors = ["U"] },
            0, Zone.Library);
        var colorlessLand = state.CreateCardInstance(
            Def("land", "Wastes", ["Land"], subtypes: ["Wastes"]), 0, Zone.Library);
        var ugin = state.CreateCardInstance(
            Def("ugin", "Ugin, Eye of the Storms", ["Planeswalker"], mv: 7) with { BaseLoyalty = "11" },
            0, Zone.Battlefield);
        ugin.Counters[CounterType.Loyalty] = 11;

        Run(engine, new ActivateAbilityAction(0, ugin.InstanceId, 2));
        ResolveTopOfStack(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(0, search.MinSelect);
        Assert.Contains(colorlessSpell.InstanceId, search.EligibleCardInstanceIds);
        Assert.Contains(explicitlyColorlessSpell.InstanceId, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(coloredSpell.InstanceId, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(colorlessLand.InstanceId, search.EligibleCardInstanceIds);
        Run(engine, new ResolveLibrarySearchAction(0, search.SearchId,
            [colorlessSpell.InstanceId, explicitlyColorlessSpell.InstanceId]));

        Assert.Equal(Zone.Exile, colorlessSpell.CurrentZone);
        Assert.True(colorlessSpell.ExilePlayPermission?.FreeCast == true);
        Assert.Equal(ExilePlayExpiry.EndOfCurrentTurn, colorlessSpell.ExilePlayPermission?.Expiry);
        Assert.True(explicitlyColorlessSpell.ExilePlayPermission?.FreeCast == true);
        var freeCast = engine.ExecuteAction(new CastSpellAction(0, colorlessSpell.InstanceId));
        Assert.True(freeCast.IsSuccess, freeCast.ErrorReason);
        Assert.Equal(0, state.GetPlayer(0).ManaPool.Total);
    }
}