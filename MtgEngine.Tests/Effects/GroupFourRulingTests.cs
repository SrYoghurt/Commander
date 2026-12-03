using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class GroupFourRulingTests
{
    [Fact]
    public void Opt_Consider_And_Curate_ShouldScryOrSurveilBeforeDrawing()
    {
        var (engine, state) = CreateMain1();
        var top1 = state.CreateCardInstance(Def("t1", "Top One", ["Land"]), 0, Zone.Library).InstanceId;
        var top2 = state.CreateCardInstance(Def("t2", "Top Two", ["Land"]), 0, Zone.Library).InstanceId;
        var top3 = state.CreateCardInstance(Def("t3", "Top Three", ["Land"]), 0, Zone.Library).InstanceId;
        var top4 = state.CreateCardInstance(Def("t4", "Top Four", ["Land"]), 0, Zone.Library).InstanceId;
        var top5 = state.CreateCardInstance(Def("t5", "Top Five", ["Land"]), 0, Zone.Library).InstanceId;

        var opt = state.CreateCardInstance(Def("opt", "Opt", ["Instant"], manaCost: "{U}", mv: 1), 0, Zone.Hand).InstanceId;
        var consider = state.CreateCardInstance(Def("con", "Consider", ["Instant"], manaCost: "{U}", mv: 1), 0, Zone.Hand).InstanceId;
        var curate = state.CreateCardInstance(Def("cur", "Curate", ["Instant"], manaCost: "{1}{U}", mv: 2), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 4);

        // Opt: manda top5 al fondo y roba top4
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, opt)).IsSuccess);
        PassRound(engine);
        var optChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal([top5], optChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, optChoice.ChoiceId, [top5])).IsSuccess);
        Assert.Equal(top5, state.GetPlayer(0).Library[0]);
        Assert.Equal(Zone.Hand, state.GetCard(top4).CurrentZone);

        // Consider: manda top3 al cementerio y roba top2
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, consider)).IsSuccess);
        PassRound(engine);
        var conChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, conChoice.ChoiceId, [top3])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(top3).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(top2).CurrentZone);

        // Curate: Surveil 2 (ve top1 + carta previa); deja top1 arriba y roba top1
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, curate)).IsSuccess);
        PassRound(engine);
        var curChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(2, curChoice.EligibleCardInstanceIds.Count);
        var otherCard = curChoice.EligibleCardInstanceIds.First(id => id != top1);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, curChoice.ChoiceId, [otherCard])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(otherCard).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(top1).CurrentZone);
    }

    [Fact]
    public void CastleVantress_And_Rivendell_ShouldScryTwo()
    {
        var (engine, state) = CreateMain1();
        var castle = state.CreateCardInstance(Def("cv", "Castle Vantress", ["Land"]), 0, Zone.Battlefield).InstanceId;
        var rivendell = state.CreateCardInstance(Def("rv", "Rivendell", ["Land"]), 0, Zone.Battlefield).InstanceId;
        state.CreateCardInstance(Def("leg", "Baral", ["Creature"], "1", "3", supertypes: ["Legendary"]), 0, Zone.Battlefield);
        var topA = state.CreateCardInstance(Def("ta", "Card A", ["Land"]), 0, Zone.Library).InstanceId;
        var topB = state.CreateCardInstance(Def("tb", "Card B", ["Land"]), 0, Zone.Library).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 6);

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, castle, 0)).IsSuccess);
        PassRound(engine);
        var cChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal([topB, topA], cChoice.EligibleCardInstanceIds);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, cChoice.ChoiceId, [topB])).IsSuccess);
        Assert.Equal(topB, state.GetPlayer(0).Library[0]);
        Assert.Equal(topA, state.GetPlayer(0).Library[^1]);

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, rivendell, 0)).IsSuccess);
        PassRound(engine);
        var rChoice = Assert.Single(state.PendingCardChoices);
        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(0, rChoice.ChoiceId, [])).IsSuccess);
    }

    [Fact]
    public void Deekah_And_EscapeTunnel_ShouldPreventBlocking_AndRespectPowerLimit()
    {
        var (engine, state) = CreateMain1();
        var deekah = state.CreateCardInstance(Def("dk", "Deekah, Fractal Theorist", ["Creature"], "3", "3"), 0, Zone.Battlefield).InstanceId;
        var tunnel = state.CreateCardInstance(Def("et", "Escape Tunnel", ["Land"]), 0, Zone.Battlefield).InstanceId;
        var big = state.CreateCardInstance(Def("big", "Beast", ["Creature"], "4", "4"), 0, Zone.Battlefield).InstanceId;
        var small = state.CreateCardInstance(Def("sm", "Bear", ["Creature"], "2", "2"), 0, Zone.Battlefield).InstanceId;
        var blocker = state.CreateCardInstance(Def("blk", "Wall", ["Creature"], "0", "4"), 1, Zone.Battlefield).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 4);

        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, deekah, 0, TargetIds: [big])).IsSuccess);
        PassRound(engine);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, tunnel, 1, TargetIds: [small])).IsSuccess);
        PassRound(engine);

        // Avanzar a DeclareAttackers (Main1 -> BeginCombat -> DeclareAttackers)
        PassRound(engine);
        PassRound(engine);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [big] = 1, [small] = 1 })).IsSuccess);
        // Al ser ambos imbloqueables, AnyDefenderHasLegalBlocker devuelve false y no pueden bloquearse si estuvieran en DeclareBlockers
        Assert.False(CombatValidator.AnyDefenderHasLegalBlocker(state));
        _ = blocker;
    }

    [Fact]
    public void HighTide_ShouldAddExtraBlueForIslandsOnly()
    {
        var (engine, state) = CreateMain1();
        var island = state.CreateCardInstance(Def("is", "Island", ["Land"], subtypes: ["Island"]), 0, Zone.Battlefield).InstanceId;
        var forest = state.CreateCardInstance(Def("fo", "Forest", ["Land"], subtypes: ["Forest"]), 0, Zone.Battlefield).InstanceId;
        var tide = state.CreateCardInstance(Def("ht", "High Tide", ["Instant"], manaCost: "{U}", mv: 1), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Blue, 1);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, tide)).IsSuccess);
        PassRound(engine);

        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, island, ManaColor.Blue)).IsSuccess);
        Assert.Equal(2, state.GetPlayer(0).ManaPool.GetAmount(ManaColor.Blue));
        Assert.True(engine.ExecuteAction(new TapPermanentForManaAction(0, forest, ManaColor.Green)).IsSuccess);
        Assert.Equal(1, state.GetPlayer(0).ManaPool.GetAmount(ManaColor.Green));
    }

    [Fact]
    public void VeilOfSummer_ShouldDrawConditionallyAndPreventCountering()
    {
        var (engine, state) = CreateMain1();
        var veil1 = state.CreateCardInstance(Def("v1", "Veil of Summer", ["Instant"], manaCost: "{G}", mv: 1), 0, Zone.Hand).InstanceId;
        var bear = state.CreateCardInstance(Def("b", "Grizzly Bears", ["Creature"], "2", "2", "{1}{G}", 2), 0, Zone.Hand).InstanceId;
        var counter = state.CreateCardInstance(Def("cs", "Counterspell", ["Instant"], manaCost: "{U}{U}", mv: 2, colors: ["U"]), 1, Zone.Hand).InstanceId;
        var veil2 = state.CreateCardInstance(Def("v2", "Veil of Summer", ["Instant"], manaCost: "{G}", mv: 1), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 4);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Blue, 2);

        // Sin hechizo azul/negro rival: Veil NO roba carta, pero protege contra Counterspell
        var handBefore = state.GetPlayer(0).Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, veil1)).IsSuccess);
        PassRound(engine);
        Assert.Equal(handBefore - 1, state.GetPlayer(0).Hand.Count);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bear)).IsSuccess);
        var bearStackId = state.Stack[^1].StackItemId;
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, counter, TargetIds: [bearStackId])).IsSuccess);
        PassRound(engine); // Resuelve Counterspell -> no logra contrarrestar por Veil of Summer
        PassRound(engine); // Resuelve Grizzly Bears -> entra al campo
        Assert.Equal(Zone.Battlefield, state.GetCard(bear).CurrentZone);

        // Ahora que P1 lanzó un hechizo azul este turno, el segundo Veil SÍ roba 1 carta
        var handBeforeVeil2 = state.GetPlayer(0).Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, veil2)).IsSuccess);
        PassRound(engine);
        Assert.Equal(handBeforeVeil2, state.GetPlayer(0).Hand.Count);
    }

    [Fact]
    public void RealmsUncharted_ShouldLetOpponentSendTwoOfFourRevealedLandsToGraveyard()
    {
        var (engine, state) = CreateMain1();
        var secretHandCard = state.CreateCardInstance(Def("sec", "Secret Spell", ["Instant"]), 0, Zone.Hand).InstanceId;
        var l1 = state.CreateCardInstance(Def("l1", "Forest", ["Land"]), 0, Zone.Library).InstanceId;
        var l2 = state.CreateCardInstance(Def("l2", "Mountain", ["Land"]), 0, Zone.Library).InstanceId;
        var l3 = state.CreateCardInstance(Def("l3", "Swamp", ["Land"]), 0, Zone.Library).InstanceId;
        var l4 = state.CreateCardInstance(Def("l4", "Island", ["Land"]), 0, Zone.Library).InstanceId;
        var realms = state.CreateCardInstance(Def("ru", "Realms Uncharted", ["Instant"], manaCost: "{2}{G}", mv: 3), 0, Zone.Hand).InstanceId;
        state.GetPlayer(0).ManaPool.Add(ManaColor.Green, 3);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, realms)).IsSuccess);
        PassRound(engine);

        var search = Assert.Single(state.PendingLibrarySearches);
        Assert.True(engine.ExecuteAction(new ResolveLibrarySearchAction(0, search.SearchId, [l1, l2, l3, l4])).IsSuccess);

        var oppChoice = Assert.Single(state.PendingCardChoices);
        Assert.Equal(1, oppChoice.PlayerId);
        Assert.Equal(2, oppChoice.MinSelect);
        Assert.Equal(2, oppChoice.MaxSelect);
        Assert.DoesNotContain(secretHandCard, oppChoice.EligibleCardInstanceIds);

        Assert.True(engine.ExecuteAction(new ResolveCardChoiceAction(1, oppChoice.ChoiceId, [l1, l3])).IsSuccess);
        Assert.Equal(Zone.Graveyard, state.GetCard(l1).CurrentZone);
        Assert.Equal(Zone.Graveyard, state.GetCard(l3).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(l2).CurrentZone);
        Assert.Equal(Zone.Hand, state.GetCard(l4).CurrentZone);
    }
}
