using MtgEngine.Core.Actions;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

public sealed class CombatTriggersAndTrampleTests
{
    [Fact]
    public void UnblockedCombat_ShouldAutoReduceLifeWhenNoLegalBlockersExist()
    {
        var match = CombatMatch.Create("4", "4", "Flying");
        match.AddCreature(TestCards.Creature("bear", "Runeclaw Bear", "2", "2"), 1); // sin Flying/Reach

        match.StartAndDeclareAttack(new Dictionary<int, int> { [match.CommanderId] = 1 });

        // Sin bloqueadores legales, salta DeclareBlockers y entra directo a CombatDamage
        var events = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        Assert.DoesNotContain(events, e => e is PhaseChangedEvent { Step: TurnStep.DeclareBlockers });
        Assert.Single(events.OfType<DamageDealtEvent>(),
            new DamageDealtEvent(match.CommanderId, 1, 4, IsCombatDamage: true, IsCommanderDamage: true));
        Assert.Equal(36, match.State.Players[1].Life);
    }

    [Fact]
    public void TrampleAndNonTrample_ShouldFollowDamageAssignmentRules()
    {
        var match = CombatMatch.Create("7", "7", "Trample");
        var lifelinkId = match.AddCreature(TestCards.Creature("ll", "Ajani Pridemate", "5", "5", ["Lifelink"]), 0);
        var b1 = match.AddCreature(TestCards.Creature("sm1", "Goblin Token", "2", "2"), 1);
        var b2 = match.AddCreature(TestCards.Creature("md", "Hill Giant", "3", "3"), 1);
        var b3 = match.AddCreature(TestCards.Creature("sm2", "Goblin Token", "2", "2"), 2);
        var bInd = match.AddCreature(TestCards.Creature("in", "Darksteel Wall", "0", "4", ["Indestructible"]), 2);

        match.DeclareAttackAndOpenBlocks(new Dictionary<int, int>
        {
            [match.CommanderId] = 1,
            [lifelinkId] = 2,
            [match.BearId] = 2
        });

        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int> { [b1] = match.CommanderId, [b2] = match.CommanderId }));
        Run(match.Engine, new PassPriorityAction(1));
        Assert.Equal(2, match.State.PriorityPlayerIndex);
        Run(match.Engine, new DeclareBlockersAction(2, new Dictionary<int, int> { [b3] = lifelinkId, [bInd] = match.BearId }));

        var events = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        var hits = events.OfType<DamageDealtEvent>().ToList();

        // 7/7 Trample bloqueado por 2/2 + 3/3: asigna 2, 3 y arrolla 2 a J2
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, b1, 2, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, b2, 3, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, 1, 2, IsCombatDamage: true, IsCommanderDamage: true));
        Assert.Equal(Zone.Graveyard, match.State.GetCard(b1).CurrentZone);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(b2).CurrentZone);
        Assert.Equal(38, match.State.Players[1].Life);

        // 5/5 Lifelink SIN Trample bloqueado por 2/2: asigna los 5 completos al bloqueador y gana 5 vidas (CR 510.1c)
        Assert.Single(hits, new DamageDealtEvent(lifelinkId, b3, 5, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.DoesNotContain(hits, h => h.SourceId == lifelinkId && h.TargetId == 2);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(b3).CurrentZone);
        Assert.Equal(45, match.State.Players[0].Life);
        Assert.Equal(40, match.State.Players[2].Life);

        // 4/4 contra 0/4 Indestructible: recibe los 4 daños pero sobrevive en el campo
        Assert.Single(hits, new DamageDealtEvent(match.BearId, bInd, 4, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Equal(Zone.Battlefield, match.State.GetCard(bInd).CurrentZone);
    }

    [Fact]
    public void CombatDamageTriggers_ShouldFireForRagavanAndProsperousBandit()
    {
        var match = CombatMatch.Create("2", "2");
        var ragavanId = match.AddCreature(TestCards.Creature("rg", "Ragavan, Nimble Pilferer", "2", "1"), 0);
        var banditId = match.AddCreature(TestCards.Creature("pb", "Prosperous Bandit", "2", "2", ["First Strike"]), 0);

        match.StartAndDeclareAttack(new Dictionary<int, int>
        {
            [ragavanId] = 1,
            [banditId] = 2
        });

        var dmgEvents = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        Assert.Contains(new DamageDealtEvent(banditId, 2, 2, IsCombatDamage: true, IsCommanderDamage: false), dmgEvents);
        Assert.Contains(new DamageDealtEvent(ragavanId, 1, 2, IsCombatDamage: true, IsCommanderDamage: false), dmgEvents);
        Assert.Equal(38, match.State.Players[1].Life);
        Assert.Equal(38, match.State.Players[2].Life);
        Assert.Equal(2, match.State.Stack.Count);

        var firstExpected = match.State.Stack[^1].SourceInstanceId;
        var secondExpected = match.State.Stack[0].SourceInstanceId;

        var firstResolve = ResolveTopOfStack(match.Engine);
        Assert.Equal(firstExpected, Assert.Single(firstResolve.OfType<StackItemResolvedEvent>()).SourceInstanceId);

        var secondResolve = ResolveTopOfStack(match.Engine);
        Assert.Equal(secondExpected, Assert.Single(secondResolve.OfType<StackItemResolvedEvent>()).SourceInstanceId);

        var treasures = match.State.Battlefield.Count(id => match.State.GetCard(id).Definition.Name == "Treasure");
        Assert.Equal(3, treasures); // 1 de Ragavan + 2 de Prosperous Bandit
    }

    [Fact]
    public void TrampleDeathtouchMultipleBlockers_WithCityOnFire_ShouldAssign1LethalEachAndTripleAllDamage()
    {
        var match = CombatMatch.Create("5", "5", "Trample", "Deathtouch");
        match.State.CreateCardInstance(TestCards.Spell("cf", "City on Fire", "{5}{R}{R}{R}", "Enchantment"), 0, Zone.Battlefield);
        var b1 = match.AddCreature(TestCards.Creature("b1", "Giant Spider", "2", "5"), 1);
        var b2 = match.AddCreature(TestCards.Creature("b2", "Hill Giant", "4", "4"), 1);

        match.DeclareAttackAndOpenBlocks(new Dictionary<int, int> { [match.CommanderId] = 1 });
        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int>
        {
            [b1] = match.CommanderId,
            [b2] = match.CommanderId
        }));

        var events = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        var hits = events.OfType<DamageDealtEvent>().ToList();

        // CR 510.1c / 702.19b / 616.1: asigna 1 letal (Deathtouch) a cada bloqueador y arrolla 3 al defensor; City on Fire triplica cada asignación
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, b1, 3, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, b2, 3, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, 1, 9, IsCombatDamage: true, IsCommanderDamage: true));
        Assert.Equal(Zone.Graveyard, match.State.GetCard(b1).CurrentZone);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(b2).CurrentZone);
        Assert.Equal(31, match.State.Players[1].Life);
        Assert.Equal(9, match.State.Players[1].CommanderDamageReceived[match.CommanderId]);
    }
}
