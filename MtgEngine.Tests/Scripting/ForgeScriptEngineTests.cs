using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Scripting;

[Collection("CompiledScriptRegistry")]
public sealed class ForgeScriptEngineTests : IDisposable
{
    public void Dispose() => CompiledScriptRegistry.Clear();

    [Fact]
    public void ForgeScriptParser_ShouldParseRealForgeScriptsWithSubAbilitiesAndCosts()
    {
        const string searingSpearTxt = """
            Name:Searing Spear
            ManaCost:1 R
            Types:Instant
            A:SP$ DealDamage | ValidTgts$ Any | NumDmg$ 3 | SpellDescription$ CARDNAME deals 3 damage to any target.
            """;

        const string readBonesTxt = """
            Name:Night's Dealings
            ManaCost:2 B
            Types:Sorcery
            A:SP$ Draw | NumCards$ 2 | SubAbility$ DBLoseLife
            SVar:DBLoseLife:DB$ LoseLife | LifeAmount$ 2
            """;

        const string blightedWoodlandTxt = """
            Name:Blighted Woodland
            ManaCost:no cost
            Types:Land
            A:AB$ ChangeZone | Cost$ 3 G T Sac<1/CARDNAME> | Origin$ Library | Destination$ Battlefield | Tapped$ True | ChangeType$ Land.Basic | ChangeNum$ 2 | SpellDescription$ Search your library for up to two basic land cards.
            """;

        const string visionaryTxt = """
            Name:Elvish Visionary
            ManaCost:1 G
            Types:Creature Elf Shaman
            PT:1/1
            T:Mode$ ChangesZone | Origin$ Any | Destination$ Battlefield | ValidCard$ Card.Self | Execute$ TrigDraw | TriggerDescription$ When CARDNAME enters, draw a card.
            SVar:TrigDraw:DB$ Draw | NumCards$ 1
            """;

        var spear = ForgeScriptParser.Parse(searingSpearTxt).Script;
        var bones = ForgeScriptParser.Parse(readBonesTxt).Script;
        var woodland = ForgeScriptParser.Parse(blightedWoodlandTxt).Script;
        var visionary = ForgeScriptParser.Parse(visionaryTxt).Script;

        Assert.NotNull(spear);
        Assert.Equal(ScriptVerb.DealDamage, spear.SpellSteps[0].Verb);
        Assert.Equal(TargetKind.CreatureOrPlayer, spear.SpellSteps[0].TargetKind);
        Assert.Equal(3, spear.SpellSteps[0].Amount);

        Assert.NotNull(bones);
        Assert.Equal(ScriptVerb.DrawCards, bones.SpellSteps[0].Verb);
        Assert.Single(bones.SpellSteps[0].SubSteps);
        Assert.Equal(ScriptVerb.LoseLife, bones.SpellSteps[0].SubSteps[0].Verb);
        Assert.Equal(2, bones.SpellSteps[0].SubSteps[0].Amount);

        Assert.NotNull(woodland);
        var ab = Assert.Single(woodland.ActivatedAbilities);
        Assert.Equal("{3}{G}", ab.ManaCost);
        Assert.True(ab.RequiresTap);
        Assert.True(ab.SacrificeSelf);
        Assert.Equal(ScriptVerb.SearchLibrary, ab.Steps[0].Verb);
        Assert.Equal(LibrarySearchFilterKind.BasicLand, ab.Steps[0].SearchFilterKind);
        Assert.Equal(2, ab.Steps[0].SearchMaxSelect);

        Assert.NotNull(visionary);
        var trig = Assert.Single(visionary.Triggers);
        Assert.Equal(TriggerKind.EntersBattlefield, trig.Kind);
        Assert.Equal(ScriptVerb.DrawCards, trig.Steps[0].Verb);
    }

