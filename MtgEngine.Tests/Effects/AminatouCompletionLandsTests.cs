using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: Pruebas de cierre para las 13 tierras no básicas pendientes de Aminatou_control_B3.txt.
/// </summary>
public sealed class AminatouCompletionLandsTests
{
    [Fact]
    public void P21_Aminatou_Painlands_GrandColiseum_And_StartingTown_ShouldWork()
    {
        var (engine, state) = CreateMain1(2);
        var p0 = state.Players[0];
        p0.BonusLandsThisTurn += 20;

        (string Name, string Oracle, ManaColor Colored)[] painlands =
        [
            ("Adarkar Wastes", "{T}: Add {C}.\n{T}: Add {W} or {U}. This land deals 1 damage to you.", ManaColor.White),
            ("Caves of Koilos", "{T}: Add {C}.\n{T}: Add {W} or {B}. This land deals 1 damage to you.", ManaColor.Black),
            ("Underground River", "{T}: Add {C}.\n{T}: Add {U} or {B}. This land deals 1 damage to you.", ManaColor.Blue)
        ];

        foreach (var (name, oracle, color) in painlands)
        {
            var land = state.CreateCardInstance(Land(name, oracle), 0, Zone.Battlefield);
            var lifeBefore = p0.Life;
            Run(engine, new TapPermanentForManaAction(0, land.InstanceId, color));
            Assert.Equal(lifeBefore - 1, p0.Life);
            land.IsTapped = false;
            Run(engine, new TapPermanentForManaAction(0, land.InstanceId, ManaColor.Colorless));
            Assert.Equal(lifeBefore - 1, p0.Life);
        }

        // Grand Coliseum: enters tapped, {T}: {C} free, {T}: any color deals 1 damage
        var coliseum = state.CreateCardInstance(Land("Grand Coliseum",
            "This land enters tapped.\n{T}: Add {C}.\n{T}: Add one mana of any color. This land deals 1 damage to you."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, coliseum.InstanceId));
        Assert.True(coliseum.IsTapped);
        coliseum.IsTapped = false;
        var lifeCol = p0.Life;
        Run(engine, new TapPermanentForManaAction(0, coliseum.InstanceId, ManaColor.Green));
        Assert.Equal(lifeCol - 1, p0.Life);

        // Starting Town: untapped on turns 1-3, tapped on turn 4+; colored costs 1 life
        p0.TurnsTaken = 3;
        var townEarly = state.CreateCardInstance(Land("Starting Town",
            "This land enters tapped unless it's your first, second, or third turn of the game.\n{T}: Add {C}.\n{T}, Pay 1 life: Add one mana of any color."), 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, townEarly.InstanceId));
        Assert.False(townEarly.IsTapped);
        var lifeTown = p0.Life;
        Run(engine, new TapPermanentForManaAction(0, townEarly.InstanceId, ManaColor.Red));
        Assert.Equal(lifeTown - 1, p0.Life);

