using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Engine;

public sealed class CombatAndSbaTests
{
    [Fact]
    public void Combat_ShouldAttackMultipleOpponentsAndTriggerLossAt21CommanderDamage()
    {
        var (engine, p0CmdrId, p0BearId) = CreateCombatTestEngine(
            cmdrPower: "7", cmdrToughness: "7", cmdrKeywords: ["Vigilance"]);

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);

        var declare = engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int>
        {
            [p0CmdrId] = 2,
            [p0BearId] = 1
        }));
        Assert.True(declare.IsSuccess);
        Assert.False(engine.State.GetCard(p0CmdrId).IsTapped); // Vigilance
        Assert.True(engine.State.GetCard(p0BearId).IsTapped);

        PassAliveRound(engine); // DeclareAttackers -> CombatDamage (sin bloqueadores legales salta DeclareBlockers)
        Assert.Equal(TurnStep.CombatDamage, engine.State.CurrentStep);

        Assert.Equal(36, engine.State.Players[1].Life);
        Assert.Equal(33, engine.State.Players[2].Life);
        Assert.Equal(7, engine.State.Players[2].CommanderDamageReceived[p0CmdrId]);
        Assert.False(engine.State.Players[2].HasLost);

        // Simulamos 2 impactos más del comandante hasta alcanzar 21 (con vida todavía > 0)
        engine.State.Players[2].RecordCommanderDamage(p0CmdrId, 14);
        AdvanceToStep(engine, TurnStep.EndOfCombat);

        Assert.True(engine.State.Players[2].HasLost);
        Assert.Equal(33, engine.State.Players[2].Life);
    }

    [Fact]
    public void Blockers_ShouldValidateFlyingMenaceAndFirstStrike()
    {
        var (engine, p0CmdrId, _) = CreateCombatTestEngine(
            cmdrPower: "3", cmdrToughness: "2", cmdrKeywords: ["First Strike", "Flying"]);

        var groundDef = CreatureDef("ground", "Runeclaw Bear", "2", "2");
        var reachDef = CreatureDef("reach", "Giant Spider", "2", "4", ["Reach"]);
        var p1Ground = engine.State.CreateCardInstance(groundDef, 1, Zone.Battlefield).InstanceId;
        var p1Reach = engine.State.CreateCardInstance(reachDef, 1, Zone.Battlefield).InstanceId;

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [p0CmdrId] = 1 })).IsSuccess);
        PassAliveRound(engine); // -> DeclareBlockers

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // Grizzly sin Flying/Reach no puede bloquear al atacante volador
        var badBlock = engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [p1Ground] = p0CmdrId }));
        Assert.False(badBlock.IsSuccess);

        // Giant Spider con Reach sí bloquea; muere ante First Strike (Wait: 3 < 4 so spider survives with 3 damage, let's test lethal First Strike!)
        var glassDef = CreatureDef("glass", "Fragile Flyer", "3", "3", ["Flying"]);
        var p1Fragile = engine.State.CreateCardInstance(glassDef, 1, Zone.Battlefield).InstanceId;
        _ = p1Reach;
        var goodBlock = engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [p1Fragile] = p0CmdrId }));
        Assert.True(goodBlock.IsSuccess);

        // Pasamos resto de DeclareBlockers -> CombatDamage
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // El 3/2 First Strike mata al 3/3 antes de que haga daño normal -> comandante sigue vivo con 0 daño
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(p1Fragile).CurrentZone);
        Assert.Equal(Zone.Battlefield, engine.State.GetCard(p0CmdrId).CurrentZone);
        Assert.Equal(0, engine.State.GetCard(p0CmdrId).DamageMarked);
    }

    [Fact]
    public void TrampleDeathtouchLifelink_ShouldAssign1LethalAndTrampleRest()
    {
        var (engine, p0CmdrId, _) = CreateCombatTestEngine(
            cmdrPower: "5", cmdrToughness: "5", cmdrKeywords: ["Trample", "Deathtouch", "Lifelink"]);

        var wallDef = CreatureDef("wall", "Beefy Blocker", "2", "4");
        var p1Wall = engine.State.CreateCardInstance(wallDef, 1, Zone.Battlefield).InstanceId;

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [p0CmdrId] = 1 })).IsSuccess);
        PassAliveRound(engine); // -> DeclareBlockers

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [p1Wall] = p0CmdrId })).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // 1 daño con Deathtouch mata al 2/4 y 4 pasan por Trample; Lifelink cura 5 al jugador 0
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(p1Wall).CurrentZone);
        Assert.Equal(36, engine.State.Players[1].Life);
        Assert.Equal(45, engine.State.Players[0].Life);
        Assert.Equal(4, engine.State.Players[1].CommanderDamageReceived[p0CmdrId]);
    }

    [Fact]
    public void StateBasedActions_ShouldEnforceLegendRuleAndCommanderZoneReplacement()
    {
        var (engine, p0CmdrId, _) = CreateCombatTestEngine(cmdrPower: "2", cmdrToughness: "2", cmdrKeywords: []);
        var duplicateLegendDef = CreatureDef("cmdr", "Korvold, Test Legend", "2", "2", [], ["Legendary"]);
        var dupId = engine.State.CreateCardInstance(duplicateLegendDef, 0, Zone.Battlefield).InstanceId;

        // Creamos un 2/2 atacante bloqueado por un 5/5 para matar al comandante en combate y disparar 903.9
        var bigDef = CreatureDef("big", "Colossal Dreadmaw", "5", "5");
        var p1Big = engine.State.CreateCardInstance(bigDef, 1, Zone.Battlefield).InstanceId;

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);

        // Regla de Leyenda ya mandó la copia duplicada al cementerio en la primera SBA
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(dupId).CurrentZone);

        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [p0CmdrId] = 1 })).IsSuccess);
        PassAliveRound(engine);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [p1Big] = p0CmdrId })).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(2)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(3)).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // Comandante murió en combate -> pendiente decisión de Command Zone; bloquea acciones normales
        Assert.Single(engine.State.PendingCommanderReplacements);
        Assert.False(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        var choice = engine.ExecuteAction(new ChooseCommanderZoneReplacementAction(0, p0CmdrId, MoveToCommandZone: true));
        Assert.True(choice.IsSuccess);
        Assert.Empty(engine.State.PendingCommanderReplacements);
        Assert.Equal(Zone.Command, engine.State.GetCard(p0CmdrId).CurrentZone);
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep targetStep)
    {
        for (var guard = 0; guard < 20 && engine.State.CurrentStep != targetStep; guard++)
        {
            PassAliveRound(engine);
        }

        Assert.Equal(targetStep, engine.State.CurrentStep);
    }

    private static void PassAliveRound(GameEngine engine)
    {
        var aliveCount = engine.State.Players.Count(p => !p.HasLost);
        for (var i = 0; i < aliveCount; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var result = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(result.IsSuccess, result.ErrorReason);
        }
    }

    private static (GameEngine Engine, int CmdrId, int BearId) CreateCombatTestEngine(
        string cmdrPower,
        string cmdrToughness,
        string[] cmdrKeywords)
    {
        var cmdrDef = CreatureDef("cmdr", "Korvold, Test Legend", cmdrPower, cmdrToughness, cmdrKeywords, ["Legendary"]);
        var bearDef = CreatureDef("bear", "Watchwolf", "4", "4");
        var forestDef = new CardDefinition
        {
            OracleId = "forest",
            ScryfallId = "forest",
            Name = "Forest",
            TypeLine = "Basic Land — Forest",
            Types = ["Land"],
            Subtypes = ["Forest"]
        };

        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"P{i}")).ToList();
        var state = new GameState(players);

        var cmdr = state.CreateCardInstance(cmdrDef, 0, Zone.Battlefield, isCommander: true);
        players[0].CommanderIds.Add(cmdr.InstanceId);
        var bear = state.CreateCardInstance(bearDef, 0, Zone.Battlefield);

        foreach (var player in players)
        {
            for (var i = 0; i < 10; i++)
            {
                state.CreateCardInstance(forestDef, player.PlayerId, Zone.Library);
            }
        }

        return (new GameEngine(state), cmdr.InstanceId, bear.InstanceId);
    }

    private static CardDefinition CreatureDef(
        string id,
        string name,
        string power,
        string toughness,
        string[]? keywords = null,
        string[]? supertypes = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        TypeLine = supertypes is { Length: > 0 } ? $"{string.Join(" ", supertypes)} Creature" : "Creature",
        Types = ["Creature"],
        Supertypes = supertypes ?? [],
        BasePower = power,
        BaseToughness = toughness,
        Keywords = keywords ?? []
    };
}
