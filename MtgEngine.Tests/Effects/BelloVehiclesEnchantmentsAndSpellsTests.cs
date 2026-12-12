using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.BelloTestSupport;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class BelloVehiclesEnchantmentsAndSpellsTests
{
    [Fact]
    public void P21_Earthrumbler_ShouldExileArtifactOrCreatureFromOwnGraveyardToAnimate()
    {
        var (engine, state) = CreateMatch();
        var vehicle = state.CreateCardInstance(Def("er", "Earthrumbler", ["Artifact"], subtypes: ["Vehicle"],
            basePower: "7", baseToughness: "6", keywords: ["Vigilance", "Trample"], oracleText: "Vigilance, trample\nCrew 3"), 0, Zone.Battlefield);
        var gyInstant = state.CreateCardInstance(Def("inst", "Bolt", ["Instant"]), 0, Zone.Graveyard);
        var gyArtifact = state.CreateCardInstance(Def("art", "Sol Ring", ["Artifact"]), 0, Zone.Graveyard);

        AssertRejected(engine, new ActivateAbilityAction(0, vehicle.InstanceId, 0, CostCardIds: [gyInstant.InstanceId]),
            ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, vehicle.InstanceId, 0, CostCardIds: [gyArtifact.InstanceId]));
        Assert.Equal(Zone.Exile, gyArtifact.CurrentZone);
        ResolveTopOfStack(engine);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, vehicle));
        Assert.Equal(7, CardCharacteristicEvaluator.GetEffectivePower(state, vehicle));
    }

    [Fact]
    public void P21_EsikasChariot_ShouldCreateTwoCatsOnEtbAndCopyTokenOnAttack()
    {
        var (engine, state) = CreateMatch();
        var chariot = state.CreateCardInstance(Def("ec", "Esika's Chariot", ["Artifact"], supertypes: ["Legendary"],
            subtypes: ["Vehicle"], manaCost: "{3}{G}", mv: 4, basePower: "4", baseToughness: "4", oracleText: "Crew 4"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Run(engine, new CastSpellAction(0, chariot.InstanceId));
        ResolveTopOfStack(engine);

        var cats = state.Battlefield.Select(state.GetCard).Where(c => c.Definition.Name == "Cat" && c.IsToken).ToArray();
        Assert.Equal(2, cats.Length);

        new TriggerManager().QueueTriggers(state, [new AttackersDeclaredEvent(0, new Dictionary<int, int> { [chariot.InstanceId] = 1 })], 0);
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, choice.ChoiceId, cats[0].InstanceId, TargetIsPlayer: false));
        Assert.Equal(3, state.Battlefield.Select(state.GetCard).Count(c => c.Definition.Name == "Cat" && c.IsToken));
    }

    [Fact]
    public void P21_NautiloidShip_ShouldExileGraveyardAndPutExiledCreatureOntoBattlefieldOnCombatDamage()
    {
        var (engine, state) = CreateMatch();
        var ship = state.CreateCardInstance(Def("ns", "Nautiloid Ship", ["Artifact"], subtypes: ["Vehicle"],
            manaCost: "{4}", mv: 4, basePower: "5", baseToughness: "5", keywords: ["Flying"], oracleText: "Crew 3"), 0, Zone.Hand);
        var oppCreature = state.CreateCardInstance(Def("oc", "Enemy Titan", ["Creature"], basePower: "6", baseToughness: "6"), 1, Zone.Graveyard);
        var oppInstant = state.CreateCardInstance(Def("oi", "Enemy Spell", ["Instant"]), 1, Zone.Graveyard);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 4);
        Run(engine, new CastSpellAction(0, ship.InstanceId));
        ResolveTopOfStack(engine);
        var targetChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, targetChoice.ChoiceId, 1, TargetIsPlayer: true));
        Assert.Equal(Zone.Exile, oppCreature.CurrentZone);
        Assert.Equal(Zone.Exile, oppInstant.CurrentZone);

        new TriggerManager().QueueTriggers(state, [new DamageDealtEvent(ship.InstanceId, 1, 5, IsCombatDamage: true, IsCommanderDamage: false)], 0);
        ResolveTopOfStack(engine);
        var pick = Assert.Single(state.PendingCardChoices);
        Assert.Equal([oppCreature.InstanceId], pick.EligibleCardInstanceIds);
        Run(engine, new ResolveCardChoiceAction(0, pick.ChoiceId, [oppCreature.InstanceId]));
        Assert.Equal(Zone.Battlefield, oppCreature.CurrentZone);
        Assert.Equal(0, oppCreature.ControllerId);
    }

    [Fact]
    public void P21_SkysovereignTheRegaliaAndVibraniumMiningMech_ShouldResolveVehicleTriggersAndMana()
    {
        var (engine, state) = CreateMatch();
        var sky = state.CreateCardInstance(Def("sky", "Skysovereign, Consul Flagship", ["Artifact"], subtypes: ["Vehicle"],
            manaCost: "{5}", mv: 5, basePower: "6", baseToughness: "5"), 0, Zone.Hand);
        var ownBear = state.CreateCardInstance(Def("ob", "Own Bear", ["Creature"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        var oppBear = state.CreateCardInstance(Def("eb", "Opp Bear", ["Creature"], basePower: "3", baseToughness: "3"), 1, Zone.Battlefield);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 5);
        Run(engine, new CastSpellAction(0, sky.InstanceId));
        ResolveTopOfStack(engine); // Enters and auto-targets sole opponent creature
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);
        Assert.Equal(Zone.Battlefield, ownBear.CurrentZone);

        var regalia = state.CreateCardInstance(Def("reg", "The Regalia", ["Artifact"], subtypes: ["Vehicle"], basePower: "4", baseToughness: "4"), 0, Zone.Battlefield);
        var land = state.CreateCardInstance(Def("land", "Mountain", ["Land"], subtypes: ["Mountain"]), 0, Zone.Library);
        var nonLand = state.CreateCardInstance(Def("nl", "Sol Ring", ["Artifact"]), 0, Zone.Library);
        new TriggerManager().QueueTriggers(state, [new AttackersDeclaredEvent(0, new Dictionary<int, int> { [regalia.InstanceId] = 1 })], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, land.CurrentZone);
        Assert.True(land.IsTapped);
        Assert.Equal(Zone.Library, nonLand.CurrentZone);

        var mech = state.CreateCardInstance(Def("vmm", "Vibranium Mining Mech", ["Artifact"], subtypes: ["Vehicle"],
            manaCost: "{4}", mv: 4, basePower: "4", baseToughness: "4"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 4);
        Run(engine, new CastSpellAction(0, mech.InstanceId));
        ResolveTopOfStack(engine);
        var vib = Assert.Single(state.Battlefield.Select(state.GetCard), c => c.Definition.Name == "Vibranium");
        Assert.True(vib.IsTapped);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, vib, "Indestructible"));

        vib.IsTapped = false;
        Run(engine, new ActivateAbilityAction(0, vib.InstanceId, 0));
        var artifactSpell = state.CreateCardInstance(Def("sol", "Sol Ring", ["Artifact"], manaCost: "{1}", mv: 1), 0, Zone.Hand);
        var nonArtifactSpell = state.CreateCardInstance(Def("el", "Test NonArtifact", ["Creature"], manaCost: "{1}", mv: 1, basePower: "1", baseToughness: "1"), 0, Zone.Hand);
        AssertRejected(engine, new CastSpellAction(0, nonArtifactSpell.InstanceId), ActionErrorCode.InsufficientMana);
        Run(engine, new CastSpellAction(0, artifactSpell.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, artifactSpell.CurrentZone);

        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new ActivateAbilityAction(0, mech.InstanceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(5, CardCharacteristicEvaluator.GetEffectivePower(state, mech));
    }

    [Fact]
    public void P21_HoardHaulerAndNYamiClassMotherShip_ShouldResolveCombatDamageTriggers()
    {
        var (engine, state) = CreateMatch();
        var hauler = state.CreateCardInstance(Def("hh", "Hoard Hauler", ["Artifact"], subtypes: ["Vehicle"], basePower: "5", baseToughness: "5"), 0, Zone.Battlefield);
        var nyami = state.CreateCardInstance(Def("ny", "N'Yami-Class Mother Ship", ["Artifact"], subtypes: ["Vehicle"], basePower: "5", baseToughness: "5"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("oa1", "Opp Artifact 1", ["Artifact"]), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("oa2", "Opp Artifact 2", ["Artifact"]), 1, Zone.Battlefield);
        var topPerm = state.CreateCardInstance(Def("tp", "Sol Ring", ["Artifact"]), 0, Zone.Library);

        new TriggerManager().QueueTriggers(state, [new DamageDealtEvent(hauler.InstanceId, 1, 5, IsCombatDamage: true, IsCommanderDamage: false)], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(c => c.Definition.Name == "Treasure"));

        new TriggerManager().QueueTriggers(state, [new DamageDealtEvent(nyami.InstanceId, 1, 5, IsCombatDamage: true, IsCommanderDamage: false)], 0);
        ResolveTopOfStack(engine);
        var nyamiPrompt = Assert.Single(state.PendingOptionChoices);
        Assert.Equal("N'Yami-Class Mother Ship", nyamiPrompt.SourceName);
        Run(engine, new ResolveOptionChoiceAction(0, nyamiPrompt.ChoiceId, 0));
        Assert.Equal(Zone.Battlefield, topPerm.CurrentZone);

        var secondPerm = state.CreateCardInstance(Def("tp2", "Arcane Signet", ["Artifact"]), 0, Zone.Library);
        new TriggerManager().QueueTriggers(state, [new DamageDealtEvent(nyami.InstanceId, 1, 5, IsCombatDamage: true, IsCommanderDamage: false)], 0);
        ResolveTopOfStack(engine);
        var nyamiHandPrompt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, nyamiHandPrompt.ChoiceId, 1));
        Assert.Equal(Zone.Hand, secondPerm.CurrentZone);
    }

    [Fact]
    public void P21_OverlordOfTheBoilerbilges_ShouldSupportImpendingBelloAnimationAndDamage()
    {
        var (engine, state) = CreateMatch();
        var overlordDef = Def("ov", "Overlord of the Boilerbilges", ["Enchantment", "Creature"],
            manaCost: "{4}{R}{R}", mv: 6, basePower: "5", baseToughness: "5",
            oracleText: "Impending 4—{2}{R}{R}\nWhenever this permanent enters or attacks, it deals 4 damage to any target.");
        var overlord = state.CreateCardInstance(overlordDef, 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Run(engine, new CastSpellAction(0, overlord.InstanceId, CastOption: CastOptionKind.Impending));
        ResolveTopOfStack(engine); // Enters with 4 time counters and resolves ETB target choice
        Assert.Equal(4, overlord.Counters.GetValueOrDefault(CounterType.Time));
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, overlord));

        var dmgChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, dmgChoice.ChoiceId, 1, TargetIsPlayer: true));
        Assert.Equal(36, state.Players[1].Life);

        state.CreateCardInstance(Def("bello", "Bello, Bard of the Brambles", ["Creature"], basePower: "3", baseToughness: "3"), 0, Zone.Battlefield);
        Assert.True(CardCharacteristicEvaluator.IsCreature(state, overlord));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectivePower(state, overlord));

        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.Ending, TurnStep.EndStep)], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(3, overlord.Counters.GetValueOrDefault(CounterType.Time));
    }

    [Fact]
    public void P21_SightOfTheScalelordsThickestInTheThicketAndGloriousSunrise_ShouldResolveTriggers()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("sight", "Sight of the Scalelords", ["Enchantment"]), 0, Zone.Battlefield);
        var sunrise = state.CreateCardInstance(Def("gsun", "Glorious Sunrise", ["Enchantment"]), 0, Zone.Battlefield);
        var big = state.CreateCardInstance(Def("big", "Big Rhino", ["Creature"], basePower: "4", baseToughness: "4"), 0, Zone.Battlefield);
        var small = state.CreateCardInstance(Def("sm", "Small Elf", ["Creature"], basePower: "1", baseToughness: "1"), 0, Zone.Battlefield);
        var forest = state.CreateCardInstance(Def("f", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("d1", "Card 1", ["Land"]), 0, Zone.Library);
        state.CreateCardInstance(Def("d2", "Card 2", ["Land"]), 0, Zone.Library);
        state.CreateCardInstance(Def("d3", "Card 3", ["Land"]), 0, Zone.Library);

        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.Combat, TurnStep.BeginningOfCombat)], 0);
        ResolveTopOfStack(engine); // Glorious Sunrise (LIFO) -> choose mode 1 (land -> {G}{G}{G})
        var opt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, opt.ChoiceId, 1));
        Run(engine, new TapPermanentForManaAction(0, forest.InstanceId, ManaColor.Green));
        Assert.Equal(3, state.Players[0].ManaPool.Green);

        ResolveTopOfStack(engine); // Sight of the Scalelords
        Assert.Equal(6, CardCharacteristicEvaluator.GetEffectivePower(state, big));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, big, "Vigilance"));
        Assert.Equal(1, CardCharacteristicEvaluator.GetEffectivePower(state, small));

        var thickest = state.CreateCardInstance(Def("tit", "Thickest in the Thicket", ["Enchantment"], manaCost: "{3}{G}{G}", mv: 5), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 5);
        Run(engine, new CastSpellAction(0, thickest.InstanceId));
        ResolveTopOfStack(engine);
        var tChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, tChoice.ChoiceId, big.InstanceId, TargetIsPlayer: false));
        Assert.Equal(6, big.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));

        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.Ending, TurnStep.EndStep)], 0);
        ResolveTopOfStack(engine);
        Assert.Equal(2, state.Players[0].Hand.Count);
    }

    [Fact]
    public void P21_SylvanLibrary_ShouldDrawTwoAndLetPlayerPayFourLifeOrPutBackOnTop()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("sl", "Sylvan Library", ["Enchantment"]), 0, Zone.Battlefield);
        var c1 = state.CreateCardInstance(Def("c1", "Forest 1", ["Land"]), 0, Zone.Library);
        var c2 = state.CreateCardInstance(Def("c2", "Forest 2", ["Land"]), 0, Zone.Library);
        var c3 = state.CreateCardInstance(Def("c3", "Forest 3", ["Land"]), 0, Zone.Library);

        ResourceEffectHandlers.DrawSingleCard(state, state.Players[0], []);
        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.Beginning, TurnStep.Draw)], 0);
        ResolveTopOfStack(engine);
        var drawOpt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, drawOpt.ChoiceId, 0)); // Draw 2 additional

        var returnChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(3, returnChoice.EligibleCardInstanceIds.Count);
        Run(engine, new ResolveCardChoiceAction(0, returnChoice.ChoiceId, [c1.InstanceId])); // Return 1, keep 1 -> pay 4 life
        Assert.Equal(36, state.Players[0].Life);
        Assert.Equal(Zone.Library, c1.CurrentZone);
        Assert.Equal(c1.InstanceId, state.Players[0].Library[^1]);
        Assert.Equal(Zone.Hand, c2.CurrentZone);
        Assert.Equal(Zone.Hand, c3.CurrentZone);
    }

    [Fact]
    public void P21_KindredCharge_ShouldCreateHasteCopiesAndExileAtEndStep()
    {
        var (engine, state) = CreateMatch();
        var charge = state.CreateCardInstance(Def("kc", "Kindred Charge", ["Sorcery"], manaCost: "{4}{R}{R}", mv: 6), 0, Zone.Hand);
        state.CreateCardInstance(Def("r1", "Raccoon A", ["Creature"], subtypes: ["Raccoon"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("r2", "Raccoon B", ["Creature"], subtypes: ["Raccoon"], basePower: "3", baseToughness: "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("e1", "Elf A", ["Creature"], subtypes: ["Elf"], basePower: "1", baseToughness: "1"), 0, Zone.Battlefield);

        state.Players[0].ManaPool.Add(ManaColor.Red, 6);
        Run(engine, new CastSpellAction(0, charge.InstanceId));
        ResolveTopOfStack(engine);
        var typeOpt = Assert.Single(state.PendingOptionChoices);
        var raccoonIdx = typeOpt.Options.ToList().IndexOf("Raccoon");
        Run(engine, new ResolveOptionChoiceAction(0, typeOpt.ChoiceId, raccoonIdx));

        var tokens = state.Battlefield.Select(state.GetCard).Where(c => c.IsToken).ToArray();
        Assert.Equal(2, tokens.Length);
        Assert.All(tokens, t => Assert.True(CardCharacteristicEvaluator.HasKeyword(state, t, "Haste")));

        new TriggerManager().QueueTriggers(state, [new PhaseChangedEvent(TurnPhase.Ending, TurnStep.EndStep)], 0);
        ResolveTopOfStack(engine);
        Assert.All(tokens, t => Assert.Equal(Zone.Exile, t.CurrentZone));
    }

    [Fact]
    public void P21_BerserkersOnslaughtLightningGreavesAsceticismAndRemovalSpells_ShouldWork()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("bo", "Berserkers' Onslaught", ["Enchantment"]), 0, Zone.Battlefield);
        var asc = state.CreateCardInstance(Def("asc", "Asceticism", ["Enchantment"]), 0, Zone.Battlefield);
        var greaves = state.CreateCardInstance(Def("lg", "Lightning Greaves", ["Artifact"], subtypes: ["Equipment"],
            oracleText: "Equipped creature has haste and shroud.\nEquip {0}"), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("bear", "Raccoon Warrior", ["Creature"], subtypes: ["Raccoon"], basePower: "2", baseToughness: "2"), 0, Zone.Battlefield);

        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, bear, "Double Strike"));
        state.Combat.AttackerToDefender[bear.InstanceId] = 1;
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Double Strike"));
        state.Combat.Clear();

        var equipAb = Assert.Single(ActivatedAbilityRegistry.GetAbilities(state, greaves));
        Run(engine, new ActivateAbilityAction(0, greaves.InstanceId, equipAb.Index, TargetIds: [bear.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Haste"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, bear, "Shroud"));

        // Detach greaves to test Asceticism regenerate
        bear.Attachments.Clear();
        greaves.AttachedToId = null;
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Run(engine, new ActivateAbilityAction(0, asc.InstanceId, 0, TargetIds: [bear.InstanceId]));
        ResolveTopOfStack(engine);
        var terminate = state.CreateCardInstance(Def("term", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Run(engine, new CastSpellAction(0, terminate.InstanceId, [bear.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, bear.CurrentZone);
        Assert.True(bear.IsTapped);

        // Take Out the Trash: rejects player, damages creature, triggers Raccoon optional rummage
        var oppBear = state.CreateCardInstance(Def("ob", "Opp Bear", ["Creature"], basePower: "2", baseToughness: "3"), 1, Zone.Battlefield);
        var trash = state.CreateCardInstance(Def("tott", "Take Out the Trash", ["Instant"], manaCost: "{1}{R}", mv: 2), 0, Zone.Hand);
        var discardMe = state.CreateCardInstance(Def("dm", "Mountain", ["Land"]), 0, Zone.Hand);
        var drawMe = state.CreateCardInstance(Def("dr", "Forest", ["Land"]), 0, Zone.Library);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        AssertRejected(engine, new CastSpellAction(0, trash.InstanceId, [1]), ActionErrorCode.InvalidTarget);
        Run(engine, new CastSpellAction(0, trash.InstanceId, [oppBear.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, oppBear.CurrentZone);
        var rummage = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, rummage.ChoiceId, [discardMe.InstanceId]));
        Assert.Equal(Zone.Graveyard, discardMe.CurrentZone);
        Assert.Equal(Zone.Hand, drawMe.CurrentZone);

        // Chaos Warp: shuffles permanent into empty opponent library and reveals it right back onto battlefield
        state.Players[1].Library.Clear();
        var oppRock = state.CreateCardInstance(Def("or", "Opp Rock", ["Artifact"]), 1, Zone.Battlefield);
        var warp = state.CreateCardInstance(Def("cw", "Chaos Warp", ["Instant"], manaCost: "{2}{R}", mv: 3), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, warp.InstanceId, [oppRock.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, oppRock.CurrentZone);

        // Tibalt's Trickery: counters spell, mills 1-3, exiles until different nonland and prompts to cast free or bottom
        var victim = state.CreateCardInstance(Def("vic", "Victim Spell", ["Artifact"], manaCost: "{1}", mv: 1), 0, Zone.Hand);
        var trickery = state.CreateCardInstance(Def("tt", "Tibalt's Trickery", ["Instant"], manaCost: "{1}{R}", mv: 2), 0, Zone.Hand);
        var hit = state.CreateCardInstance(Def("hit", "Free Hit", ["Artifact"], manaCost: "{5}", mv: 5), 0, Zone.Library);
        state.CreateCardInstance(Def("m1", "Mill 1", ["Land"]), 0, Zone.Library);
        state.CreateCardInstance(Def("m2", "Mill 2", ["Land"]), 0, Zone.Library);
        state.CreateCardInstance(Def("m3", "Mill 3", ["Land"]), 0, Zone.Library);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, victim.InstanceId));
        var victimStackId = state.Stack[^1].StackItemId;
        Run(engine, new CastSpellAction(0, trickery.InstanceId, [victimStackId]));
        PassUntil(engine, s => s.Stack.Count == 0, "Tibalt's Trickery resuelve y contrarresta");
        Assert.Equal(Zone.Graveyard, victim.CurrentZone);
        Assert.Equal(Zone.Exile, hit.CurrentZone);
        var trickeryPrompt = Assert.Single(state.PendingOptionChoices);
        Assert.Equal("Tibalt's Trickery", trickeryPrompt.SourceName);
        Run(engine, new ResolveOptionChoiceAction(0, trickeryPrompt.ChoiceId, 0));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Battlefield, hit.CurrentZone);
    }
}
