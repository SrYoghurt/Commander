using MtgEngine.Core.Actions;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Engine;

public sealed class CombatAndSbaTests
{
    [Fact]
    public void Combat_ShouldAttackMultipleOpponentsAndTriggerLossAt21CommanderDamage()
    {
        var match = CombatMatch.Create("7", "7", "Vigilance");
        var engine = match.Engine;
        match.StartAndDeclareAttack(new Dictionary<int, int>
        {
            [match.CommanderId] = 2,
            [match.BearId] = 1
        });

        Assert.False(match.State.GetCard(match.CommanderId).IsTapped); // Vigilance
        Assert.True(match.State.GetCard(match.BearId).IsTapped);

        var dmg1 = AdvanceToStep(engine, TurnStep.CombatDamage);
        var combatHits = dmg1.OfType<DamageDealtEvent>().ToList();
        Assert.Contains(new DamageDealtEvent(match.BearId, 1, 4, IsCombatDamage: true, IsCommanderDamage: false), combatHits);
        Assert.Contains(new DamageDealtEvent(match.CommanderId, 2, 7, IsCombatDamage: true, IsCommanderDamage: true), combatHits);
        Assert.Equal(36, match.State.Players[1].Life);
        Assert.Equal(33, match.State.Players[2].Life);
        Assert.Equal(7, match.State.Players[2].CommanderDamageReceived[match.CommanderId]);
        Assert.False(match.State.Players[2].HasLost);

        // Segundo ataque real del comandante en el siguiente turno de J1 (Turno 5 -> 14 daño de comandante)
        AdvanceToTurnStep(engine, 5, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [match.CommanderId] = 2 }));
        AdvanceToStep(engine, TurnStep.CombatDamage);
        Assert.Equal(14, match.State.Players[2].CommanderDamageReceived[match.CommanderId]);
        Assert.False(match.State.Players[2].HasLost);

        // Tercer ataque real en Turno 9 -> alcanza 21 de daño de comandante con vida restante > 0
        AdvanceToTurnStep(engine, 9, TurnStep.DeclareAttackers);
        Run(engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [match.CommanderId] = 2 }));
        var lethalEvents = AdvanceToStep(engine, TurnStep.CombatDamage);

        var lost = Assert.Single(lethalEvents.OfType<PlayerLostEvent>());
        Assert.Equal(2, lost.PlayerId);
        Assert.Contains("21", lost.Reason);
        Assert.True(match.State.Players[2].HasLost);
        Assert.Equal(21, match.State.Players[2].CommanderDamageReceived[match.CommanderId]);
        Assert.Equal(19, match.State.Players[2].Life);
    }

    [Fact]
    public void Blockers_ShouldValidateFlyingReachAndMenace()
    {
        var match = CombatMatch.Create("3", "3", "Flying");
        var menaceId = match.AddCreature(TestCards.Creature("menace", "Goblin War Drums", "4", "4", ["Menace"]), 0);
        var ground1 = match.AddCreature(TestCards.Creature("g1", "Runeclaw Bear", "2", "2"), 1);
        var ground2 = match.AddCreature(TestCards.Creature("g2", "Grizzly Bears", "2", "2"), 1);
        var reachId = match.AddCreature(TestCards.Creature("reach", "Giant Spider", "2", "4", ["Reach"]), 1);

        match.DeclareAttackAndOpenBlocks(new Dictionary<int, int>
        {
            [match.CommanderId] = 1,
            [menaceId] = 1
        });

        // Criatura terrestre sin Flying/Reach no puede bloquear al atacante volador
        AssertRejected(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int> { [ground1] = match.CommanderId }),
            ActionErrorCode.InvalidBlockDeclaration);

        // Menace rechaza ser bloqueado por una sola criatura
        AssertRejected(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int> { [ground1] = menaceId }),
            ActionErrorCode.InvalidBlockDeclaration);

        // Reach bloquea Flying y 2 criaturas bloquean Menace legalmente
        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int>
        {
            [reachId] = match.CommanderId,
            [ground1] = menaceId,
            [ground2] = menaceId
        }));

        var combatEvents = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        Assert.Equal(Zone.Battlefield, match.State.GetCard(reachId).CurrentZone);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(ground1).CurrentZone);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(ground2).CurrentZone);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(menaceId).CurrentZone);
        Assert.Equal(40, match.State.Players[1].Life);
        Assert.Contains(combatEvents.OfType<DamageDealtEvent>(), e => e.SourceId == match.CommanderId && e.TargetId == reachId && e.Amount == 3);
    }

    [Fact]
    public void FirstStrike_ShouldDealDamageBeforeNormalPassAndKillBlockerBeforeStrikeBack()
    {
        var match = CombatMatch.Create("3", "2", "First Strike", "Flying");
        var duelistId = match.AddCreature(TestCards.Creature("duelist", "Silver Knight", "2", "2", ["First Strike"]), 0);
        var fragileFlyer = match.AddCreature(TestCards.Creature("glass", "Fragile Flyer", "3", "3", ["Flying"]), 1);
        var sturdyGuard = match.AddCreature(TestCards.Creature("guard", "Hill Guard", "2", "4"), 1);

        match.DeclareAttackAndOpenBlocks(new Dictionary<int, int>
        {
            [match.CommanderId] = 1,
            [duelistId] = 1
        });
        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int>
        {
            [fragileFlyer] = match.CommanderId,
            [sturdyGuard] = duelistId
        }));

        var events = AdvanceToStep(match.Engine, TurnStep.CombatDamage).ToList();

        // Orden observable: First Strike daña primero, el 3/3 muere en SBA intermedia, y solo el 2/4 sobreviviente devuelve daño
        var cmdrHitIdx = events.FindIndex(e => e is DamageDealtEvent d && d.SourceId == match.CommanderId && d.TargetId == fragileFlyer && d.Amount == 3);
        var duelistHitIdx = events.FindIndex(e => e is DamageDealtEvent d && d.SourceId == duelistId && d.TargetId == sturdyGuard && d.Amount == 2);
        var flyerDeathIdx = events.FindIndex(e => e is ZoneChangedEvent z && z.CardInstanceId == fragileFlyer && z.ToZone == Zone.Graveyard);
        var guardStrikeBackIdx = events.FindIndex(e => e is DamageDealtEvent d && d.SourceId == sturdyGuard && d.TargetId == duelistId && d.Amount == 2);

        Assert.True(cmdrHitIdx >= 0 && duelistHitIdx >= 0 && flyerDeathIdx >= 0 && guardStrikeBackIdx >= 0);
        Assert.True(cmdrHitIdx < flyerDeathIdx, "El daño First Strike debe preceder a la muerte por SBA.");
        Assert.True(duelistHitIdx < guardStrikeBackIdx, "First Strike debe resolverse antes del paso de daño normal.");
        Assert.True(flyerDeathIdx < guardStrikeBackIdx, "La SBA de First Strike debe correr antes del daño normal.");
        Assert.DoesNotContain(events.OfType<DamageDealtEvent>(), d => d.SourceId == fragileFlyer);

        Assert.Equal(Zone.Graveyard, match.State.GetCard(fragileFlyer).CurrentZone);
        Assert.Equal(Zone.Battlefield, match.State.GetCard(match.CommanderId).CurrentZone);
        Assert.Equal(0, match.State.GetCard(match.CommanderId).DamageMarked);
        Assert.Equal(Zone.Graveyard, match.State.GetCard(duelistId).CurrentZone);
        Assert.Equal(Zone.Battlefield, match.State.GetCard(sturdyGuard).CurrentZone);
    }

    [Fact]
    public void TrampleDeathtouchLifelink_ShouldAssign1LethalAndTrampleRest()
    {
        var match = CombatMatch.Create("5", "5", "Trample", "Deathtouch", "Lifelink");
        var wallId = match.AddCreature(TestCards.Creature("wall", "Beefy Blocker", "2", "4"), 1);

        match.DeclareAttackAndOpenBlocks(new Dictionary<int, int> { [match.CommanderId] = 1 });
        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int> { [wallId] = match.CommanderId }));

        var combatEvents = AdvanceToStep(match.Engine, TurnStep.CombatDamage);
        var hits = combatEvents.OfType<DamageDealtEvent>().ToList();

        // 1 daño con Deathtouch al 2/4, 4 arrollan al jugador 1 como Commander Damage, y el bloqueador devuelve 2
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, wallId, 1, IsCombatDamage: true, IsCommanderDamage: false));
        Assert.Single(hits, new DamageDealtEvent(match.CommanderId, 1, 4, IsCombatDamage: true, IsCommanderDamage: true));
        Assert.Single(hits, new DamageDealtEvent(wallId, match.CommanderId, 2, IsCombatDamage: true, IsCommanderDamage: false));

        Assert.Equal(Zone.Graveyard, match.State.GetCard(wallId).CurrentZone);
        Assert.Equal(36, match.State.Players[1].Life);
        Assert.Equal(45, match.State.Players[0].Life);
        Assert.Equal(4, match.State.Players[1].CommanderDamageReceived[match.CommanderId]);
    }

    [Fact]
    public void StateBasedActions_ShouldEnforceLegendRuleAndCommanderZoneReplacement()
    {
        var match = CombatMatch.Create("2", "2");
        var duplicateLegend = TestCards.Creature("cmdr", CombatMatch.CommanderName, "2", "2", supertypes: ["Legendary"]);
        var dupId = match.AddCreature(duplicateLegend, 0);
        var bigId = match.AddCreature(TestCards.Creature("big", "Colossal Dreadmaw", "5", "5"), 1);

        // Al iniciar el partido, SBA detecta duplicados legendarios y pide elegir cuál conservar
        match.Engine.StartMatch();
        var legendChoice = Assert.Single(match.State.PendingCardChoices);
        Run(match.Engine, new ResolveCardChoiceAction(0, legendChoice.ChoiceId, [match.CommanderId]));
        Assert.Equal(Zone.Graveyard, match.State.GetCard(dupId).CurrentZone);

        AdvanceToStep(match.Engine, TurnStep.DeclareAttackers);
        Run(match.Engine, new DeclareAttackersAction(0, new Dictionary<int, int> { [match.CommanderId] = 1 }));
        AdvanceToStep(match.Engine, TurnStep.DeclareBlockers);
        Run(match.Engine, new PassPriorityAction(0));

        Run(match.Engine, new DeclareBlockersAction(1, new Dictionary<int, int> { [bigId] = match.CommanderId }));
        AdvanceToStep(match.Engine, TurnStep.CombatDamage);

        // Comandante murió en combate -> pendiente decisión de Command Zone; bloquea acciones normales y rechaza carta inválida
        Assert.Single(match.State.PendingCommanderReplacements);
        AssertRejected(match.Engine, new PassPriorityAction(0), ActionErrorCode.PendingCommanderDecision);
        AssertRejected(match.Engine, new ChooseCommanderZoneReplacementAction(0, bigId, MoveToCommandZone: true),
            ActionErrorCode.InvalidCommanderChoice);

        Run(match.Engine, new ChooseCommanderZoneReplacementAction(0, match.CommanderId, MoveToCommandZone: true));
        Assert.Empty(match.State.PendingCommanderReplacements);
        Assert.Equal(Zone.Command, match.State.GetCard(match.CommanderId).CurrentZone);
    }
}