    [Fact]
    public void CompiledScriptRegistry_ShouldExecuteSpellsAbilitiesTriggersAndSearchPrompts()
    {
        var spear = ForgeScriptParser.Parse("Name:Searing Spear\nA:SP$ DealDamage | ValidTgts$ Any | NumDmg$ 3").Script!;
        var drawLose = ForgeScriptParser.Parse("Name:Night's Dealings\nA:SP$ Draw | NumCards$ 2 | SubAbility$ DBLose\nSVar:DBLose:DB$ LoseLife | LifeAmount$ 2").Script!;
        var woodland = ForgeScriptParser.Parse("Name:Blighted Woodland\nA:AB$ ChangeZone | Cost$ 3 G T Sac<1/CARDNAME> | Origin$ Library | Destination$ Battlefield | Tapped$ True | ChangeType$ Land.Basic | ChangeNum$ 2").Script!;
        var visionary = ForgeScriptParser.Parse("Name:Elvish Visionary\nT:Mode$ ChangesZone | Origin$ Any | Destination$ Battlefield | ValidCard$ Card.Self | Execute$ TrigDraw\nSVar:TrigDraw:DB$ Draw | NumCards$ 1").Script!;

        CompiledScriptRegistry.Load([spear, drawLose, woodland, visionary]);

        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var forest = Def("f", "Forest", "", ["Land"], ["Forest"], supertypes: ["Basic"]);
        var stomping = Def("sg", "Stomping Ground", "", ["Land"], ["Mountain", "Forest"]);
        var forestLib1 = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var forestLib2 = state.CreateCardInstance(forest, 0, Zone.Library).InstanceId;
        var stompingLib = state.CreateCardInstance(stomping, 0, Zone.Library).InstanceId;
        state.CreateCardInstance(forest, 0, Zone.Library);
        state.CreateCardInstance(forest, 0, Zone.Library);
        state.CreateCardInstance(forest, 0, Zone.Library);

        var spearId = state.CreateCardInstance(Def("sp", "Searing Spear", "{1}{R}", ["Instant"], []), 0, Zone.Hand).InstanceId;
        var dealId = state.CreateCardInstance(Def("nd", "Night's Dealings", "{2}{B}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var visId = state.CreateCardInstance(Def("ev", "Elvish Visionary", "{1}{G}", ["Creature"], ["Elf"], "1", "1"), 0, Zone.Hand).InstanceId;
        var woodId = state.CreateCardInstance(Def("bw", "Blighted Woodland", "", ["Land"], []), 0, Zone.Battlefield).InstanceId;

        var engine = new GameEngine(state);
        engine.StartMatch();
        while (state.CurrentStep != TurnStep.Main1)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId)).IsSuccess);

