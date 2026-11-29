using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.State;

namespace MtgEngine.Tests.Engine;

public sealed class CombatTriggersAndTrampleTests
{
    [Fact]
    public void UnblockedCombat_ShouldAutoReduceLifeWhenNoLegalBlockersExist()
    {
        var (engine, p0CmdrId, _) = CreateEngine(cmdrPower: "4", cmdrToughness: "4", cmdrKeywords: ["Flying"]);
        var groundDef = CreatureDef("bear", "Runeclaw Bear", "2", "2");
        engine.State.CreateCardInstance(groundDef, 1, Zone.Battlefield); // sin Flying/Reach

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [p0CmdrId] = 1 })).IsSuccess);

        // Al pasar prioridad en DeclareAttackers, como el defensor no tiene bloqueadores legales, entra directo a CombatDamage
        PassAliveRound(engine);
        Assert.Equal(TurnStep.CombatDamage, engine.State.CurrentStep);
        Assert.Equal(36, engine.State.Players[1].Life);
    }

    [Fact]
    public void TrampleAndNonTrample_ShouldFollowDamageAssignmentRules()
    {
        var (engine, p0CmdrId, p0BearId) = CreateEngine(cmdrPower: "7", cmdrToughness: "7", cmdrKeywords: ["Trample"]);
        var lifelinkDef = CreatureDef("ll", "Ajani Pridemate", "5", "5", ["Lifelink"]);
        var p0Lifelink = engine.State.CreateCardInstance(lifelinkDef, 0, Zone.Battlefield).InstanceId;

        var smallDef = CreatureDef("sm", "Goblin Token", "2", "2");
        var midDef = CreatureDef("md", "Hill Giant", "3", "3");
        var indDef = CreatureDef("in", "Darksteel Wall", "0", "4", ["Indestructible"]);

        var b1 = engine.State.CreateCardInstance(smallDef, 1, Zone.Battlefield).InstanceId;
        var b2 = engine.State.CreateCardInstance(midDef, 1, Zone.Battlefield).InstanceId;
        var b3 = engine.State.CreateCardInstance(smallDef, 2, Zone.Battlefield).InstanceId;
        var bInd = engine.State.CreateCardInstance(indDef, 2, Zone.Battlefield).InstanceId;

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int>
        {
            [p0CmdrId] = 1,
            [p0Lifelink] = 2,
            [p0BearId] = 2
        })).IsSuccess);
        PassAliveRound(engine); // -> DeclareBlockers

        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [b1] = p0CmdrId, [b2] = p0CmdrId })).IsSuccess);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(1)).IsSuccess);
        Assert.True(engine.ExecuteAction(new DeclareBlockersAction(2, new Dictionary<int, int> { [b3] = p0Lifelink, [bInd] = p0BearId })).IsSuccess);
        PassAliveRound(engine); // P2, P3, P0, P1 pasan -> CombatDamage
        Assert.Equal(TurnStep.CombatDamage, engine.State.CurrentStep);

        // 7/7 Trample bloqueado por 2/2 + 3/3: mata a ambos y arrolla 2 de daño a Jugador 1
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(b1).CurrentZone);
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(b2).CurrentZone);
        Assert.Equal(38, engine.State.Players[1].Life);

        // 5/5 Lifelink SIN Trample bloqueado por 2/2: asigna los 5 completos al bloqueador y gana 5 vidas (CR 510.1c)
        Assert.Equal(Zone.Graveyard, engine.State.GetCard(b3).CurrentZone);
        Assert.Equal(45, engine.State.Players[0].Life);
        Assert.Equal(40, engine.State.Players[2].Life);
        _ = bInd;
    }

    [Fact]
    public void CombatDamageTriggers_ShouldFireForRagavanAndProsperousBandit()
    {
        var (engine, _, _) = CreateEngine(cmdrPower: "2", cmdrToughness: "2", cmdrKeywords: []);
        var ragavanDef = CreatureDef("rg", "Ragavan, Nimble Pilferer", "2", "1");
        var banditDef = CreatureDef("pb", "Prosperous Bandit", "2", "2", ["First Strike"]);
        var ragavanId = engine.State.CreateCardInstance(ragavanDef, 0, Zone.Battlefield).InstanceId;
        var banditId = engine.State.CreateCardInstance(banditDef, 0, Zone.Battlefield).InstanceId;

        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int>
        {
            [ragavanId] = 1,
            [banditId] = 2
        })).IsSuccess);

        // Sin bloqueadores pasa directo a CombatDamage, reduce vidas y apila los triggers de Ragavan y Bandit
        PassAliveRound(engine);
        Assert.Equal(TurnStep.CombatDamage, engine.State.CurrentStep);
        Assert.Equal(38, engine.State.Players[1].Life);
        Assert.Equal(38, engine.State.Players[2].Life);
        Assert.Equal(2, engine.State.Stack.Count);

        PassAliveRound(engine); // Resuelve 1er trigger
        PassAliveRound(engine); // Resuelve 2do trigger

        var treasures = engine.State.Battlefield.Count(id => engine.State.GetCard(id).Definition.Name == "Treasure");
        Assert.Equal(3, treasures); // 1 de Ragavan + 2 de Prosperous Bandit
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep targetStep)
    {
        for (var guard = 0; guard < 20 && engine.State.CurrentStep != targetStep; guard++) PassAliveRound(engine);
        Assert.Equal(targetStep, engine.State.CurrentStep);
    }

    private static void PassAliveRound(GameEngine engine)
    {
        var aliveCount = engine.State.Players.Count(p => !p.HasLost);
        for (var i = 0; i < aliveCount; i++)
        {
            var holderId = engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId;
            var res = engine.ExecuteAction(new PassPriorityAction(holderId));
            Assert.True(res.IsSuccess, res.ErrorReason);
        }
    }

    private static (GameEngine Engine, int CmdrId, int BearId) CreateEngine(string cmdrPower, string cmdrToughness, string[] cmdrKeywords)
    {
        var players = Enumerable.Range(0, 4).Select(i => new PlayerState(i, $"J{i + 1}")).ToList();
        var state = new GameState(players);
        var filler = new CardDefinition { OracleId = "f", ScryfallId = "f", Name = "Forest", TypeLine = "Land", Types = ["Land"], Subtypes = ["Forest"] };
        foreach (var p in players) for (var i = 0; i < 12; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var cmdr = state.CreateCardInstance(CreatureDef("c", "Cmdr", cmdrPower, cmdrToughness, cmdrKeywords, ["Legendary"]), 0, Zone.Battlefield, isCommander: true);
        players[0].CommanderIds.Add(cmdr.InstanceId);
        var bear = state.CreateCardInstance(CreatureDef("b", "Bear", "4", "4"), 0, Zone.Battlefield);
        return (new GameEngine(state), cmdr.InstanceId, bear.InstanceId);
    }

    private static CardDefinition CreatureDef(string id, string name, string power, string toughness, string[]? kw = null, string[]? sup = null) => new()
    {
        OracleId = id, ScryfallId = id, Name = name, TypeLine = "Creature", Types = ["Creature"],
        Subtypes = ["Beast"], Supertypes = sup ?? [], Keywords = kw ?? [], BasePower = power, BaseToughness = toughness
    };
}
