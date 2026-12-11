using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Effects;

public sealed class MultiDeckStapleTriggersTests
{
    [Fact]
    public void P21_AuthorityOfTheConsuls_BalefulStrix_And_BloodSeeker_ShouldTriggerOnCreatureEtb()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("ac", "Authority of the Consuls", "{W}", ["Enchantment"], []), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("bs", "Blood Seeker", "{1}{B}", ["Creature"], ["Vampire"], power: "1", toughness: "1"), 1, Zone.Battlefield);
        var strix = state.CreateCardInstance(Def("st", "Baleful Strix", "{U}{B}", ["Artifact", "Creature"], ["Bird"], power: "1", toughness: "1"), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 1);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        var p0HandBefore = state.Players[0].Hand.Count;

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, strix.InstanceId)).IsSuccess);
        ResolveAllStack(engine);

        Assert.Equal(Zone.Battlefield, strix.CurrentZone);
        Assert.True(strix.IsTapped); // Authority of the Consuls hace entrar giradas a criaturas rivales
        Assert.Equal(41, state.Players[1].Life); // Authority +1 vida
        Assert.Equal(39, state.Players[0].Life); // Blood Seeker -1 vida
        Assert.Equal(p0HandBefore, state.Players[0].Hand.Count); // Baleful Strix roba 1 (-1 lanzada +1 robada)
    }

    [Fact]
    public void P21_DrawPunishers_And_ConsecratedSphinx_ShouldTriggerOnOpponentDraw()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("ud", "Underworld Dreams", "{B}{B}{B}", ["Enchantment"], []), 1, Zone.Battlefield);
        var needle = state.CreateCardInstance(Def("rn", "Razorkin Needlehead", "{R}{R}", ["Creature"], ["Human"], power: "2", toughness: "2", colorIdentity: ["R"]), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("kp", "Kederekt Parasite", "{B}", ["Creature"], ["Horror"], power: "1", toughness: "1"), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("cs", "Consecrated Sphinx", "{4}{U}{U}", ["Creature"], ["Sphinx"], power: "4", toughness: "6"), 1, Zone.Battlefield);

        // Razorkin Needlehead solo tiene First strike en el turno de su controlador (turno de J0 -> no tiene)
        Assert.DoesNotContain("First strike", CardCharacteristicEvaluator.GetEffectiveKeywords(state, needle));

        // J0 roba 2 cartas (Night's Whisper) -> disparan Underworld Dreams, Razorkin, Kederekt (controla permanente rojo) y Sphinx
        var drawSpell = state.CreateCardInstance(Def("nw", "Night's Whisper", "{1}{B}", ["Sorcery"], []), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var p1HandBefore = state.Players[1].Hand.Count;

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, drawSpell.InstanceId)).IsSuccess);
        var sphinxChoicesHandled = 0;
        var guard = 0;
        while ((state.Stack.Count > 0 || state.PendingOptionChoices.Count > 0) && guard++ < 60)
        {
            if (state.PendingOptionChoices.Count > 0)
            {
                var choice = state.PendingOptionChoices[0];
                var pick = sphinxChoicesHandled++ == 0 ? 0 : 1; // aceptar 1.º (+2 cartas), declinar 2.º (+0)
                Assert.True(engine.ExecuteAction(new ResolveOptionChoiceAction(choice.PlayerId, choice.ChoiceId, pick)).IsSuccess);
                continue;
            }
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));
        }

        // Night's Whisper (-2 vida) + 2 cartas robadas * 3 castigadores (-6 daño) = 32 vida
        Assert.Equal(32, state.Players[0].Life);
        Assert.Equal(2, sphinxChoicesHandled);
        Assert.Equal(p1HandBefore + 2, state.Players[1].Hand.Count);
    }

    [Fact]
    public void P21_NightshadeHarvester_HornOfGreed_AmuletOfVigor_And_Manabarbs_ShouldTriggerOnLands()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        var harvester = state.CreateCardInstance(Def("nh", "Nightshade Harvester", "{3}{B}", ["Creature"], ["Elf"], power: "2", toughness: "2"), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("hg", "Horn of Greed", "{3}", ["Artifact"], []), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("av", "Amulet of Vigor", "{1}", ["Artifact"], []), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("mb", "Manabarbs", "{3}{R}", ["Enchantment"], []), 1, Zone.Battlefield);

        var tapland = state.CreateCardInstance(Def("tl", "Barren Moor", "", ["Land"], [], "This land enters tapped.\n{T}: Add {B}."), 0, Zone.Hand);
        var p0HandBefore = state.Players[0].Hand.Count;

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, tapland.InstanceId)).IsSuccess);
        ResolveAllStack(engine);

        Assert.False(tapland.IsTapped); // Amulet of Vigor enderezó la tierra girada
        Assert.Equal(39, state.Players[0].Life); // Nightshade Harvester -1 vida
        Assert.Equal(1, harvester.Counters.GetValueOrDefault(CounterType.PlusOnePlusOne));
        Assert.Equal(p0HandBefore, state.Players[0].Hand.Count); // Horn of Greed robó 1 (-1 jugada +1 robada)

        // Girar la tierra para maná dispara Manabarbs -> 1 daño adicional
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, tapland.InstanceId, ManaColor.Black)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(38, state.Players[0].Life);

        // Rampant Growth NO dispara Horn of Greed (no se "jugó" la tierra)
        var ramp = state.CreateCardInstance(Def("rg", "Rampant Growth", "{1}{G}", ["Sorcery"], []), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        var handBeforeRamp = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, ramp.InstanceId)).IsSuccess);
        ResolveTop(engine);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, [state.Players[0].Library[0]])).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(handBeforeRamp - 1, state.Players[0].Hand.Count);
    }

    [Fact]
    public void P21_MorbidOpportunist_OathOfGideon_PrismariPianist_Hermes_And_GuardianProject_ShouldResolve()
    {
        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(Def("mo", "Morbid Opportunist", "{2}{B}", ["Creature"], ["Human"], power: "1", toughness: "3"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("gp", "Guardian Project", "{3}{G}", ["Enchantment"], []), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("pp", "Prismari Pianist", "{1}{R}{R}", ["Creature"], ["Djinn"], power: "2", toughness: "2"), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("hm", "Hermes, Overseer of Elpis", "{3}{U}", ["Creature"], ["Wizard"], power: "2", toughness: "4"), 0, Zone.Battlefield);

        // Oath of Gideon ETB crea 2 Kor Ally y da +1 lealtad a Planeswalkers propios
        var oath = state.CreateCardInstance(Def("og", "Oath of Gideon", "{2}{W}", ["Enchantment"], []), 0, Zone.Hand);
        var pw = state.CreateCardInstance(Def("pw", "Jace, Test", "{2}{U}", ["Planeswalker"], ["Jace"], loyalty: "3"), 0, Zone.Hand);
        var uniqueBear = state.CreateCardInstance(Def("ub", "Unique Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 0, Zone.Hand);
        var dupeBear = state.CreateCardInstance(Def("db", "Unique Bear", "{1}{G}", ["Creature"], ["Bear"], power: "2", toughness: "2"), 0, Zone.Hand);
        var bigSpell = state.CreateCardInstance(Def("bs", "Brass's Bounty", "{6}{R}", ["Sorcery"], [], mv: 7), 0, Zone.Hand);

        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 20);

        // Oath of Gideon (no criatura -> Hermes crea Bird 1/1; ETB crea 2 Kor Ally)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, oath.InstanceId)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(2, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Kor Ally"));
        Assert.Equal(1, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Bird"));

        // Planeswalker entra con 3 + 1 = 4 lealtad gracias a Oath of Gideon
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, pw.InstanceId)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(4, pw.Counters.GetValueOrDefault(CounterType.Loyalty));

        // Guardian Project roba con la primera copia de Unique Bear, NO con la segunda
        var handBeforeFirst = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, uniqueBear.InstanceId)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(handBeforeFirst, state.Players[0].Hand.Count); // -1 lanzada +1 robada

        var handBeforeDupe = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, dupeBear.InstanceId)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(handBeforeDupe - 1, state.Players[0].Hand.Count); // no robó por duplicado

        // Prismari Pianist crea 3 Elementales 1/1 al lanzar sorcery MV 7
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bigSpell.InstanceId)).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(3, state.Battlefield.Count(id => state.GetCard(id).Definition.Name == "Elemental"));

        // Morbid Opportunist roba solo 1 vez aunque mueran dos criaturas en el mismo turno
        var bolt1 = state.CreateCardInstance(Def("b1", "Lightning Bolt", "{R}", ["Instant"], []), 0, Zone.Hand);
        var bolt2 = state.CreateCardInstance(Def("b2", "Lightning Bolt", "{R}", ["Instant"], []), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        var handBeforeKills = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt1.InstanceId, [uniqueBear.InstanceId])).IsSuccess);
        ResolveAllStack(engine);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt2.InstanceId, [dupeBear.InstanceId])).IsSuccess);
        ResolveAllStack(engine);
        Assert.Equal(handBeforeKills - 1, state.Players[0].Hand.Count); // -2 bolts +1 solo robo de Morbid Opportunist
    }

    private static (GameEngine Engine, GameState State) CreateTwoPlayerMain1()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = Def("f", "Forest", "", ["Land"], ["Forest"], supertypes: ["Basic"]);
        foreach (var p in players)
            for (var i = 0; i < 20; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        var guard = 0;
        while (state.CurrentStep != TurnStep.Main1 && guard++ < 40)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));
        return (engine, state);
    }

    private static void ResolveTop(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
    }

    private static void ResolveAllStack(GameEngine engine)
    {
        var guard = 0;
        while (engine.State.Stack.Count > 0 && guard++ < 40)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string oracleText = "", decimal mv = 0, string? power = null, string? toughness = null,
        string? loyalty = null, string[]? colorIdentity = null, string[]? supertypes = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = subtypes.Length == 0 ? string.Join(" ", types) : $"{string.Join(" ", types)} — {string.Join(" ", subtypes)}",
        Supertypes = supertypes ?? [], Types = types, Subtypes = subtypes, OracleText = oracleText,
        BasePower = power, BaseToughness = toughness, BaseLoyalty = loyalty,
        Colors = colorIdentity ?? [], ColorIdentity = colorIdentity ?? []
    };
}
