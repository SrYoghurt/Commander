using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: Pruebas de cierre para las 25 tierras no básicas pendientes de Multiverse_Reforged.txt
/// (4 fetchlands, 6 filterlands, 5 checklands, 5 shocklands y 5 tierras especiales).
/// </summary>
public sealed class MultiverseCompletionLandsTests
{
    [Fact]
    public void P21_Multiverse_Fetchlands_And_FilterLands_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        string[] fetches = ["Flooded Strand", "Marsh Flats", "Polluted Delta", "Scalding Tarn"];
        string[] subtypes = ["Plains", "Island", "Swamp", "Mountain"];
        foreach (var sub in subtypes)
            state.CreateCardInstance(Basic(sub), 0, Zone.Library);

        foreach (var fetchName in fetches)
        {
            var land = state.CreateCardInstance(Land(fetchName, ""), 0, Zone.Battlefield);
            Run(engine, new ActivateAbilityAction(0, land.InstanceId, 0));
            ResolveTopOfStack(engine);
            var search = Assert.Single(state.PendingLibrarySearches);
            Assert.NotEmpty(search.EligibleCardInstanceIds);
            Run(engine, new ResolveLibrarySearchAction(0, search.SearchId, []));
        }

        (string Name, ManaColor Pay)[] filters =
        [
            ("Graven Cairns", ManaColor.Black),
            ("Mystic Gate", ManaColor.White),
            ("Cascade Bluffs", ManaColor.Blue),
            ("Fetid Heath", ManaColor.White),
            ("Rugged Prairie", ManaColor.Red),
            ("Sunken Ruins", ManaColor.Blue)
        ];
        foreach (var (name, pay) in filters)
        {
            var filter = state.CreateCardInstance(Land(name, "{T}: Add {C}."), 0, Zone.Battlefield);
            state.Players[0].ManaPool.Empty();
            state.Players[0].ManaPool.Add(pay, 1);
            Run(engine, new ActivateAbilityAction(0, filter.InstanceId, 1));
            Assert.Equal(2, state.Players[0].ManaPool.Total);
        }
    }

    [Fact]
    public void P21_Multiverse_Checklands_And_Shocklands_ShouldRespectEntryConditions()
    {
        var (engine, state) = CreateMain1();
        state.Players[0].BonusLandsThisTurn += 30;

        (string Name, string Oracle, string BasicSubtype)[] checklands =
        [
            ("Clifftop Retreat", "This land enters tapped unless you control a Mountain or a Plains.\n{T}: Add {R} or {W}.", "Mountain"),
            ("Drowned Catacomb", "This land enters tapped unless you control an Island or a Swamp.\n{T}: Add {U} or {B}.", "Island"),
            ("Glacial Fortress", "This land enters tapped unless you control a Plains or an Island.\n{T}: Add {W} or {U}.", "Plains"),
            ("Isolated Chapel", "This land enters tapped unless you control a Plains or a Swamp.\n{T}: Add {W} or {B}.", "Swamp"),
            ("Sulfur Falls", "This land enters tapped unless you control an Island or a Mountain.\n{T}: Add {U} or {R}.", "Mountain")
        ];

        foreach (var (name, oracle, sub) in checklands)
        {
            var (e, s) = CreateMain1();
            s.Players[0].BonusLandsThisTurn += 5;
            var def = Land(name, oracle);
            var tapped = s.CreateCardInstance(def, 0, Zone.Hand);
            Run(e, new PlayLandAction(0, tapped.InstanceId));
            Assert.True(tapped.IsTapped, $"{name} debe entrar girada sin {sub}");
            s.CreateCardInstance(Basic(sub), 0, Zone.Battlefield);
            var untapped = s.CreateCardInstance(def, 0, Zone.Hand);
            Run(e, new PlayLandAction(0, untapped.InstanceId));
            Assert.False(untapped.IsTapped, $"{name} debe entrar enderezada controlando {sub}");
        }

        (string Name, string[] Subtypes)[] shocklands =
        [
            ("Godless Shrine", ["Plains", "Swamp"]),
            ("Hallowed Fountain", ["Plains", "Island"]),
            ("Sacred Foundry", ["Mountain", "Plains"]),
            ("Steam Vents", ["Island", "Mountain"]),
            ("Watery Grave", ["Island", "Swamp"])
        ];

        foreach (var (name, subs) in shocklands)
        {
            var def = Land(name, "As this land enters, you may pay 2 life. If you don't, it enters tapped.", subs);
            var lifeBefore = state.Players[0].Life;
            var shockUntapped = state.CreateCardInstance(def, 0, Zone.Hand);
            Run(engine, new PlayLandAction(0, shockUntapped.InstanceId, PayLifeToEnterUntapped: true));
            Assert.False(shockUntapped.IsTapped);
            Assert.Equal(lifeBefore - 2, state.Players[0].Life);
        }
    }

    [Fact]
    public void P21_Multiverse_SpecialUtilityLands_ShouldWork()
    {
        var (engine, state) = CreateMain1();
        var p0 = state.Players[0];

        // Great Hall of the Citadel: {1}, {T} -> 2 colored mana for legendary spells
        var hall = state.CreateCardInstance(Land("Great Hall of the Citadel", "{T}: Add {C}."), 0, Zone.Battlefield);
        p0.ManaPool.Add(ManaColor.Colorless, 1);
        Run(engine, new ActivateAbilityAction(0, hall.InstanceId, 0, ManaChoices: [ManaColor.White, ManaColor.Blue]));
        Assert.Equal(1, p0.LegendarySpellManaPool.White);
        Assert.Equal(1, p0.LegendarySpellManaPool.Blue);

        // Interplanar Beacon: rejects duplicate colors, accepts 2 different colors for PW spells, +1 life on PW cast
        var beacon = state.CreateCardInstance(Land("Interplanar Beacon", "{T}: Add {C}."), 0, Zone.Battlefield);
        p0.ManaPool.Add(ManaColor.Colorless, 1);
        AssertRejected(engine, new ActivateAbilityAction(0, beacon.InstanceId, 0, ManaChoices: [ManaColor.Red, ManaColor.Red]),
            ActionErrorCode.InvalidAbilityActivation);
        Run(engine, new ActivateAbilityAction(0, beacon.InstanceId, 0, ManaChoices: [ManaColor.Red, ManaColor.Blue]));
        Assert.Equal(1, p0.PlaneswalkerSpellManaPool.Red);
        Assert.Equal(1, p0.PlaneswalkerSpellManaPool.Blue);

        var pwSpell = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "pw-cast", ScryfallId = "pw-cast", Name = "Dack Fayden",
            ManaCost = "{1}{U}{R}", Supertypes = ["Legendary"], Types = ["Planeswalker"], BaseLoyalty = "3"
        }, 0, Zone.Hand);
        p0.ManaPool.Add(ManaColor.Colorless, 1);
        var lifeBeforePw = p0.Life;
        Run(engine, new CastSpellAction(0, pwSpell.InstanceId));
        while (state.Stack.Count > 0) ResolveTopOfStack(engine);
        Assert.Equal(lifeBeforePw + 1, p0.Life);

        // Plaza of Heroes: color among own legendaries + exile for Hexproof/Indestructible on legendary creature
        var legend = state.CreateCardInstance(new CardDefinition
        {
            OracleId = "leg", ScryfallId = "leg", Name = "Legend Knight",
            ManaCost = "{W}", Supertypes = ["Legendary"], Types = ["Creature"], Colors = ["W"], BasePower = "2", BaseToughness = "2"
        }, 0, Zone.Battlefield);
        var plaza = state.CreateCardInstance(Land("Plaza of Heroes", "{T}: Add {C}."), 0, Zone.Battlefield);
        Assert.Contains(ManaColor.White, ManaProductionRules.GetAvailableTapColors(state, plaza));
        p0.ManaPool.Add(ManaColor.Colorless, 3);
        Run(engine, new ActivateAbilityAction(0, plaza.InstanceId, 1, [legend.InstanceId]));
        ResolveTopOfStack(engine);
        Assert.Equal(Zone.Exile, plaza.CurrentZone);
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, legend, "Hexproof"));
        Assert.True(CardCharacteristicEvaluator.HasKeyword(state, legend, "Indestructible"));

        // Reflecting Pool: produces colors of own lands without infinite recursion
        var pool1 = state.CreateCardInstance(Land("Reflecting Pool", ""), 0, Zone.Battlefield);
        state.CreateCardInstance(Land("Reflecting Pool", ""), 0, Zone.Battlefield);
        state.CreateCardInstance(Basic("Swamp"), 0, Zone.Battlefield);
        Assert.Contains(ManaColor.Black, ManaProductionRules.GetAvailableTapColors(state, pool1));
        Assert.DoesNotContain(ManaColor.Green, ManaProductionRules.GetAvailableTapColors(state, pool1));

        // Spire of Industry: colored mana only with artifact + 1 life cost
        var spire = state.CreateCardInstance(Land("Spire of Industry", "{T}: Add {C}.\n{T}, Pay 1 life: Add one mana of any color. Activate only if you control an artifact."), 0, Zone.Battlefield);
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(state, spire));
        state.CreateCardInstance(new CardDefinition { OracleId = "sr", ScryfallId = "sr", Name = "Sol Ring", Types = ["Artifact"] }, 0, Zone.Battlefield);
        Assert.Contains(ManaColor.Blue, ManaProductionRules.GetAvailableTapColors(state, spire));
        var lifeBeforeSpire = p0.Life;
        Run(engine, new TapPermanentForManaAction(0, spire.InstanceId, ManaColor.Blue));
        Assert.Equal(lifeBeforeSpire - 1, p0.Life);
    }

    private static (GameEngine Engine, GameState State) CreateMain1()
    {
        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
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

    private static CardDefinition Basic(string subtype) => new()
    {
        OracleId = $"basic-{subtype.ToLowerInvariant()}",
        ScryfallId = $"basic-{subtype.ToLowerInvariant()}",
        Name = subtype, Supertypes = ["Basic"], Types = ["Land"], Subtypes = [subtype]
    };
}
