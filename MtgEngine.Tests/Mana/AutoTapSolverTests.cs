using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Mana;

public sealed class AutoTapSolverTests
{
    [Fact]
    public void SolveForSpell_ShouldRespectCostReductionAndNotOverTapLands()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];

        var baral = Def("baral", "Baral, Chief of Compliance", "{1}{U}", ["Creature"], [], "");
        var mountain = Def("m", "Mountain", "", ["Land"], ["Mountain"], "");
        var island = Def("i", "Island", "", ["Land"], ["Island"], "");
        var spell = Def("sp", "Cancel", "{2}{U}", ["Instant"], [], "");

        state.CreateCardInstance(baral, 0, Zone.Battlefield);
        var i1 = state.CreateCardInstance(island, 0, Zone.Battlefield).InstanceId;
        var m1 = state.CreateCardInstance(mountain, 0, Zone.Battlefield).InstanceId;
        var m2 = state.CreateCardInstance(mountain, 0, Zone.Battlefield).InstanceId;
        var spellCard = state.CreateCardInstance(spell, 0, Zone.Hand);

        // Coste {2}{U} reducido en {1} por Baral -> solo necesita 2 tierras ({1}{U}), no 3.
        var plan = AutoTapSolver.SolveForSpell(state, p0, spellCard, Zone.Hand);

        Assert.True(plan.CanAfford);
        Assert.Equal(2, plan.Taps.Count);
        Assert.Contains(plan.Taps, t => t.PermanentId == i1 && t.ChosenColor == ManaColor.Blue);
        Assert.Contains(plan.Taps, t => t.PermanentId == m1 || t.PermanentId == m2);

        // Consulta pura (CQS): ninguna tierra fue girada ni el pool mutado.
        Assert.All(state.Battlefield, id => Assert.False(state.GetCard(id).IsTapped));
        Assert.Equal(0, p0.ManaPool.Total);
    }

    [Fact]
    public void SolveForSpell_ShouldPreferBasicLandOverPainLandAndSkipSummoningSickCreature()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];

        var cityOfBrass = Def("cob", "City of Brass", "", ["Land"], [], "{T}: Add one mana of any color. Whenever City of Brass becomes tapped, it deals 1 damage to you.");
        var forest = Def("for", "Forest", "", ["Land"], ["Forest"], "");
        var elves = Def("elf", "Llanowar Elves", "{G}", ["Creature"], ["Elf"], "{T}: Add {G}.", "1", "1");
        var bolt = Def("bolt", "Giant Growth", "{G}", ["Instant"], [], "");

        var cobId = state.CreateCardInstance(cityOfBrass, 0, Zone.Battlefield).InstanceId;
        var forestId = state.CreateCardInstance(forest, 0, Zone.Battlefield).InstanceId;
        var elf = state.CreateCardInstance(elves, 0, Zone.Battlefield);
        elf.HasSummoningSickness = true;
        var growth = state.CreateCardInstance(bolt, 0, Zone.Hand);

        var plan = AutoTapSolver.SolveForSpell(state, p0, growth, Zone.Hand);
        Assert.True(plan.CanAfford);
        Assert.Single(plan.Taps);
        Assert.Equal(forestId, plan.Taps[0].PermanentId);
        Assert.Equal(0, plan.LifeCost);

        // Si solo queda el elfo con mareo de invocación, NO debe considerarlo disponible.
        state.GetCard(forestId).IsTapped = true;
        state.GetCard(cobId).IsTapped = true;
        var sickPlan = AutoTapSolver.SolveForSpell(state, p0, growth, Zone.Hand);
        Assert.False(sickPlan.CanAfford);
    }

    [Fact]
    public void SolveForSpell_ShouldIncludeCommanderTaxAndProjectToCardView()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];

        var cmdrDef = Def("cmdr", "Korvold, Fae-Cursed King", "{2}{B}{R}{G}", ["Creature"], ["Dragon"], "", "4", "4");
        var cmdr = state.CreateCardInstance(cmdrDef, 0, Zone.Command, isCommander: true);
        p0.CommanderIds.Add(cmdr.InstanceId);
        p0.CommanderCastCount[cmdr.InstanceId] = 1; // +2 tax -> {4}{B}{R}{G} = 7 maná

        string[] lands = ["Swamp", "Mountain", "Forest", "Swamp", "Mountain", "Forest"];
        foreach (var l in lands) state.CreateCardInstance(Def(l, l, "", ["Land"], [l], ""), 0, Zone.Battlefield);

        // Con 6 tierras no alcanza para 7 maná
        Assert.False(AutoTapSolver.SolveForSpell(state, p0, cmdr, Zone.Command).CanAfford);

        // Con la 7.ª tierra sí alcanza y PlayerViewState lo proyecta
        state.CreateCardInstance(Def("s7", "Swamp", "", ["Land"], ["Swamp"], ""), 0, Zone.Battlefield);
        var view = PlayerViewStateBuilder.Build(state, 0);
        var cmdrView = view.Players[0].CommandZone.Single();
        Assert.True(cmdrView.CanAffordWithAutoTap);
        Assert.Equal(7, cmdrView.AutoTapPreviewIds.Count);
    }

    [Fact]
    public void CountLegalTargetsAndMaxAffordableX_ShouldRespectTargetCapAndHexproof()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];
        p0.ManaPool.Add(ManaColor.Red, 1);
        p0.ManaPool.Add(ManaColor.Colorless, 6);

        var bear = Def("b", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var hexBear = Def("hb", "Slippery Bogle", "{G}", ["Creature"], ["Beast"], "", "1", "1", ["Hexproof"]);
        var xSpell = Def("xs", "Blaze", "{X}{R}", ["Sorcery"], [], "");

        state.CreateCardInstance(bear, 1, Zone.Battlefield);
        state.CreateCardInstance(hexBear, 1, Zone.Battlefield);
        var spell = state.CreateCardInstance(xSpell, 0, Zone.Hand);

        var legalCreatures = SpellTargetValidator.CountLegalTargets(state, 0, TargetKind.Creature);
        Assert.Equal(1, legalCreatures);
        Assert.Equal(6, SpellCostCalculator.GetMaxAffordableX(state, p0, spell, Zone.Hand));
        Assert.Equal(1, SpellCostCalculator.GetMaxAffordableX(state, p0, spell, Zone.Hand, maxLegalTargets: legalCreatures));
    }

    [Fact]
    public void CastSpellWithAutoTap_ShouldTapExactLandsRespectFloatingManaAndExcludeSacrificedPermanent()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];
        var swamp1 = state.CreateCardInstance(Def("s1", "Swamp", "", ["Land"], ["Swamp"], ""), 0, Zone.Battlefield);
        var swamp2 = state.CreateCardInstance(Def("s2", "Swamp", "", ["Land"], ["Swamp"], ""), 0, Zone.Battlefield);
        var forest = state.CreateCardInstance(Def("f1", "Forest", "", ["Land"], ["Forest"], ""), 0, Zone.Battlefield);
        var tutor = state.CreateCardInstance(Def("dt", "Demonic Tutor", "{1}{B}", ["Sorcery"], [], ""), 0, Zone.Hand);
        var engine = new MtgEngine.Core.Engine.GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;

        // Sin AutoTap falla con InsufficientMana cuando el pool está vacío
        var manualFail = engine.ExecuteAction(new MtgEngine.Core.Actions.CastSpellAction(0, tutor.InstanceId, AutoTap: false));
        Assert.Equal(MtgEngine.Core.Engine.ActionErrorCode.InsufficientMana, manualFail.ErrorCode);

        // Con AutoTap gira exactamente 2 tierras (incluido un Swamp) y pone el hechizo en la pila
        var autoResult = engine.ExecuteAction(new MtgEngine.Core.Actions.CastSpellAction(0, tutor.InstanceId, AutoTap: true));
        Assert.True(autoResult.IsSuccess, autoResult.ErrorReason);
        Assert.Equal(2, new[] { swamp1, swamp2, forest }.Count(c => c.IsTapped));
        Assert.Contains(new[] { swamp1, swamp2 }, c => c.IsTapped);
        Assert.Equal(0, p0.ManaPool.Total);
        Assert.Single(state.Stack);
    }

    [Fact]
    public void CastSpellWithAutoTap_ShouldSkipTappedLandsAndNotTapConvokedOrAdditionalCostPermanent()
    {
        var state = CreateTwoPlayerState();
        var p0 = state.Players[0];
        var dork = state.CreateCardInstance(Def("d", "Llanowar Elves", "{G}", ["Creature"], ["Elf"], "{T}: Add {G}.", "1", "1"), 0, Zone.Battlefield);
        var forest = state.CreateCardInstance(Def("f", "Forest", "", ["Land"], ["Forest"], ""), 0, Zone.Battlefield);
        var harrow = state.CreateCardInstance(Def("h", "Harrow", "{2}{G}", ["Instant"], [], ""), 0, Zone.Hand);
        var engine = new MtgEngine.Core.Engine.GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        p0.ManaPool.Add(ManaColor.Colorless, 2);

        // Si Harrow sacrifica el único Forest, AutoTap NO puede girar ese Forest; debe usar el elfo ({G})
        var result = engine.ExecuteAction(new MtgEngine.Core.Actions.CastSpellAction(
            0, harrow.InstanceId, AdditionalCostCardId: forest.InstanceId, AutoTap: true));
        Assert.True(result.IsSuccess, result.ErrorReason);
        Assert.True(dork.IsTapped);
        Assert.Equal(Zone.Graveyard, forest.CurrentZone);
    }

    [Fact]
    public void CastSpellWithAutoTap_ShouldFailWithInsufficientManaWhenSourcesAreNotEnough()
    {
        var state = CreateTwoPlayerState();
        state.CreateCardInstance(Def("s1", "Swamp", "", ["Land"], ["Swamp"], ""), 0, Zone.Battlefield);
        var tutor = state.CreateCardInstance(Def("dt", "Demonic Tutor", "{1}{B}", ["Sorcery"], [], ""), 0, Zone.Hand);
        var engine = new MtgEngine.Core.Engine.GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;

        var result = engine.ExecuteAction(new MtgEngine.Core.Actions.CastSpellAction(0, tutor.InstanceId, AutoTap: true));
        Assert.Equal(MtgEngine.Core.Engine.ActionErrorCode.InsufficientMana, result.ErrorCode);
        Assert.All(state.Battlefield, id => Assert.False(state.GetCard(id).IsTapped));
    }

    private static GameState CreateTwoPlayerState() =>
        new([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string oracleText, string? power = null, string? toughness = null, string[]? keywords = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes,
        OracleText = oracleText, BasePower = power, BaseToughness = toughness, Keywords = keywords ?? []
    };
}
