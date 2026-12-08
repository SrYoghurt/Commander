using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Networking;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class TutorsAndLandsRulingTests
{
    [Fact]
    public void GenericAndFilteredTutors_ShouldShowExactEligibleOptionsAndRespectHiddenInfo()
    {
        var demonic = Def("dt", "Demonic Tutor", "{1}{B}", ["Sorcery"], [], "", mv: 2);
        var vampiric = Def("vt", "Vampiric Tutor", "{B}", ["Instant"], [], "", mv: 1);
        var darkPetition = Def("dp", "Dark Petition", "{3}{B}{B}", ["Sorcery"], [], "", mv: 5);
        var mystical = Def("mt", "Mystical Tutor", "{U}", ["Instant"], [], "", mv: 1);
        var merchant = Def("ms", "Merchant Scroll", "{1}{U}", ["Sorcery"], [], "", mv: 2);
        var enlightened = Def("et", "Enlightened Tutor", "{W}", ["Instant"], [], "", mv: 1);
        var rampant = Def("rg", "Rampant Growth", "{1}{G}", ["Sorcery"], [], "", mv: 2);
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);
        var stomping = Def("sg", "Stomping Ground", "", ["Land"], ["Mountain", "Forest"], "As this land enters, you may pay 2 life. If you don't, it enters tapped.");
        var solRing = Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "{T}: Add {C}{C}.", mv: 1);
        var opt = Def("op", "Opt", "{U}", ["Instant"], [], "Draw a card.", mv: 1, colorIdentity: ["U"]);
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colorIdentity: ["R"]);

        var state = CreateEmptyState();
        var forestLib = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var stompingLib = state.CreateCardInstance(stomping, 0, Zone.Library).InstanceId;
        var solRingLib = state.CreateCardInstance(solRing, 0, Zone.Library).InstanceId;
        var optLib = state.CreateCardInstance(opt, 0, Zone.Library).InstanceId;
        var boltLib = state.CreateCardInstance(bolt, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(Def("top", "Wastes", "", ["Land"], [], ""), 0, Zone.Library); // robada en Draw Turno 1

        var rampantId = state.CreateCardInstance(rampant, 0, Zone.Hand).InstanceId;
        var merchantId = state.CreateCardInstance(merchant, 0, Zone.Hand).InstanceId;
        var enlightenedId = state.CreateCardInstance(enlightened, 0, Zone.Hand).InstanceId;
        var demonicId = state.CreateCardInstance(demonic, 0, Zone.Hand).InstanceId;
        var vampiricId = state.CreateCardInstance(vampiric, 0, Zone.Hand).InstanceId;
        var petitionId = state.CreateCardInstance(darkPetition, 0, Zone.Hand).InstanceId;
        var mysticalId = state.CreateCardInstance(mystical, 0, Zone.Hand).InstanceId;
        _ = mysticalId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // 1) Buscador de tierras básicas (Rampant Growth): SOLO muestra Forest básica, NO Stomping Ground ni no-tierras
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, rampantId)).IsSuccess);
        PassRound(engine);
        var p0View = PlayerViewStateBuilder.Build(state, 0);
        var p1View = PlayerViewStateBuilder.Build(state, 1);
        Assert.NotNull(p0View.PendingLibrarySearch);
        Assert.Null(p1View.PendingLibrarySearch);
        Assert.Equal("J1", p1View.WaitingForLibrarySearchPlayerName);
        Assert.Equal([forestLib], p0View.PendingLibrarySearch.Options.Select(o => o.InstanceId).ToArray());
        // Puede fallar en encontrar (CR 701.19b)
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, p0View.PendingLibrarySearch.SearchId, [])).IsSuccess);

        // 2) Merchant Scroll: SOLO muestra Instant azul (Opt), excluye Bolt rojo y resto
        state.Players[0].ManaPool.Add(ManaColor.Blue, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, merchantId)).IsSuccess);
        PassRound(engine);
        var merchSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([optLib], merchSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, merchSearch.SearchId, [optLib])).IsSuccess);
        Assert.Equal(Zone.Hand, state.GetCard(optLib).CurrentZone);

        // 3) Enlightened Tutor: SOLO muestra Artefacto/Encantamiento (Sol Ring), lo pone al TOPE tras barajar
        state.Players[0].ManaPool.Add(ManaColor.White, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, enlightenedId)).IsSuccess);
        PassRound(engine);
        var enlSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([solRingLib], enlSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, enlSearch.SearchId, [solRingLib])).IsSuccess);
        Assert.Equal(solRingLib, state.Players[0].Library[^1]);

        // 4) Demonic Tutor (genérico): muestra TODO el mazo restante, MinSelect = 1, alfabético
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, demonicId)).IsSuccess);
        PassRound(engine);
        var demView = PlayerViewStateBuilder.Build(state, 0).PendingLibrarySearch!;
        Assert.Equal(state.Players[0].Library.Count, demView.Options.Count);
        Assert.Equal(1, demView.MinSelect);
        Assert.False(engine.ExecuteAction(new ResolveLibrarySearchAction(0, demView.SearchId, [])).IsSuccess);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, demView.SearchId, [boltLib])).IsSuccess);
        Assert.Equal(Zone.Hand, state.GetCard(boltLib).CurrentZone);

        // 5) Vampiric Tutor: pone al tope y pierde 2 vidas
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, vampiricId)).IsSuccess);
        PassRound(engine);
        var vampSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, vampSearch.SearchId, [stompingLib])).IsSuccess);
        Assert.Equal(stompingLib, state.Players[0].Library[^1]);
        Assert.Equal(38, state.Players[0].Life);

        // 6) Dark Petition con Spell Mastery (ya hay >2 instant/sorcery en GY): entrega {B}{B}{B}
        state.Players[0].ManaPool.Add(ManaColor.Black, 5);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, petitionId)).IsSuccess);
        PassRound(engine);
        var petSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, petSearch.SearchId, [forestLib])).IsSuccess);
        Assert.Equal(3, state.Players[0].ManaPool.Black);
    }

    [Fact]
    public void EldritchEvolution_Whir_Reshape_FabledPassage_And_BasicStrictSearchers_ShouldFollowRulings()
    {
        var evolution = Def("ee", "Eldritch Evolution", "{1}{G}{G}", ["Sorcery"], [], "", mv: 3);
        var fabled = Def("fp", "Fabled Passage", "", ["Land"], [], "{T}, Sacrifice this land: Search your library for a basic land card, put it onto the battlefield tapped, then shuffle. Then if you control four or more lands, untap that land.");
        var reshape = Def("re", "Reshape the Earth", "{6}{G}{G}{G}", ["Sorcery"], [], "", mv: 9);
        var courtyard = Def("cc", "Cabaretti Courtyard", "", ["Land"], [], "");
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var fourDrop = Def("fd", "Questing Beast", "{2}{G}{G}", ["Creature"], ["Beast"], "", "4", "4", mv: 4);
        var sixDrop = Def("sd", "Colossal Dreadmaw", "{4}{G}{G}", ["Creature"], ["Dinosaur"], "", "6", "6", mv: 6);
        var forest = Def("fo", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);
        var stomping = Def("sg", "Stomping Ground", "", ["Land"], ["Mountain", "Forest"], "As this land enters, you may pay 2 life. If you don't, it enters tapped.");

        var state = CreateEmptyState();
        var bearId = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;
        var fourDropLib = state.CreateCardInstance(fourDrop, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(sixDrop, 0, Zone.Library);
        var forestLib1 = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var forestLib2 = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var stompingLib = state.CreateCardInstance(stomping, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(Def("top2", "Wastes", "", ["Land"], [], ""), 0, Zone.Library); // robada en Draw Turno 1

        var evoId = state.CreateCardInstance(evolution, 0, Zone.Hand).InstanceId;
        var fabledId = state.CreateCardInstance(fabled, 0, Zone.Battlefield).InstanceId;
        var reshapeId = state.CreateCardInstance(reshape, 0, Zone.Hand).InstanceId;
        var courtyardId = state.CreateCardInstance(courtyard, 0, Zone.Hand).InstanceId;
        // 3 tierras previas en mesa + Fabled Passage -> tras sacrificar Fabled quedan 3, la básica buscada es la 4ª y DEBE enderezarse
        state.CreateCardInstance(forest, 0, Zone.Battlefield);
        state.CreateCardInstance(forest, 0, Zone.Battlefield);
        state.CreateCardInstance(forest, 0, Zone.Battlefield);

        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);

        // Eldritch Evolution sacrifica Bear (MV 2) -> solo muestra criaturas MV <= 4 (Questing Beast), excluye MV 6, y se EXILIA
        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, evoId, AdditionalCostCardId: bearId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Exile, state.GetCard(evoId).CurrentZone);
        var evoSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([fourDropLib], evoSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, evoSearch.SearchId, [fourDropLib])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(fourDropLib).CurrentZone);

        // Fabled Passage: cuenta la tierra recién entrada como la 4ª y la endereza
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, fabledId, 0)).IsSuccess);
        PassRound(engine);
        var fpSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.DoesNotContain(stompingLib, fpSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, fpSearch.SearchId, [forestLib1])).IsSuccess);
        Assert.False(state.GetCard(forestLib1).IsTapped);

        // Cabaretti Courtyard: SOLO tierras BÁSICAS Mountain/Forest/Plains (excluye Stomping Ground no-básica) +1 vida
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, courtyardId)).IsSuccess);
        PassRound(engine); // trigger ETB
        var ccSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.DoesNotContain(stompingLib, ccSearch.EligibleCardInstanceIds);
        Assert.Contains(forestLib2, ccSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, ccSearch.SearchId, [forestLib2])).IsSuccess);
        Assert.Equal(41, state.Players[0].Life);

        // Reshape the Earth: busca CUALQUIER tierra (incluye Stomping Ground no-básica!)
        state.Players[0].ManaPool.Add(ManaColor.Green, 9);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, reshapeId)).IsSuccess);
        PassRound(engine);
        var reSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Contains(stompingLib, reSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, reSearch.SearchId, [stompingLib])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(stompingLib).CurrentZone);
        Assert.True(state.GetCard(stompingLib).IsTapped);
    }

    [Fact]
    public void LandManaAndEntryRulings_ShouldEnforceCommanderIdentityConditionalManaSnarlsAndDryadArbor()
    {
        var cmdrGruul = Def("bg", "Bello, Bard of the Brambles", "{1}{R}{G}", ["Creature"], ["Raccoon"], "", "3", "3", ["Legendary"], colorIdentity: ["R", "G"]);
        var commandTower = Def("ct", "Command Tower", "", ["Land"], [], "{T}: Add one mana of any color in your commander's color identity.");
        var exoticOrchard = Def("eo", "Exotic Orchard", "", ["Land"], [], "{T}: Add one mana of any color that a land an opponent controls could produce.");
        var templeFalseGod = Def("tfg", "Temple of the False God", "", ["Land"], [], "{T}: Add {C}{C}. Activate only if you control five or more lands.");
        var taintedPeak = Def("tp", "Tainted Peak", "", ["Land"], [], "{T}: Add {C}.\n{T}: Add {B} or {R}. Activate only if you control a Swamp.");
        var thornspire = Def("tv", "Thornspire Verge", "", ["Land"], [], "{T}: Add {R}.\n{T}: Add {G}. Activate only if you control a Mountain or a Forest.");
        var nimbus = Def("nm", "Nimbus Maze", "", ["Land"], [], "{T}: Add {C}.\n{T}: Add {W}. Activate only if you control an Island.\n{T}: Add {U}. Activate only if you control a Plains.");
        var peatland = Def("np", "Nurturing Peatland", "", ["Land"], [], "{T}, Pay 1 life: Add {B} or {G}.");
        var rootbound = Def("rc", "Rootbound Crag", "", ["Land"], [], "This land enters tapped unless you control a Mountain or a Forest.\n{T}: Add {R} or {G}.");
        var foreboding = Def("fr", "Foreboding Ruins", "", ["Land"], [], "As this land enters, you may reveal a Swamp or Mountain card from your hand. If you don't, this land enters tapped.\n{T}: Add {B} or {R}.");
        var dryadArbor = Def("da", "Dryad Arbor", "", ["Land", "Creature"], ["Forest", "Dryad"], "", "1", "1");
        var island = Def("is", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);
        var swamp = Def("sw", "Swamp", "", ["Land"], ["Swamp"], "", supertypes: ["Basic"]);
        var mountain = Def("mo", "Mountain", "", ["Land"], ["Mountain"], "", supertypes: ["Basic"]);

        var state = CreateEmptyState();
        var cmdrId = state.CreateCardInstance(cmdrGruul, 0, Zone.Command, isCommander: true).InstanceId;
        state.Players[0].CommanderIds.Add(cmdrId);

        var towerCard = state.CreateCardInstance(commandTower, 0, Zone.Battlefield);
        var orchard0 = state.CreateCardInstance(exoticOrchard, 0, Zone.Battlefield);
        state.CreateCardInstance(exoticOrchard, 1, Zone.Battlefield); // sin recursión infinita
        state.CreateCardInstance(island, 1, Zone.Battlefield);
        var falseGodCard = state.CreateCardInstance(templeFalseGod, 0, Zone.Battlefield);
        var taintedCard = state.CreateCardInstance(taintedPeak, 0, Zone.Battlefield);
        var thornCard = state.CreateCardInstance(thornspire, 0, Zone.Battlefield);
        var nimbusCard = state.CreateCardInstance(nimbus, 0, Zone.Battlefield);
        var peatCard = state.CreateCardInstance(peatland, 0, Zone.Battlefield);

        // Command Tower: solo {R} y {G} (identidad Gruul)
        Assert.Equal([ManaColor.Red, ManaColor.Green], ManaProductionRules.GetAvailableTapColors(state, towerCard));

        // Exotic Orchard: solo {U} (por Island del oponente, ignorando otro Exotic Orchard sin loop)
        Assert.Equal([ManaColor.Blue], ManaProductionRules.GetAvailableTapColors(state, orchard0));

        // Temple of the False God: con 7 tierras en mesa da {C}{C}; si quitamos tierras a <5, no da nada
        Assert.Equal(2, ManaProductionRules.GetTapManaAmount(state, falseGodCard, ManaColor.Colorless));
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(state, taintedCard));
        Assert.Equal([ManaColor.Red], ManaProductionRules.GetAvailableTapColors(state, thornCard));
        Assert.Equal([ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(state, nimbusCard));

        // Al controlar Swamp y Mountain: Tainted Peak desbloquea {B}/{R} y Thornspire desbloquea {G}
        state.CreateCardInstance(swamp, 0, Zone.Battlefield);
        state.CreateCardInstance(mountain, 0, Zone.Battlefield);
        Assert.Equal([ManaColor.Black, ManaColor.Red, ManaColor.Colorless], ManaProductionRules.GetAvailableTapColors(state, taintedCard));
        Assert.Equal([ManaColor.Red, ManaColor.Green], ManaProductionRules.GetAvailableTapColors(state, thornCard));

        // Nurturing Peatland produce {B}/{G} y cuesta 1 vida
        for (var i = 0; i < 5; i++) state.CreateCardInstance(island, 0, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToMain1(engine);
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, peatCard.InstanceId, ManaColor.Green)).IsSuccess);
        Assert.Equal(1, state.Players[0].ManaPool.Green);
        Assert.Equal(39, state.Players[0].Life);

        // Rootbound Crag entra enderezado porque controlamos Mountain
        var rootboundId = state.CreateCardInstance(rootbound, 0, Zone.Hand).InstanceId;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, rootboundId)).IsSuccess);
        Assert.False(state.GetCard(rootboundId).IsTapped);

        // Foreboding Ruins (Snarl): entra enderezado si tenemos Swamp/Mountain en mano, girado si no
        state.Players[0].LandsPlayedThisTurn = 0;
        var foreboding1 = state.CreateCardInstance(foreboding, 0, Zone.Hand).InstanceId;
        var swampInHand = state.CreateCardInstance(swamp, 0, Zone.Hand).InstanceId;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, foreboding1)).IsSuccess);
        Assert.False(state.GetCard(foreboding1).IsTapped);

        state.MoveCardZone(swampInHand, Zone.Graveyard);
        state.Players[0].LandsPlayedThisTurn = 0;
        var foreboding2 = state.CreateCardInstance(foreboding, 0, Zone.Hand).InstanceId;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, foreboding2)).IsSuccess);
        Assert.True(state.GetCard(foreboding2).IsTapped);

        // Dryad Arbor: entra con mareo de invocación y NO puede girarse para {G} el mismo turno
        state.Players[0].LandsPlayedThisTurn = 0;
        var arborId = state.CreateCardInstance(dryadArbor, 0, Zone.Hand).InstanceId;
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, arborId)).IsSuccess);
        Assert.True(state.GetCard(arborId).HasSummoningSickness);
        Assert.False(engine.CanExecuteAction(new TapPermanentForManaAction(0, arborId, ManaColor.Green)));
    }

    [Fact]
    public void LibrarySearchJsonAndSerialization_ShouldRoundTripCleanly()
    {
        var action = new ResolveLibrarySearchAction(0, 7, [10, 20], PayLifeForShocklands: true);
        var roundTrip = Assert.IsType<ResolveLibrarySearchAction>(MatchJsonSerializer.DeserializeAction(MatchJsonSerializer.SerializeAction(action)));
        Assert.Equal(7, roundTrip.SearchId);
        Assert.Equal([10, 20], roundTrip.SelectedCardIds);
        Assert.True(roundTrip.PayLifeForShocklands);

        GameEvent[] events = [new LibrarySearchRequestedEvent(0, 7, "Cultivate", 2), new LibrarySearchResolvedEvent(0, 7, 2)];
        var back = MatchJsonSerializer.DeserializeEvents(MatchJsonSerializer.SerializeEvents(events));
        Assert.IsType<LibrarySearchRequestedEvent>(back[0]);
        Assert.IsType<LibrarySearchResolvedEvent>(back[1]);
    }

    private static GameState CreateEmptyState()
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        return new GameState(players);
    }

    private static void AdvanceToMain1(GameEngine engine) { PassRound(engine); PassRound(engine); }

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
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string? power = null, string? toughness = null, string[]? supertypes = null, decimal mv = 0, string[]? colorIdentity = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", types), Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        OracleText = oracleText, BasePower = power, BaseToughness = toughness,
        ColorIdentity = colorIdentity ?? []
    };
}