        p0.TurnsTaken = 4;
        var townLate = state.CreateCardInstance(townEarly.Definition, 0, Zone.Hand);
        Run(engine, new PlayLandAction(0, townLate.InstanceId));
        Assert.True(townLate.IsTapped);
    }

    [Fact]
    public void P21_Aminatou_SurveilLands_Triome_Crowdlands_And_ConditionalLands_ShouldWork()
    {
        // Surveil lands: Meticulous Archive, Shadowy Backstreet, Undercity Sewers
        (string Name, string[] Subtypes)[] surveilLands =
        [
            ("Meticulous Archive", ["Plains", "Island"]),
            ("Shadowy Backstreet", ["Plains", "Swamp"]),
            ("Undercity Sewers", ["Island", "Swamp"])
        ];
        foreach (var (name, subs) in surveilLands)
        {
            var (e, s) = CreateMain1(2);
            var top = s.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
            var land = s.CreateCardInstance(Land(name, "This land enters tapped.\nWhen this land enters, surveil 1.", subs), 0, Zone.Hand);
            Run(e, new PlayLandAction(0, land.InstanceId));
            Assert.True(land.IsTapped);
            ResolveTopOfStack(e);
            var surveil = Assert.Single(s.PendingCardChoices);
            Run(e, new ResolveCardChoiceAction(0, surveil.ChoiceId, [top.InstanceId]));
            Assert.Equal(Zone.Graveyard, top.CurrentZone);
        }

        // Raffine's Tower: enters tapped, W/U/B, Cycling {3}
        var (eTri, sTri) = CreateMain1(2);
        sTri.CreateCardInstance(TestCards.Forest(), 0, Zone.Library);
        var towerDef = Land("Raffine's Tower", "This land enters tapped.\nCycling {3}", ["Plains", "Island", "Swamp"]);
        var towerPlay = sTri.CreateCardInstance(towerDef, 0, Zone.Hand);
        Run(eTri, new PlayLandAction(0, towerPlay.InstanceId));
        Assert.True(towerPlay.IsTapped);
        Assert.Contains(ManaColor.White, ManaProductionRules.GetAvailableTapColors(sTri, towerPlay));
        Assert.Contains(ManaColor.Blue, ManaProductionRules.GetAvailableTapColors(sTri, towerPlay));
        Assert.Contains(ManaColor.Black, ManaProductionRules.GetAvailableTapColors(sTri, towerPlay));
        var towerCycle = sTri.CreateCardInstance(towerDef, 0, Zone.Hand);
        sTri.Players[0].ManaPool.Add(ManaColor.Colorless, 3);
        var handBefore = sTri.Players[0].Hand.Count;
        Run(eTri, new ActivateHandAbilityAction(0, towerCycle.InstanceId, 0));
        ResolveTopOfStack(eTri);
        Assert.Equal(Zone.Graveyard, towerCycle.CurrentZone);
        Assert.Equal(handBefore, sTri.Players[0].Hand.Count);

        // Crowdlands: Sea of Clouds & Vault of Champions (tapped in 2P, untapped in 3P)
        foreach (var (name, oracle) in new[]
        {
            ("Sea of Clouds", "This land enters tapped unless you have two or more opponents.\n{T}: Add {W} or {U}."),
            ("Vault of Champions", "This land enters tapped unless you have two or more opponents.\n{T}: Add {W} or {B}.")
        })
        {
            var (e2p, s2p) = CreateMain1(2);
            var l2p = s2p.CreateCardInstance(Land(name, oracle), 0, Zone.Hand);
            Run(e2p, new PlayLandAction(0, l2p.InstanceId));
            Assert.True(l2p.IsTapped);

            var (e3p, s3p) = CreateMain1(3);
            var l3p = s3p.CreateCardInstance(Land(name, oracle), 0, Zone.Hand);
            Run(e3p, new PlayLandAction(0, l3p.InstanceId));
            Assert.False(l3p.IsTapped);
        }

        // Gleaming Bastion & Hidden Lair: colored mana on turn entered or with basic land; colorless only otherwise
        var (eCond, sCond) = CreateMain1(2);
        var bastion = sCond.CreateCardInstance(Land("Gleaming Bastion", ""), 0, Zone.Battlefield);
        var lair = sCond.CreateCardInstance(Land("Hidden Lair", ""), 0, Zone.Battlefield);
        Assert.Contains(ManaColor.White, ManaProductionRules.GetAvailableTapColors(sCond, bastion));
        Assert.Contains(ManaColor.Black, ManaProductionRules.GetAvailableTapColors(sCond, lair));
        sCond.TurnNumber = 5;
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(sCond, bastion));
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(sCond, lair));
        sCond.CreateCardInstance(new CardDefinition
        {
            OracleId = "basic-island", ScryfallId = "basic-island", Name = "Island",
            Supertypes = ["Basic"], Types = ["Land"], Subtypes = ["Island"]
        }, 0, Zone.Battlefield);
        Assert.Contains(ManaColor.Blue, ManaProductionRules.GetAvailableTapColors(sCond, bastion));
        Assert.Contains(ManaColor.Blue, ManaProductionRules.GetAvailableTapColors(sCond, lair));
    }

    private static (GameEngine Engine, GameState State) CreateMain1(int playerCount)
    {
        var players = Enumerable.Range(0, playerCount).Select(i => new PlayerState(i, $"J{i + 1}")).ToArray();
        var state = new GameState(players);
        var engine = new GameEngine(state);
        engine.StartMatch();
        state.CurrentPhase = TurnPhase.PrecombatMain;
        state.CurrentStep = TurnStep.Main1;
        state.ActivePlayerIndex = 0;
        state.PriorityPlayerIndex = 0;
        return (engine, state);
    }

    private static CardDefinition Land(string name, string oracle, string[]? subtypes = null) => new()
    {
        OracleId = name.ToLowerInvariant().Replace(' ', '-'),
        ScryfallId = name.ToLowerInvariant().Replace(' ', '-'),
        Name = name, Types = ["Land"], Subtypes = subtypes ?? [], OracleText = oracle
    };
}
