using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class AllSearchersPromptTests
{
    [Fact]
    public void SchemingSymmetry_ShouldQueueSeparatePromptsForCasterAndTargetPlayer()
    {
        var sym = Def("sym", "Scheming Symmetry", "{B}", ["Sorcery"], [], "");
        var bolt = Def("b", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1);
        var island = Def("i", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);

        var state = CreateTwoPlayerState();
        var p0Bolt = state.CreateCardInstance(bolt, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(island, 0, Zone.Library);
        var p1Island = state.CreateCardInstance(island, 1, Zone.Library).InstanceId;
        state.CreateCardInstance(bolt, 1, Zone.Library);
        var symId = state.CreateCardInstance(sym, 0, Zone.Hand).InstanceId;

        var engine = StartAtMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, symId, [1])).IsSuccess);
        PassRound(engine);

        Assert.Equal(2, state.PendingLibrarySearches.Count);
        var v0 = PlayerViewStateBuilder.Build(state, 0);
        var v1 = PlayerViewStateBuilder.Build(state, 1);
        Assert.NotNull(v0.PendingLibrarySearch);
        Assert.NotNull(v1.PendingLibrarySearch);
        Assert.Equal("Scheming Symmetry", v0.PendingLibrarySearch.SourceName);
        Assert.Equal("Scheming Symmetry", v1.PendingLibrarySearch.SourceName);

        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, v0.PendingLibrarySearch.SearchId, [p0Bolt])).IsSuccess);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(1, v1.PendingLibrarySearch.SearchId, [p1Island])).IsSuccess);
        Assert.Equal(p0Bolt, state.Players[0].Library[^1]);
        Assert.Equal(p1Island, state.Players[1].Library[^1]);
    }

    [Fact]
    public void OppositionAgent_ShouldInterceptOpponentSearchAndExileChosenCard()
    {
        var oppAgent = Def("oa", "Opposition Agent", "{2}{B}", ["Creature"], ["Human", "Rogue"], "Flash", power: "3", toughness: "2");
        var mire = Def("bm", "Bloodstained Mire", "", ["Land"], [], "");
        var bloodCrypt = Def("bc", "Blood Crypt", "", ["Land"], ["Swamp", "Mountain"], "");
        var island = Def("is", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]);

        var state = CreateTwoPlayerState();
        state.CreateCardInstance(oppAgent, 1, Zone.Battlefield);
        var mireId = state.CreateCardInstance(mire, 0, Zone.Battlefield).InstanceId;
        var cryptLib = state.CreateCardInstance(bloodCrypt, 0, Zone.Library).InstanceId;
        var islandLib = state.CreateCardInstance(island, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(island, 0, Zone.Library); // draw turno 1

        var engine = StartAtMain1(state);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, mireId, 0)).IsSuccess);
        PassRound(engine);

        // Quien recibe el prompt es J2 (controlador de Opposition Agent), NO J1
        var v0 = PlayerViewStateBuilder.Build(state, 0);
        var v1 = PlayerViewStateBuilder.Build(state, 1);
        Assert.Null(v0.PendingLibrarySearch);
        Assert.NotNull(v1.PendingLibrarySearch);
        Assert.Contains("Opposition Agent", v1.PendingLibrarySearch.PromptText);
        Assert.Equal([cryptLib], v1.PendingLibrarySearch.Options.Select(o => o.InstanceId).ToArray());
        Assert.DoesNotContain(islandLib, v1.PendingLibrarySearch.Options.Select(o => o.InstanceId));

        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(1, v1.PendingLibrarySearch.SearchId, [cryptLib])).IsSuccess);
        Assert.Equal(Zone.Exile, state.GetCard(cryptLib).CurrentZone);
    }

    [Fact]
    public void ThroughTheForestGate_And_Weatherlight_ShouldPromptOnlyTopNValidTargets()
    {
        var gate = Def("tfg", "Through the Forest Gate", "{6}{G}{G}", ["Sorcery"], [], "", mv: 8);
        var weatherlight = Def("wl", "Weatherlight", "{4}", ["Artifact", "Creature"], ["Vehicle"], "", "4", "5", ["Flying"], supertypes: ["Legendary"]);
        var forest = Def("f", "Forest", "", ["Land"], ["Forest"], "", supertypes: ["Basic"]);
        var solRing = Def("sr", "Sol Ring", "{1}", ["Artifact"], [], "", mv: 1);
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1);

        var state = CreateTwoPlayerState();
        // Fondo de biblioteca (fuera del top 20 / top 5): Forest y Sol Ring
        var deepForest = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var deepArtifact = state.CreateCardInstance(solRing, 0, Zone.Library).InstanceId;
        for (var i = 0; i < 18; i++) state.CreateCardInstance(bolt, 0, Zone.Library);
        var topForest = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var topArtifact = state.CreateCardInstance(solRing, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(bolt, 0, Zone.Library); // draw turno 1

        var gateId = state.CreateCardInstance(gate, 0, Zone.Hand).InstanceId;
        var wlCard = state.CreateCardInstance(weatherlight, 0, Zone.Battlefield);
        wlCard.HasSummoningSickness = false;

        var engine = StartAtMain1(state);

        // 1) Through the Forest Gate: top 20 incluye topForest pero excluye deepForest (posición 21 desde el tope)
        state.Players[0].ManaPool.Add(ManaColor.Green, 8);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, gateId)).IsSuccess);
        PassRound(engine);
        var gateSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Contains(topForest, gateSearch.EligibleCardInstanceIds);
        Assert.DoesNotContain(deepForest, gateSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, gateSearch.SearchId, [topForest])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(topForest).CurrentZone);
        Assert.True(state.GetCard(topForest).IsTapped);
        Assert.Equal(48, state.Players[0].Life);

        // 2) Weatherlight: reordenamos para poner topArtifact en el top 5 y deepArtifact al fondo
        state.Players[0].Library.Remove(topArtifact);
        state.Players[0].Library.Remove(deepArtifact);
        state.Players[0].Library.Insert(0, deepArtifact);
        state.Players[0].Library.Add(topArtifact);

        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [wlCard.InstanceId] = 1 })).IsSuccess);
        while (state.PendingLibrarySearches.Count == 0)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);

        var wlSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Weatherlight", wlSearch.SourceName);
        Assert.Contains(topArtifact, wlSearch.EligibleCardInstanceIds);
        Assert.DoesNotContain(deepArtifact, wlSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, wlSearch.SearchId, [topArtifact])).IsSuccess);
        Assert.Equal(Zone.Hand, state.GetCard(topArtifact).CurrentZone);
    }

    [Fact]
    public void BindingTheOldGods_And_HorizonExplorer_ShouldPromptForestAndLanderSearches()
    {
        var binding = Def("btog", "Binding the Old Gods", "{2}{B}{G}", ["Enchantment"], ["Saga"], "", mv: 4);
        var horizon = Def("he", "Horizon Explorer", "{2}{G}", ["Creature"], ["Insect", "Scout"], "", "2", "4", mv: 3);
        var overgrown = Def("ot", "Overgrown Tomb", "", ["Land"], ["Swamp", "Forest"], "");
        var swamp = Def("sw", "Swamp", "", ["Land"], ["Swamp"], "", supertypes: ["Basic"]);

        var state = CreateTwoPlayerState();
        var tombLib = state.CreateCardInstance(overgrown, 0, Zone.Library).InstanceId;
        var swampLib = state.CreateCardInstance(swamp, 0, Zone.Library).InstanceId;
        for (var i = 0; i < 6; i++) state.CreateCardInstance(swamp, 0, Zone.Library);
        for (var i = 0; i < 6; i++) state.CreateCardInstance(swamp, 1, Zone.Library);

        var bindingId = state.CreateCardInstance(binding, 0, Zone.Hand).InstanceId;
        var horizonCard = state.CreateCardInstance(horizon, 0, Zone.Battlefield);
        horizonCard.HasSummoningSickness = false;

        var engine = StartAtMain1(state);
        state.Players[0].ManaPool.Add(ManaColor.Black, 2);
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bindingId)).IsSuccess);
        PassRound(engine); // entra Saga -> dispara Cap. I
        PassRound(engine); // resuelve Cap. I (Lore = 1)
        Assert.Equal(1, state.GetCard(bindingId).Counters[CounterType.Lore]);

        // Atacar con Horizon Explorer crea token Lander
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [horizonCard.InstanceId] = 1 })).IsSuccess);
        PassRound(engine); // resuelve trigger de Horizon Explorer
        var lander = state.Battlefield.Select(state.GetCard).Single(c => c.Definition.Name == "Lander");

        // Activar Lander abre prompt SOLO con tierras básicas (swampLib, NO Overgrown Tomb)
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 2);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, lander.InstanceId, 0)).IsSuccess);
        PassRound(engine);
        var landerSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Lander", landerSearch.SourceName);
        Assert.Contains(swampLib, landerSearch.EligibleCardInstanceIds);
        Assert.DoesNotContain(tombLib, landerSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, landerSearch.SearchId, [])).IsSuccess);

        // Avanzar al siguiente turno propio (Main1 Turno 3) -> Binding Cap. II busca Forest (incluye Overgrown Tomb, excluye Swamp)
        // Garantizar que Overgrown Tomb no sea la carta del tope robada en Draw Turno 3 tras el barajado aleatorio de Lander
        state.Players[0].Library.Remove(tombLib);
        state.Players[0].Library.Insert(0, tombLib);
        while (!(state.TurnNumber == 3 && state.CurrentStep == TurnStep.Main1 && state.Stack.Count > 0))
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);
        PassRound(engine);

        var sagaSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Binding the Old Gods", sagaSearch.SourceName);
        Assert.Equal([tombLib], sagaSearch.EligibleCardInstanceIds);
    }

    [Fact]
    public void StapleTutors_Typecycling_And_Fetchlands_ShouldFilterExactValidTargets()
    {
        var gsz = Def("gsz", "Green Sun's Zenith", "{X}{G}", ["Sorcery"], [], "", mv: 1);
        var entomb = Def("ent", "Entomb", "{B}", ["Instant"], [], "", mv: 1);
        var troll = Def("trk", "Troll of Khazad-dûm", "{5}{B}", ["Creature"], ["Troll"], "Swampcycling {1}");
        var aridMesa = Def("am", "Arid Mesa", "", ["Land"], [], "");
        var elf = Def("elf", "Llanowar Elves", "{G}", ["Creature"], ["Elf"], "", "1", "1", mv: 1, colorIdentity: ["G"]);
        var bearRed = Def("rd", "Goblin Guide", "{R}", ["Creature"], ["Goblin"], "", "2", "2", mv: 1, colorIdentity: ["R"]);
        var tomb = Def("ot", "Overgrown Tomb", "", ["Land"], ["Swamp", "Forest"], "");
        var mountain = Def("mo", "Mountain", "", ["Land"], ["Mountain"], "", supertypes: ["Basic"]);

        var state = CreateTwoPlayerState();
        var elfLib = state.CreateCardInstance(elf, 0, Zone.Library).InstanceId;
        var goblinLib = state.CreateCardInstance(bearRed, 0, Zone.Library).InstanceId;
        var tombLib = state.CreateCardInstance(tomb, 0, Zone.Library).InstanceId;
        var mtnLib = state.CreateCardInstance(mountain, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(Def("is", "Island", "", ["Land"], ["Island"], "", supertypes: ["Basic"]), 0, Zone.Library);

        var gszId = state.CreateCardInstance(gsz, 0, Zone.Hand).InstanceId;
        var entombId = state.CreateCardInstance(entomb, 0, Zone.Hand).InstanceId;
        var trollId = state.CreateCardInstance(troll, 0, Zone.Hand).InstanceId;
        var mesaId = state.CreateCardInstance(aridMesa, 0, Zone.Battlefield).InstanceId;

        var engine = StartAtMain1(state);

        // 1) Green Sun's Zenith X=1 -> SOLO criatura verde MV<=1 (elfLib, excluye goblinLib rojo)
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, gszId, XValue: 1)).IsSuccess);
        PassRound(engine);
        var gszSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([elfLib], gszSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, gszSearch.SearchId, [elfLib])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(elfLib).CurrentZone);

        // 2) Swampcycling {1} desde mano -> SOLO tierras con subtipo Swamp (tombLib, excluye mtnLib)
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);
        Assert.True(engine.ExecuteAction(new ActivateHandAbilityAction(0, trollId, 0)).IsSuccess);
        PassRound(engine);
        var cycSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal([tombLib], cycSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, cycSearch.SearchId, [tombLib])).IsSuccess);
        Assert.Equal(Zone.Hand, state.GetCard(tombLib).CurrentZone);

        // 3) Arid Mesa -> Mountain/Plains (mtnLib)
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, mesaId, 0)).IsSuccess);
        PassRound(engine);
        var mesaSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Arid Mesa", mesaSearch.SourceName);
        Assert.Equal([mtnLib], mesaSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, mesaSearch.SearchId, [mtnLib])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(mtnLib).CurrentZone);

        // 4) Entomb -> cualquier carta al cementerio (goblinLib)
        state.Players[0].ManaPool.Add(ManaColor.Black, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, entombId)).IsSuccess);
        PassRound(engine);
        var entSearch = Assert.Single(state.PendingLibrarySearches);
        Assert.Contains(goblinLib, entSearch.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, entSearch.SearchId, [goblinLib])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(goblinLib).CurrentZone);
    }

    [Fact]
    public async Task LocalCardsPoolAudit_EveryLibrarySearchCardShouldBeRegistered()
    {
        var poolPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Data", "cache", "cards_pool.json"));
        if (!File.Exists(poolPath)) return;

        var cards = await CardsPoolSerializer.LoadAsync(poolPath);
        var missing = new List<string>();
        foreach (var card in cards)
        {
            if (!card.OracleText.Contains("search your library", StringComparison.OrdinalIgnoreCase)
                && !card.OracleText.Contains("search their library", StringComparison.OrdinalIgnoreCase)
                && !card.OracleText.Contains("searching their libraries", StringComparison.OrdinalIgnoreCase))
                continue;

            var registered = card.Name.Equals("Opposition Agent", StringComparison.OrdinalIgnoreCase)
                || SpellEffectRegistry.GetDefinition(card.Name) is not null
                || ActivatedAbilityRegistry.GetAbilities(card).Count > 0
                || HandAbilityRegistry.GetAbilities(card).Count > 0
                || TriggerRegistry.GetTriggers(card).Count > 0;
            if (!registered) missing.Add(card.Name);
        }

        Assert.Empty(missing);
    }

    private static GameState CreateTwoPlayerState() => new([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);

    private static GameEngine StartAtMain1(GameState state)
    {
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return engine;
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep target)
    {
        while (engine.State.CurrentStep != target)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes, string oracleText,
        string? power = null, string? toughness = null, string[]? keywords = null,
        string[]? supertypes = null, decimal mv = 0, string[]? colorIdentity = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost, ManaValue = mv,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        OracleText = oracleText, BasePower = power, BaseToughness = toughness,
        Keywords = keywords ?? [], ColorIdentity = colorIdentity ?? []
    };
}
