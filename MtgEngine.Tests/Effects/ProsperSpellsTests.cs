using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class ProsperSpellsTests
{
    [Fact]
    public void P24_SeethingSongCabalRitualAndRiteOfFlame_ShouldAddExpectedMana()
    {
        var (engine, state) = CreateMatch();
        var seething = state.CreateCardInstance(Def("seething", "Seething Song", ["Instant"], "{2}{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);
        Run(engine, new CastSpellAction(0, seething.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(5, state.Players[0].ManaPool.Red);

        var rite1 = state.CreateCardInstance(Def("rite1", "Rite of Flame", ["Sorcery"], "{R}"), 0, Zone.Hand);
        var riteGy = state.CreateCardInstance(Def("rite-gy", "Rite of Flame", ["Sorcery"], "{R}"), 1, Zone.Graveyard);
        Run(engine, new CastSpellAction(0, rite1.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(7, state.Players[0].ManaPool.Red); // 5 - 1 + 2 + 1 = 7
        Assert.Equal(Zone.Graveyard, riteGy.CurrentZone);

        var cabalNoThreshold = state.CreateCardInstance(Def("cabal1", "Cabal Ritual", ["Instant"], "{1}{B}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Run(engine, new CastSpellAction(0, cabalNoThreshold.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(3, state.Players[0].ManaPool.Black);

        for (var n = 0; n < 5; n++)
            state.CreateCardInstance(Def($"gy-{n}", $"Filler {n}", ["Instant"]), 0, Zone.Graveyard);
        var cabalThreshold = state.CreateCardInstance(Def("cabal2", "Cabal Ritual", ["Instant"], "{1}{B}"), 0, Zone.Hand);
        Run(engine, new CastSpellAction(0, cabalThreshold.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(6, state.Players[0].ManaPool.Black); // 3 - 2 + 5 = 6
    }

    [Fact]
    public void P24_ManaGeyserAndBubblingMuck_ShouldAddManaFromOpponentsAndSwamps()
    {
        var (engine, state) = CreateMatch(3);
        var oppLand1 = state.CreateCardInstance(Def("ol1", "Mountain", ["Land"], subtypes: ["Mountain"]), 1, Zone.Battlefield);
        var oppLand2 = state.CreateCardInstance(Def("ol2", "Swamp", ["Land"], subtypes: ["Swamp"]), 2, Zone.Battlefield);
        var oppUntapped = state.CreateCardInstance(Def("ol3", "Island", ["Land"], subtypes: ["Island"]), 1, Zone.Battlefield);
        var ownSwamp = state.CreateCardInstance(Def("swamp", "Swamp", ["Land"], subtypes: ["Swamp"]), 0, Zone.Battlefield);
        oppLand1.IsTapped = true;
        oppLand2.IsTapped = true;
        Assert.False(oppUntapped.IsTapped);

        var geyser = state.CreateCardInstance(Def("geyser", "Mana Geyser", ["Sorcery"], "{3}{R}{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 5);
        Run(engine, new CastSpellAction(0, geyser.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Equal(2, state.Players[0].ManaPool.Red);

        var muck = state.CreateCardInstance(Def("muck", "Bubbling Muck", ["Sorcery"], "{B}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, muck.InstanceId));
        ResolveTopOfStack(engine);
        Run(engine, new TapPermanentForManaAction(0, ownSwamp.InstanceId, ManaColor.Black));
        Assert.Equal(2, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void P24_FaithlessLooting_ShouldDrawTwoDiscardTwoAndSupportFlashback()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(Def("keep", "Keep Card", ["Sorcery"]), 0, Zone.Hand);
        var looting = state.CreateCardInstance(Def("looting", "Faithless Looting", ["Sorcery"], "{R}",
            oracleText: "Draw two cards, then discard two cards.\nFlashback {2}{R}", keywords: ["Flashback"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 4);

        Run(engine, new CastSpellAction(0, looting.InstanceId));
        ResolveTopOfStack(engine);
        var discardChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, discardChoice.ChoiceId, discardChoice.EligibleCardInstanceIds.Take(2).ToArray()));
        Assert.Equal(Zone.Graveyard, looting.CurrentZone);

        Run(engine, new CastSpellAction(0, looting.InstanceId, CastOption: CastOptionKind.Flashback));
        ResolveTopOfStack(engine);
        var secondChoice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, secondChoice.ChoiceId, secondChoice.EligibleCardInstanceIds.Take(2).ToArray()));
        Assert.Equal(Zone.Exile, looting.CurrentZone);
    }

    [Fact]
    public void P24_PeerIntoTheAbyss_ShouldDrawHalfLibraryAndLoseHalfLifeRoundedUp()
    {
        var (engine, state) = CreateMatch();
        state.Players[0].Life = 39;
        state.Players[0].Library.Clear();
        for (var n = 0; n < 7; n++)
            state.CreateCardInstance(Def($"card-{n}", $"Card {n}", ["Sorcery"]), 0, Zone.Library);
        var peer = state.CreateCardInstance(Def("peer", "Peer into the Abyss", ["Sorcery"], "{4}{B}{B}{B}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 7);

        Run(engine, new CastSpellAction(0, peer.InstanceId, TargetIds: [0]));
        ResolveTopOfStack(engine);

        Assert.Equal(4, state.Players[0].Hand.Count);
        Assert.Equal(3, state.Players[0].Library.Count);
        Assert.Equal(19, state.Players[0].Life); // 39 - ceil(39/2) = 39 - 20 = 19
    }

    [Fact]
    public void P24_Abrade_ShouldDamageCreatureOrDestroyArtifactByMode()
    {
        var (engine, state) = CreateMatch();
        var creature = state.CreateCardInstance(Def("bear", "Bear", ["Creature"], basePower: "2", baseToughness: "3"), 1, Zone.Battlefield);
        var artifact = state.CreateCardInstance(Def("ring", "Sol Ring", ["Artifact"]), 1, Zone.Battlefield);
        var abrade1 = state.CreateCardInstance(Def("abrade1", "Abrade", ["Instant"], "{1}{R}"), 0, Zone.Hand);
        var abrade2 = state.CreateCardInstance(Def("abrade2", "Abrade", ["Instant"], "{1}{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 4);

        Run(engine, new CastSpellAction(0, abrade1.InstanceId, TargetIds: [creature.InstanceId], SelectedModes: [0]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, creature.CurrentZone);

        Run(engine, new CastSpellAction(0, abrade2.InstanceId, TargetIds: [artifact.InstanceId], SelectedModes: [1]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Graveyard, artifact.CurrentZone);
    }

    [Fact]
    public void P24_JeskasWill_ShouldAllowBothModesOnlyWhenControllingCommander()
    {
        var (engine, state) = CreateMatch();
        for (var n = 0; n < 4; n++)
            state.CreateCardInstance(Def($"opp-h-{n}", $"Opp Hand {n}", ["Instant"]), 1, Zone.Hand);
        var jeska = state.CreateCardInstance(Def("jeska", "Jeska's Will", ["Sorcery"], "{2}{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 3);

        AssertRejected(engine, new CastSpellAction(0, jeska.InstanceId, TargetIds: [1], SelectedModes: [0, 1]), ActionErrorCode.InvalidModes);

        state.CreateCardInstance(Def("prosper", "Prosper, Tome-Bound", ["Creature"]), 0, Zone.Battlefield, isCommander: true);
        Run(engine, new CastSpellAction(0, jeska.InstanceId, TargetIds: [1], SelectedModes: [0, 1]));
        ResolveTopOfStack(engine);

        Assert.Equal(4, state.Players[0].ManaPool.Red);
        Assert.Equal(3, state.Players[0].Exile.Count(id => state.GetCard(id).ExilePlayPermission?.Expiry == ExilePlayExpiry.EndOfCurrentTurn));
    }

    [Fact]
    public void P24_YouFindSomePrisoners_ShouldDestroyArtifactOrExileThreeAndLetMePlayOneWithAnyMana()
    {
        var (engine, state) = CreateMatch();
        var oppSpell = state.CreateCardInstance(Def("opp-blue", "Counterspell", ["Instant"], "{U}{U}", manaValue: 2, colors: ["U"]), 1, Zone.Library);
        var prisoners = state.CreateCardInstance(Def("prisoners", "You Find Some Prisoners", ["Instant"], "{1}{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, prisoners.InstanceId, TargetIds: [1], SelectedModes: [1]));
        ResolveTopOfStack(engine);
        var choice = Assert.Single(state.PendingCardChoices);
        Assert.Contains(oppSpell.InstanceId, choice.EligibleCardInstanceIds);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [oppSpell.InstanceId]));

        Assert.NotNull(oppSpell.ExilePlayPermission);
        Assert.True(oppSpell.ExilePlayPermission!.SpendManaAsAnyColor);
        Assert.Equal(0, oppSpell.ExilePlayPermission.AllowedPlayerId);
    }

    [Fact]
    public void P24_BloodsoakedInsight_ShouldReduceCostByOpponentsLifeLostAndExileThreePlayableWithAnyMana()
    {
        var (engine, state) = CreateMatch();
        state.Players[1].LifeLostThisTurn = 5;
        var insight = state.CreateCardInstance(Def("insight", "Bloodsoaked Insight // Sanguine Morass", ["Sorcery"], "{5}{B/R}{B/R}", manaValue: 7), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, insight.InstanceId, TargetIds: [1]));
        ResolveTopOfStack(engine);

        Assert.Equal(0, state.Players[0].ManaPool.Total);
        Assert.Equal(3, state.Players[1].Exile.Count(id =>
            state.GetCard(id).ExilePlayPermission is { AllowedPlayerId: 0, SpendManaAsAnyColor: true, Expiry: ExilePlayExpiry.EndOfAllowedPlayerNextTurn }));
    }

    [Fact]
    public void P24_BonusRound_ShouldCopyInstantOrSorceryForAnyPlayerThisTurn()
    {
        var (engine, state) = CreateMatch();
        var bonus = state.CreateCardInstance(Def("bonus", "Bonus Round", ["Sorcery"], "{1}{R}{R}"), 0, Zone.Hand);
        var bolt = state.CreateCardInstance(Def("bolt", "Lightning Bolt", ["Instant"], "{R}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 4);

        Run(engine, new CastSpellAction(0, bonus.InstanceId));
        ResolveTopOfStack(engine);
        Run(engine, new CastSpellAction(0, bolt.InstanceId, TargetIds: [1]));
        var redirectChoice = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, redirectChoice.ChoiceId, null, TargetIsPlayer: false));

        ResolveTopOfStack(engine);
        ResolveTopOfStack(engine);
        Assert.Equal(34, state.Players[1].Life);
    }

    [Fact]
    public void P24_PastInFlames_ShouldGrantFlashbackOnlyToInstantsAndSorceriesAlreadyInGraveyard()
    {
        var (engine, state) = CreateMatch();
        var ritual = state.CreateCardInstance(Def("ritual", "Dark Ritual", ["Instant"], "{B}"), 0, Zone.Graveyard);
        var creature = state.CreateCardInstance(Def("bear", "Bear", ["Creature"], "{1}{B}"), 0, Zone.Graveyard);
        var pif = state.CreateCardInstance(Def("pif", "Past in Flames", ["Sorcery"], "{3}{R}",
            oracleText: "Each instant and sorcery card in your graveyard gains flashback until end of turn.\nFlashback {4}{R}", keywords: ["Flashback"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);

        Run(engine, new CastSpellAction(0, pif.InstanceId));
        ResolveTopOfStack(engine);

        Assert.True(ritual.GrantedFlashbackUntilEndOfTurn);
        Assert.False(creature.GrantedFlashbackUntilEndOfTurn);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Run(engine, new CastSpellAction(0, ritual.InstanceId, CastOption: CastOptionKind.Flashback));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, ritual.CurrentZone);
        Assert.Equal(3, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void P24_TendrilsOfAgony_ShouldCopyForPreviousSpellsAndDrainTwoPerCopy()
    {
        var (engine, state) = CreateMatch();
        var earlier = state.CreateCardInstance(Def("early", "Earlier Instant", ["Instant"]), 0, Zone.Hand);
        Run(engine, new CastSpellAction(0, earlier.InstanceId));
        ResolveTopOfStack(engine);

        var tendrils = state.CreateCardInstance(Def("tendrils", "Tendrils of Agony", ["Sorcery"], "{2}{B}{B}"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 4);
        Run(engine, new CastSpellAction(0, tendrils.InstanceId, TargetIds: [1]));

        PassUntil(engine, s => s.PendingTargetChoices.Count > 0, "copia de Storm abre elección de objetivo");
        var redirect = Assert.Single(state.PendingTargetChoices);
        Run(engine, new ResolveTargetChoiceAction(0, redirect.ChoiceId, null, TargetIsPlayer: false));

        ResolveTopOfStack(engine); // copy
        ResolveTopOfStack(engine); // original
        Assert.Equal(36, state.Players[1].Life);
        Assert.Equal(44, state.Players[0].Life);
    }

    [Fact]
    public void P24_ZenithFestival_ShouldSupportHarmonizeFromGraveyardWithCreatureTapDiscount()
    {
        var (engine, state) = CreateMatch();
        var bigCreature = state.CreateCardInstance(Def("big", "Big Creature", ["Creature"], basePower: "3", baseToughness: "3"), 0, Zone.Battlefield);
        var zenith = state.CreateCardInstance(Def("zenith", "Zenith Festival", ["Sorcery"], "{X}{R}{R}",
            oracleText: "Exile the top X cards of your library. You may play them until the end of your next turn.\nHarmonize {X}{R}{R}"), 0, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);

        Run(engine, new CastSpellAction(0, zenith.InstanceId, XValue: 3, AdditionalCostCardId: bigCreature.InstanceId, CastOption: CastOptionKind.Harmonize));
        ResolveTopOfStack(engine);

        Assert.True(bigCreature.IsTapped);
        Assert.Equal(Zone.Exile, zenith.CurrentZone);
        Assert.Equal(3, state.Players[0].Exile.Count(id =>
            id != zenith.InstanceId && state.GetCard(id).ExilePlayPermission?.Expiry == ExilePlayExpiry.EndOfAllowedPlayerNextTurn));
    }

    [Fact]
    public void P24_ImprovisationCapstone_ShouldExileUntilTotalMvFourAndTriggerParadigmNextMain1()
    {
        var (engine, state) = CreateMatch();
        state.Players[0].Library.Clear();
        var filler = state.CreateCardInstance(Def("f", "Bottom Card", ["Sorcery"], "{R}", manaValue: 1), 0, Zone.Library);
        var nextSpell = state.CreateCardInstance(Def("s2", "Four MV Spell", ["Sorcery"], "{3}{R}", manaValue: 4), 0, Zone.Library);
        var land = state.CreateCardInstance(Def("l1", "Mountain", ["Land"], manaValue: 0), 0, Zone.Library);
        var smallSpell = state.CreateCardInstance(Def("s1", "Two MV Spell", ["Instant"], "{1}{R}", manaValue: 2), 0, Zone.Library);
        var smallSpell2 = state.CreateCardInstance(Def("s3", "Two MV Spell 2", ["Instant"], "{1}{R}", manaValue: 2), 0, Zone.Library);
        var capstone = state.CreateCardInstance(Def("cap", "Improvisation Capstone", ["Sorcery"], "{5}{R}{R}", manaValue: 7), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 7);

        Run(engine, new CastSpellAction(0, capstone.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(Zone.Exile, capstone.CurrentZone);
        Assert.Contains(capstone.InstanceId, state.Players[0].ParadigmExiledCardIds);
        Assert.True(smallSpell2.ExilePlayPermission?.FreeCast);
        Assert.True(smallSpell.ExilePlayPermission?.FreeCast);
        Assert.Equal(Zone.Library, land.CurrentZone);

        AdvanceToTurnStep(engine, 3, TurnStep.Main1);
        Assert.Contains(state.Stack, item => item.TriggerKey == "improvisation_capstone_paradigm");
        ResolveTopOfStack(engine);
        var opt = Assert.Single(state.PendingOptionChoices);
        Run(engine, new ResolveOptionChoiceAction(0, opt.ChoiceId, 0));
        ResolveTopOfStack(engine); // free Paradigm copy resolves
        Assert.Equal(Zone.Exile, nextSpell.CurrentZone);
        Assert.True(nextSpell.ExilePlayPermission?.FreeCast);
        Assert.Equal(Zone.Library, filler.CurrentZone);
    }

    private static (GameEngine Engine, GameState State) CreateMatch(int playerCount = 2)
    {
        var state = new GameState(Enumerable.Range(0, playerCount).Select(index => new PlayerState(index, $"J{index + 1}")).ToList());
        foreach (var player in state.Players)
        {
            for (var index = 0; index < 10; index++)
                state.CreateCardInstance(Def($"forest-{player.PlayerId}-{index}", "Forest", ["Land"], subtypes: ["Forest"]), player.PlayerId, Zone.Library);
        }

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition Def(
        string id, string name, string[] types, string manaCost = "",
        string[]? subtypes = null, string oracleText = "", decimal manaValue = 0,
        string[]? keywords = null, string[]? colors = null,
        string? basePower = null, string? baseToughness = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = manaValue,
        TypeLine = string.Join(" ", types.Concat(subtypes ?? [])),
        Types = types, Subtypes = subtypes ?? [],
        BasePower = basePower, BaseToughness = baseToughness,
        Colors = colors ?? [], OracleText = oracleText, Keywords = keywords ?? []
    };
}