        // 1) Hechizo de daño directo desde script Forge
        state.Players[0].ManaPool.Add(ManaColor.Red, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, spearId, [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(37, state.Players[1].Life);

        // 2) Hechizo con SubAbility$ (roba 2 y pierde 2 vidas)
        var handBefore = state.Players[0].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Black, 3);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, dealId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(handBefore - 1 + 2, state.Players[0].Hand.Count);
        Assert.Equal(38, state.Players[0].Life);

        // 3) Criatura con trigger ETB compilado desde Forge (roba 1 carta al entrar)
        handBefore = state.Players[0].Hand.Count;
        state.Players[0].ManaPool.Add(ManaColor.Green, 2);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, visId)).IsSuccess);
        PassRound(engine); // resuelve criatura -> encola trigger ETB
        PassRound(engine); // resuelve trigger ETB -> roba 1
        Assert.Equal(handBefore, state.Players[0].Hand.Count);

        // 4) Habilidad activada de tierra compilada desde Forge -> abre prompt de búsqueda solo con básicas
        state.Players[0].ManaPool.Add(ManaColor.Green, 4);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, woodId, 0)).IsSuccess);
        PassRound(engine);
        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.Equal("Blighted Woodland", search.SourceName);
        Assert.Contains(forestLib1, search.EligibleCardInstanceIds);
        Assert.Contains(forestLib2, search.EligibleCardInstanceIds);
        Assert.DoesNotContain(stompingLib, search.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, [forestLib1, forestLib2])).IsSuccess);
        Assert.Equal(Zone.Battlefield, state.GetCard(forestLib1).CurrentZone);
        Assert.True(state.GetCard(forestLib1).IsTapped);
    }

    [Fact]
    public void ManualRegistry_ShouldAlwaysTakePrecedenceOverCompiledScript()
    {
        var fakeBolt = ForgeScriptParser.Parse("Name:Lightning Bolt\nA:SP$ DealDamage | ValidTgts$ Any | NumDmg$ 99").Script!;
        CompiledScriptRegistry.Load([fakeBolt]);

        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var boltId = state.CreateCardInstance(Def("lb", "Lightning Bolt", "{R}", ["Instant"], []), 0, Zone.Hand).InstanceId;
        var engine = new GameEngine(state);
        engine.StartMatch();
        while (state.CurrentStep != TurnStep.Main1)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));

        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, boltId, [1])).IsSuccess);
        PassRound(engine);

        // El registro manual de Lightning Bolt hace 3 de daño, nunca 99
        Assert.Equal(37, state.Players[1].Life);
    }

    [Fact]
    public void CardScriptsSerializer_ShouldRoundTripCompiledScriptsCleanly()
    {
        var script = ForgeScriptParser.Parse("Name:Searing Spear\nA:SP$ DealDamage | ValidTgts$ Any | NumDmg$ 3").Script!;
        var json = CardScriptsSerializer.Serialize([script]);
        var restored = CardScriptsSerializer.Deserialize(json);

        Assert.Single(restored);
        Assert.Equal("Searing Spear", restored[0].CardName);
        Assert.Equal(ScriptVerb.DealDamage, restored[0].SpellSteps[0].Verb);
        Assert.Equal(3, restored[0].SpellSteps[0].Amount);
    }

    [Fact]
    public void ForgeTokenScriptParser_And_ExpandedVerbs_ShouldHandleTokensRegrowthAndFight()
    {
        var drakeSpec = ForgeTokenScriptParser.ParseFromSlug("u_2_2_drake_flying");
        Assert.Equal("Drake", drakeSpec.Name);
        Assert.Equal(2, drakeSpec.Power);
        Assert.Equal(2, drakeSpec.Toughness);
        Assert.Contains("Flying", drakeSpec.Keywords);

        const string tokenScriptTxt = "Name:Angel\nTypes:Creature Angel\nPT:4/4\nK:Flying\nK:Vigilance";
        var angelSpec = ForgeTokenScriptParser.ParseScriptText(tokenScriptTxt);
        Assert.Equal("Angel", angelSpec.Name);
        Assert.Equal(4, angelSpec.Power);
        Assert.Contains("Flying", angelSpec.Keywords);
        Assert.Contains("Vigilance", angelSpec.Keywords);

        var regrowth = ForgeScriptParser.Parse("Name:Eternal Recall\nA:SP$ ChangeZone | Origin$ Graveyard | Destination$ Hand | ValidTgts$ Card.YouOwn").Script!;
        var makeDrake = ForgeScriptParser.Parse("Name:Summon Drake\nA:SP$ Token | TokenAmount$ 1 | TokenScript$ u_2_2_drake_flying").Script!;
        var preyUpon = ForgeScriptParser.Parse("Name:Savage Clash\nA:SP$ Fight | ValidTgts$ Creature").Script!;
        CompiledScriptRegistry.Load([regrowth, makeDrake, preyUpon]);

        var state = new GameState([new PlayerState(0, "J1"), new PlayerState(1, "J2")]);
        var gyCard = state.CreateCardInstance(Def("gy", "Forest", "", ["Land"], ["Forest"]), 0, Zone.Graveyard).InstanceId;
        var myBear = state.CreateCardInstance(Def("mb", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "3", "3"), 0, Zone.Battlefield).InstanceId;
        var oppBear = state.CreateCardInstance(Def("ob", "Runeclaw Bear", "{1}{G}", ["Creature"], ["Bear"], "2", "2"), 1, Zone.Battlefield).InstanceId;
        var regId = state.CreateCardInstance(Def("er", "Eternal Recall", "{1}{G}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var drakeId = state.CreateCardInstance(Def("sd", "Summon Drake", "{2}{U}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        var fightId = state.CreateCardInstance(Def("sc", "Savage Clash", "{G}", ["Sorcery"], []), 0, Zone.Hand).InstanceId;
        _ = myBear;

        var engine = new GameEngine(state);
        engine.StartMatch();
        while (state.CurrentStep != TurnStep.Main1)
            engine.ExecuteAction(new PassPriorityAction(state.Players[state.PriorityPlayerIndex].PlayerId));

        state.Players[0].ManaPool.Add(ManaColor.Green, 3);
        state.Players[0].ManaPool.Add(ManaColor.Blue, 3);

        // Regrowth devuelve carta del cementerio a mano
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, regId, [gyCard])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Hand, state.GetCard(gyCard).CurrentZone);

        // Token con keywords (Drake 2/2 Flying)
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, drakeId)).IsSuccess);
        PassRound(engine);
        var drake = state.Battlefield.Select(state.GetCard).Single(c => c.Definition.Name == "Drake");
        Assert.Contains("Flying", drake.Definition.Keywords);

        // Fight hace daño recíproco y mata a Runeclaw Bear 2/2
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, fightId, [oppBear])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Graveyard, state.GetCard(oppBear).CurrentZone);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id, string name, string manaCost, string[] types, string[] subtypes,
        string? power = null, string? toughness = null, string[]? supertypes = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, ManaCost = manaCost,
        TypeLine = string.Join(" ", (supertypes ?? []).Concat(types)),
        Types = types, Subtypes = subtypes, Supertypes = supertypes ?? [],
        BasePower = power, BaseToughness = toughness
    };
}
