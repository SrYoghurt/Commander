using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class GroupOneCardChoiceTests
{
    [Fact]
    public void Scapeshift_ShouldLetPlayerChooseSubsetOfLandsAndSearchThatCount()
    {
        var (engine, state) = CreateMain1();
        var keptLand = state.CreateCardInstance(Def("f1", "Forest", ["Land"]), 0, Zone.Battlefield).InstanceId;
        var sacLand1 = state.CreateCardInstance(Def("f2", "Mountain", ["Land"]), 0, Zone.Battlefield).InstanceId;
        var sacLand2 = state.CreateCardInstance(Def("f3", "Swamp", ["Land"]), 0, Zone.Battlefield).InstanceId;
        var spell = state.CreateCardInstance(Def("scape", "Scapeshift", ["Sorcery"], manaCost: "{2}{G}{G}", mv: 4), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 4);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spell)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(0, choice.MinSelect);
        Assert.Equal(3, choice.MaxSelect);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [sacLand1, sacLand2])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(keptLand).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(sacLand1).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(sacLand2).CurrentZone);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(2, search.MaxSelect);
    }

    [Fact]
    public void ValakutAwakening_ShouldTuckOnlyChosenCardsAndDrawChosenPlusOne()
    {
        var (engine, state) = CreateMain1();
        var keep = state.CreateCardInstance(Def("k", "Bolt", ["Instant"]), 0, Zone.Hand).InstanceId;
        var tuck = state.CreateCardInstance(Def("t", "Bear", ["Creature"]), 0, Zone.Hand).InstanceId;
        var spell = state.CreateCardInstance(Def("va", "Valakut Awakening", ["Instant"], manaCost: "{2}{R}", mv: 3), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 3);
        var handBeforeCast = state.GetPlayer(0).Hand.Count;

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spell)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [tuck])).IsSuccess);

        Assert.Equal(tuck, state.GetPlayer(0).Library[0]);
        Assert.Equal(Zone.Hand, state.GetCard(keep).CurrentZone);
        // -1 hechizo lanzado, -1 al fondo, +2 robadas (1 + 1) => mismo tamaño que antes de lanzar
        Assert.Equal(handBeforeCast, state.GetPlayer(0).Hand.Count);
    }

    [Fact]
    public void Brainstorm_ShouldDrawThreeAndPutTwoChosenCardsOnTopOfLibrary()
    {
        var (engine, state) = CreateMain1();
        var putBackA = state.CreateCardInstance(Def("a", "Card A", ["Instant"]), 0, Zone.Hand).InstanceId;
        var putBackB = state.CreateCardInstance(Def("b", "Card B", ["Instant"]), 0, Zone.Hand).InstanceId;
        var spell = state.CreateCardInstance(Def("bs", "Brainstorm", ["Instant"], manaCost: "{U}", mv: 1), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spell)).IsSuccess);
        PassRound(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, choice.MinSelect);
        Assert.Equal(2, choice.MaxSelect);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, choice.ChoiceId, [putBackA, putBackB])).IsSuccess);
        Assert.Equal(putBackB, state.GetPlayer(0).Library[^1]);
        Assert.Equal(putBackA, state.GetPlayer(0).Library[^2]);
    }

    [Fact]
    public void TitaniaAndSoulOfWindgrace_ShouldLetPlayerChooseLandsFromGraveyards()
    {
        var (engine, state) = CreateMain1();
        var ownLand1 = state.CreateCardInstance(Def("l1", "Forest", ["Land"]), 0, Zone.Graveyard).InstanceId;
        var ownLand2 = state.CreateCardInstance(Def("l2", "Swamp", ["Land"]), 0, Zone.Graveyard).InstanceId;
        var oppLand = state.CreateCardInstance(Def("l3", "Mountain", ["Land"]), 1, Zone.Graveyard).InstanceId;

        var titania = TriggerRegistry.FindByKey("titania_etb")!;
        titania.Resolve(state, new StackItem { StackItemId = 1, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Titania" }, []);
        var tChoice = Assert.Single(state.PendingCardChoices);
        Assert.DoesNotContain(oppLand, tChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, tChoice.ChoiceId, [ownLand2])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(ownLand2).CurrentZone);
        Assert.False(state.GetCard(ownLand2).IsTapped);

        var soul = TriggerRegistry.FindByKey("soul_windgrace_etb")!;
        soul.Resolve(state, new StackItem { StackItemId = 2, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Soul" }, []);
        var sChoice = Assert.Single(state.PendingCardChoices);
        Assert.Contains(oppLand, sChoice.EligibleCardInstanceIds);
        Assert.Contains(ownLand1, sChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, sChoice.ChoiceId, [oppLand])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(oppLand).CurrentZone);
        Assert.Equal(0, state.GetCard(oppLand).ControllerId);
        Assert.True(state.GetCard(oppLand).IsTapped);
    }

    [Fact]
    public void BindingTheOldGods_AndWindgraceUltimate_ShouldFilterNonlandTargetablesAndRunContinuation()
    {
        var (engine, state) = CreateMain1();
        var oppLand = state.CreateCardInstance(Def("ol", "Island", ["Land"]), 1, Zone.Battlefield).InstanceId;
        var oppHex = state.CreateCardInstance(Def("oh", "Hex Bear", ["Creature"], keywords: ["Hexproof"]), 1, Zone.Battlefield).InstanceId;
        var oppArt = state.CreateCardInstance(Def("oa", "Sol Ring", ["Artifact"]), 1, Zone.Battlefield).InstanceId;
        var oppEnch = state.CreateCardInstance(Def("oe", "Rhystic Study", ["Enchantment"]), 1, Zone.Battlefield).InstanceId;

        var binding = TriggerRegistry.FindByKey("binding_saga_i")!;
        binding.Resolve(state, new StackItem { StackItemId = 10, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Binding" }, []);
        var bChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal([oppArt, oppEnch], bChoice.EligibleCardInstanceIds.OrderBy(x => x).ToArray());
        Assert.DoesNotContain(oppLand, bChoice.EligibleCardInstanceIds);
        Assert.DoesNotContain(oppHex, bChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, bChoice.ChoiceId, [oppEnch])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(oppEnch).CurrentZone);

        PlaneswalkerAndEquipHandlers.ResolveWindgraceUltimate(
            state, new StackItem { StackItemId = 11, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Ultimate" }, null, []);
        var uChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, uChoice.ChoiceId, [oppArt])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(oppArt).CurrentZone);
        Assert.Equal(6, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Cat Warrior"));
    }

    [Fact]
    public void WorldsoulsRage_RoilingCanopy_NissaUlt_AndUntapChoice_ShouldAllPromptWhenMultipleOptionsExist()
    {
        var (engine, state) = CreateMain1();
        var handLand = state.CreateCardInstance(Def("hl", "Forest", ["Land"]), 0, Zone.Hand).InstanceId;
        var gyLand = state.CreateCardInstance(Def("gl", "Mountain", ["Land"]), 0, Zone.Graveyard).InstanceId;
        var rage = state.CreateCardInstance(Def("wr", "Worldsoul's Rage", ["Sorcery"], manaCost: "{X}{R}{G}", mv: 2), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 3); // X = 2

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, rage, TargetIds: [1], XValue: 2)).IsSuccess);
        PassRound(engine);
        Assert.Equal(38, state.GetPlayer(1).Life);

        var handChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, handChoice.ChoiceId, [handLand])).IsSuccess);
        var gyChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, gyChoice.MaxSelect);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, gyChoice.ChoiceId, [gyLand])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(handLand).CurrentZone);
        Assert.Equal(Zone.Battlefield, state.GetCard(gyLand).CurrentZone);

        // Untap choice cuando hay más tierras giradas (3) que el máximo a enderezar (2)
        var extraLand = state.CreateCardInstance(Def("el", "Swamp", ["Land"]), 0, Zone.Battlefield);
        extraLand.IsTapped = true;
        DeckSpellHandlers.UntapControlledLands(state, 0, 2, [], "Snap");
        var untapChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, untapChoice.EligibleCardInstanceIds.Count);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, untapChoice.ChoiceId, [handLand, extraLand.InstanceId])).IsSuccess);
        Assert.False(state.GetCard(handLand).IsTapped);
        Assert.False(extraLand.IsTapped);
        Assert.True(state.GetCard(gyLand).IsTapped);

        // Roiling Canopy y Nissa Sage -7
        var c1 = state.CreateCardInstance(Def("c1", "Bear A", ["Creature"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        var c2 = state.CreateCardInstance(Def("c2", "Bear B", ["Creature"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        TriggerRegistry.FindByKey("roiling_canopy_forest")!.Resolve(state, new StackItem { StackItemId = 20, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Canopy" }, []);
        var canopyChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, canopyChoice.ChoiceId, [c2.InstanceId])).IsSuccess);
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectivePower(state, c2));
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, c1));

        PlaneswalkerAndEquipHandlers.ResolveNissaSageMinusSeven(state, new StackItem { StackItemId = 21, SourceInstanceId = 0, ControllerId = 0, DisplayLabel = "Nissa -7" }, null, []);
        var nissaChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, nissaChoice.ChoiceId, [gyLand])).IsSuccess);
        Assert.False(state.GetCard(gyLand).IsTapped);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, state.GetCard(gyLand)));
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, state.GetCard(gyLand)));
    }
}
