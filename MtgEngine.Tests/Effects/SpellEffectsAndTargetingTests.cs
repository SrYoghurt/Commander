using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class SpellEffectsAndTargetingTests
{
    [Fact]
    public void ManaProductionRules_ShouldExposeAvailableTapColorsForDualsAndAnyColor()
    {
        var forest = Def("f", "Forest", "", ["Land"], ["Forest"], "");
        var commandTower = Def("ct", "Command Tower", "", ["Land"], [], "{T}: Add one mana of any color in your commander's color identity.");
        var stompingGround = Def("sg", "Stomping Ground", "", ["Land"], ["Mountain", "Forest"], "({T}: Add {R} or {G}.)");
        var solRing = Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "{T}: Add {C}{C}.");

        Assert.Equal([ManaColor.Green], ManaProductionRules.GetAvailableTapColors(forest));
        Assert.Equal(5, ManaProductionRules.GetAvailableTapColors(commandTower).Count);
        Assert.Equal([ManaColor.Red, ManaColor.Green], ManaProductionRules.GetAvailableTapColors(stompingGround));
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(solRing));
    }

    [Fact]
    public void PlayLand_ShouldTapUnconditionalTaplandsAndKeepNormalLandsUntapped()
    {
        var tapland = Def("tb", "Temple of Abandon", "", ["Land"], [], "This land enters tapped.\n{T}: Add {R} or {G}.");
        var shockland = Def("sg", "Stomping Ground", "", ["Land"], ["Mountain", "Forest"], "As this land enters, you may pay 2 life. If you don't, it enters tapped.");
        var (engine, ids) = CreateEngineWithCards([tapland, shockland]);

        Assert.True(engine.ExecuteAction(new PlayLandAction(0, ids[0])).IsSuccess);
        Assert.True(engine.State.GetCard(ids[0]).IsTapped);

        engine.State.Players[0].LandsPlayedThisTurn = 0;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, ids[1], PayLifeToEnterUntapped: false)).IsSuccess);
        Assert.True(engine.State.GetCard(ids[1]).IsTapped);
        Assert.Equal(40, engine.State.Players[0].Life);

        var shockland2 = Def("sg2", "Overgrown Tomb", "", ["Land"], ["Swamp", "Forest"], "As this land enters, you may pay 2 life. If you don't, it enters tapped.");
        var shockland2Id = engine.State.CreateCardInstance(shockland2, 0, Zone.Hand).InstanceId;
        engine.State.Players[0].LandsPlayedThisTurn = 0;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, shockland2Id, PayLifeToEnterUntapped: true)).IsSuccess);
        Assert.False(engine.State.GetCard(shockland2Id).IsTapped);
        Assert.Equal(38, engine.State.Players[0].Life);
    }

    [Fact]
    public void Level1And3Spells_ShouldResolveRampRitualRemovalCounterAndWipe()
    {
        var darkRitual = Def("dr", "Dark Ritual", "{B}", ["Instant"], [], "Add {B}{B}{B}.");
        var cultivate = Def("cu", "Cultivate", "{2}{G}", ["Sorcery"], [], "");
        var beastWithin = Def("bw", "Beast Within", "{2}{G}", ["Instant"], [], "");
        var swords = Def("stp", "Swords to Plowshares", "{W}", ["Instant"], [], "");
        var counterspell = Def("cs", "Counterspell", "{U}{U}", ["Instant"], [], "");
        var supremeVerdict = Def("sv", "Supreme Verdict", "{1}{W}{W}", ["Sorcery"], [], "");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2");
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);

        var state = CreateBaseState();
        var p0Ritual = state.CreateCardInstance(darkRitual, 0, Zone.Hand).InstanceId;
        var p0Cultivate = state.CreateCardInstance(cultivate, 0, Zone.Hand).InstanceId;
        var p0Beast = state.CreateCardInstance(beastWithin, 0, Zone.Hand).InstanceId;
        var p0Verdict = state.CreateCardInstance(supremeVerdict, 0, Zone.Hand).InstanceId;
        var p1Swords = state.CreateCardInstance(swords, 1, Zone.Hand).InstanceId;
        var p1Counter = state.CreateCardInstance(counterspell, 1, Zone.Hand).InstanceId;
        var p0Bear = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;
        var p1Bear = state.CreateCardInstance(bear, 1, Zone.Battlefield).InstanceId;

        state.CreateCardInstance(forest, 0, Zone.Library);
        state.CreateCardInstance(forest, 0, Zone.Library);
        state.CreateCardInstance(forest, 0, Zone.Library); // 1 se roba en Draw Turno 1, quedan 2 en biblioteca

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Dark Ritual agrega {B}{B}{B}
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Ritual)).IsSuccess);
        PassRound(engine);
        Assert.Equal(3, state.Players[0].ManaPool.Black);

        // Cultivate abre prompt de búsqueda de básicas: 1ª al campo girada y 2ª a la mano
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Cultivate)).IsSuccess);
        PassRound(engine);
        var cultSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal(2, cultSearch.EligibleCardInstanceIds.Count);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, cultSearch.SearchId, cultSearch.EligibleCardInstanceIds.Take(2).ToArray())).IsSuccess);
        Assert.Single(state.Battlefield, id => state.GetCard(id).Definition.Name == "Forest" && state.GetCard(id).IsTapped);
        Assert.Contains(state.Players[0].Hand, id => state.GetCard(id).Definition.Name == "Forest");

        // Beast Within requiere objetivo y crea un token 3/3 Beast para su controlador
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.False(engine.ExecuteAction(new CastSpellAction(0, p0Beast)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Beast, [p1Bear])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(p1Bear).CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Beast" && state.GetCard(id).ControllerId == 1);

        // Swords to Plowshares lanzado por P1 sobre p0Bear puede ser contrarrestado por Counterspell (o viceversa)
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        state.Players[1].ManaPool.Add(ManaColor.White, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, p1Swords, [p0Bear])).IsSuccess);
        var swordsStackId = state.Stack[^1].StackItemId;

        // Si P1 contrarresta otro hechizo o dejamos resolver Swords:
        PassRound(engine);
        Assert.Equal(Zone.Exile, state.GetCard(p0Bear).CurrentZone);
        Assert.Equal(42, state.Players[0].Life);

        // P0 lanza Supreme Verdict y P1 lo contrarresta con Counterspell
        state.Players[0].ManaPool.Add(ManaColor.White, 2);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Verdict)).IsSuccess);
        var verdictStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        state.Players[1].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, p1Counter, [verdictStackId])).IsSuccess);
        PassRound(engine); // Resuelve Counterspell -> Verdict va al cementerio y el token Beast sobrevive
        Assert.Equal(Zone.Graveyard, state.GetCard(p0Verdict).CurrentZone);
        Assert.Contains(state.Battlefield, id => state.GetCard(id).Definition.Name == "Beast");
        _ = swordsStackId;
    }

    [Fact]
    public void TargetValidatorAndCardView_ShouldEnforceHexproofAndExposeUiMetadata()
    {
        var hexproofBear = Def("hb", "Troll Ascetic", "{1}{G}{G}", ["Creature"], ["Troll"], "", "3", "2", keywords: ["Hexproof"]);
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "");
        var tower = Def("ct", "Command Tower", "", ["Land"], [], "{T}: Add one mana of any color.");

        var state = CreateBaseState();
        var p0Bear = state.CreateCardInstance(hexproofBear, 0, Zone.Battlefield).InstanceId;
        var p1Bolt = state.CreateCardInstance(bolt, 1, Zone.Hand).InstanceId;
        var p0Bolt = state.CreateCardInstance(bolt, 0, Zone.Hand).InstanceId;
        state.CreateCardInstance(tower, 0, Zone.Battlefield);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);

        // El controlador SÍ puede hacer objetivo a su propia criatura con Hexproof
        Assert.True(engine.CanExecuteAction(new CastSpellAction(0, p0Bolt, [p0Bear])));
        // Un oponente NO puede hacer objetivo a una criatura con Hexproof
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.False(engine.ExecuteAction(new CastSpellAction(1, p1Bolt, [p0Bear])).IsSuccess);

        // PlayerViewState expone TargetKind y AvailableTapManaColors al cliente
        var view = PlayerViewStateBuilder.Build(state, 0);
        var boltView = view.ViewerHand.First(c => c.Name == "Lightning Bolt");
        var towerView = view.Battlefield.First(c => c.Name == "Command Tower");
        Assert.Equal(TargetKind.CreatureOrPlayer, boltView.RequiredTargetKind);
        Assert.Equal(5, towerView.AvailableTapManaColors.Count);
    }

    [Fact]
    public void UrborgYavimayaAndDryad_ShouldGrantLandSubtypesAndManaColorsContinuously()
    {
        var urborg = Def("ur", "Urborg, Tomb of Yawgmoth", "", ["Land"], [], "Each land is a Swamp in addition to its other land types.", supertypes: ["Legendary"]);
        var yavimaya = Def("ya", "Yavimaya, Cradle of Growth", "", ["Land"], [], "Each land is a Forest in addition to its other land types.", supertypes: ["Legendary"]);
        var mountain = Def("mo", "Mountain", "", ["Land"], ["Mountain"], "", supertypes: ["Basic"]);
        var dryad = Def("dr", "Dryad of the Ilysian Grove", "{2}{G}", ["Creature"], ["Dryad"], "Lands you control are every basic land type in addition to their other types.", "2", "4");
        var beastWithin = Def("bw", "Beast Within", "{2}{G}", ["Instant"], [], "");

        var state = CreateBaseState();
        var urborgId = state.CreateCardInstance(urborg, 0, Zone.Hand).InstanceId;
        var yavimayaId = state.CreateCardInstance(yavimaya, 1, Zone.Battlefield).InstanceId;
        var p0Mountain = state.CreateCardInstance(mountain, 0, Zone.Battlefield).InstanceId;
        var p1Mountain = state.CreateCardInstance(mountain, 1, Zone.Battlefield).InstanceId;
        var p0Dryad = state.CreateCardInstance(dryad, 0, Zone.Battlefield).InstanceId;
        var p0Beast = state.CreateCardInstance(beastWithin, 0, Zone.Hand).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Antes de Urborg: Yavimaya da Forest a ambos y Dryad da los 5 tipos solo a P0
        Assert.Equal([ManaColor.Green], ManaProductionRules.GetAvailableTapColors(state, state.GetCard(yavimayaId)));
        Assert.Equal(5, ManaProductionRules.GetAvailableTapColors(state, state.GetCard(p0Mountain)).Count);
        Assert.Equal([ManaColor.Red, ManaColor.Green], ManaProductionRules.GetAvailableTapColors(state, state.GetCard(p1Mountain)));

        // P0 juega Urborg -> pasa a ser Swamp (da {B}) y el Mountain de P1 ahora da {B}, {R} y {G}
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, urborgId)).IsSuccess);
        Assert.Contains(ManaColor.Black, ManaProductionRules.GetAvailableTapColors(state, state.GetCard(urborgId)));
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, urborgId, ManaColor.Black)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Black);

        var viewP1 = PlayerViewStateBuilder.Build(state, 1);
        var p1MountainView = viewP1.Battlefield.First(c => c.InstanceId == p1Mountain);
        Assert.Equal([ManaColor.Black, ManaColor.Red, ManaColor.Green], p1MountainView.AvailableTapManaColors);
        Assert.Contains("Swamp", p1MountainView.TypeLine);
        Assert.Contains("Forest", p1MountainView.TypeLine);

        // Al destruir Urborg y Dryad, P1 vuelve a solo {R}/{G}
        state.MoveCardZone(p0Dryad, Zone.Graveyard);
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, p0Beast, [urborgId])).IsSuccess);
        PassRound(engine);
        Assert.Equal([ManaColor.Red, ManaColor.Green], ManaProductionRules.GetAvailableTapColors(state, state.GetCard(p1Mountain)));
    }

    private static (GameEngine Engine, int[] HandIds) CreateEngineWithCards(CardDefinition[] defs)
    {
        var state = CreateBaseState();
        var handIds = defs.Select(d => state.CreateCardInstance(d, 0, Zone.Hand).InstanceId).ToArray();
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);
        return (engine, handIds);
    }

    private static GameState CreateBaseState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = Def("filler", "Island", "", ["Land"], ["Island"], "");
        foreach (var p in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
            }
        }

        return state;
    }

    private static void AdvanceToMain1(GameEngine engine)
    {
        PassRound(engine);
        PassRound(engine);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 4; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string oracleText,
        string? power = null,
        string? toughness = null,
        string[]? supertypes = null,
        string[]? keywords = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        Keywords = keywords ?? [],
        OracleText = oracleText,
        BasePower = power,
        BaseToughness = toughness
    };
}
