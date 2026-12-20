using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

public sealed class KeywordsAndPreventionBlockThreeTests
{
    [Fact]
    public void Defender_Shadow_Forestwalk_And_CantBeBlockedText_ShouldBeEnforcedByCombatValidator()
    {
        var (engine, state) = CreateMain1();
        var wall = state.CreateCardInstance(Def("tw", "Tinder Wall", ["Creature"], "0", "3", keywords: ["Defender"]), 0, Zone.Battlefield);
        var shadowAtk = state.CreateCardInstance(Def("sa", "Soltari Foot Soldier", ["Creature"], "1", "1", keywords: ["Shadow"]), 0, Zone.Battlefield);
        var normalAtk = state.CreateCardInstance(Def("na", "Grizzly Bears", ["Creature"], "2", "2"), 0, Zone.Battlefield);
        var forestwalkAtk = state.CreateCardInstance(Def("fw", "Chatterfang, Squirrel General", ["Creature"], "3", "3", keywords: ["Forestwalk"]), 0, Zone.Battlefield);
        var spelldancer = state.CreateCardInstance(
            Def("ms", "Mercurial Spelldancer", ["Creature"], "2", "1") with { OracleText = "This creature can't be blocked." },
            0, Zone.Battlefield);

        var normalBlk = state.CreateCardInstance(Def("nb", "Hill Giant", ["Creature"], "3", "3"), 1, Zone.Battlefield);
        var shadowBlk = state.CreateCardInstance(Def("sb", "Dauthi Slayer", ["Creature"], "2", "2", keywords: ["Shadow"]), 1, Zone.Battlefield);
        state.CreateCardInstance(Def("fo", "Forest", ["Land"], subtypes: ["Forest"]), 1, Zone.Battlefield);

        PassRound(engine); // BeginCombat
        PassRound(engine); // DeclareAttackers

        // Defender no puede atacar
        var wallAtk = engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [wall.InstanceId] = 1 }));
        Assert.False(wallAtk.IsSuccess);

        // Atacar con Shadow, Normal, Forestwalk y Spelldancer
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int>
        {
            [shadowAtk.InstanceId] = 1,
            [normalAtk.InstanceId] = 1,
            [forestwalkAtk.InstanceId] = 1,
            [spelldancer.InstanceId] = 1
        })).IsSuccess);
        PassRound(engine); // DeclareBlockers
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);

        // Bloqueos ilegales: normal vs Shadow, Shadow vs normal, cualquiera vs Forestwalk (J1 tiene Forest), cualquiera vs Spelldancer
        Assert.False(engine.CanExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [normalBlk.InstanceId] = shadowAtk.InstanceId })));
        Assert.False(engine.CanExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [shadowBlk.InstanceId] = normalAtk.InstanceId })));
        Assert.False(engine.CanExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [normalBlk.InstanceId] = forestwalkAtk.InstanceId })));
        Assert.False(engine.CanExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int> { [normalBlk.InstanceId] = spelldancer.InstanceId })));

        // Bloqueo legal: Shadow bloquea a Shadow y Normal bloquea a Normal
        Assert.True(engine.CanExecuteAction(new DeclareBlockersAction(1, new Dictionary<int, int>
        {
            [shadowBlk.InstanceId] = shadowAtk.InstanceId,
            [normalBlk.InstanceId] = normalAtk.InstanceId
        })));
    }

    [Fact]
    public void Prowess_And_Exalted_ShouldTriggerDeclarativelyFromKeywords()
    {
        var (engine, state) = CreateMain1();
        var prowessCard = state.CreateCardInstance(Def("pr", "Monastery Swiftspear", ["Creature"], "1", "2", keywords: ["Prowess"]), 0, Zone.Battlefield);
        state.CreateCardInstance(Def("ex", "Ignoble Hierarch", ["Creature"], "0", "1", keywords: ["Exalted"]), 0, Zone.Battlefield);
        var bolt = state.CreateCardInstance(Def("lb", "Lightning Bolt", ["Instant"], manaCost: "{R}", mv: 1), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, bolt.InstanceId, TargetIds: [1])).IsSuccess);
        PassRound(engine); // Resuelve Prowess (+1/+1 -> 2/3)
        PassRound(engine); // Resuelve Bolt
        Assert.Equal(2, CardCharacteristicEvaluator.GetEffectivePower(state, prowessCard));
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectiveToughness(state, prowessCard));

        // Atacar solo dispara Exalted (+1/+1 -> 3/4)
        PassRound(engine); // BeginCombat
        PassRound(engine); // DeclareAttackers
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [prowessCard.InstanceId] = 1 })).IsSuccess);
        PassRound(engine); // Resuelve Exalted
        Assert.Equal(3, CardCharacteristicEvaluator.GetEffectivePower(state, prowessCard));
        Assert.Equal(4, CardCharacteristicEvaluator.GetEffectiveToughness(state, prowessCard));
    }

    [Fact]
    public void Ward_ShouldPayLifeOrManaOnOpponentTarget_AndCounterWhenUnpayable()
    {
        var (engine, state) = CreateMain1();
        var valgavoth = state.CreateCardInstance(
            Def("vg", "Valgavoth, Harrower of Souls", ["Creature"], "4", "4", keywords: ["Flying", "Ward"]) with { OracleText = "Flying\nWard—Pay 2 life." },
            1, Zone.Battlefield);
        var manaWard = state.CreateCardInstance(
            Def("mw", "Graveyard Trespasser", ["Creature"], "3", "3", keywords: ["Ward"]) with { OracleText = "Ward {2}" },
            1, Zone.Battlefield);

        var term1 = state.CreateCardInstance(Def("t1", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand);
        var term2 = state.CreateCardInstance(Def("t2", "Terminate", ["Instant"], manaCost: "{B}{R}", mv: 2), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);

        // Con 0 maná sobrante tras pagar {B}{R}, Ward {2} contrarresta el hechizo
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, term1.InstanceId, TargetIds: [manaWard.InstanceId])).IsSuccess);
        PassRound(engine); // Resuelve Ward {2} -> contrarresta Terminate
        Assert.Equal(Zone.Battlefield, manaWard.CurrentZone);
        Assert.Equal(Zone.Graveyard, term1.CurrentZone);

        // Vaciamos maná sobrante a exacto {B}{R} para probar Ward—Pay 2 life con vida suficiente
        state.GetPlayer(0).ManaPool.Empty();
        state.GetPlayer(0).ManaPool.Add(ManaColor.Black, 1);
        state.GetPlayer(0).ManaPool.Add(ManaColor.Red, 1);
        var j1HandBefore = state.GetPlayer(1).Hand.Count;
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, term2.InstanceId, TargetIds: [valgavoth.InstanceId])).IsSuccess);
        PassRound(engine); // Resuelve Ward—Pay 2 life -> J0 pierde 2 vidas (38) y dispara Valgavoth (turno de J0)
        Assert.Equal(38, state.GetPlayer(0).Life);
        PassRound(engine); // Resuelve trigger de Valgavoth -> J1 roba 1 carta
        Assert.Equal(j1HandBefore + 1, state.GetPlayer(1).Hand.Count);
        PassRound(engine); // Resuelve Terminate -> Valgavoth muere
        Assert.Equal(Zone.Graveyard, valgavoth.CurrentZone);
    }

    [Fact]
    public void LifegainPrevention_ShouldEnforceSulfuricVortex_LordOfPain_AndRoilingVortex()
    {
        var (engine, state) = CreateMain1();
        var lord = state.CreateCardInstance(Def("lop", "The Lord of Pain", ["Creature"], "5", "5"), 0, Zone.Battlefield);
        var bear = state.CreateCardInstance(Def("lb", "Healer's Hawk", ["Creature"], "1", "1", keywords: ["Flying", "Lifelink"]), 1, Zone.Battlefield);
        var swords = state.CreateCardInstance(Def("stp", "Swords to Plowshares", ["Instant"], manaCost: "{W}", mv: 1), 0, Zone.Hand);
        var bloodfell = state.CreateCardInstance(Def("bc", "Bloodfell Caves", ["Land"]), 0, Zone.Hand);
        state.GetPlayer(0).ManaPool.Add(ManaColor.White, 1);

        // The Lord of Pain bloquea ganancia de vida de oponentes (J1 no gana vida con Swords), pero J0 sí gana vida
        Assert.True(engine.ExecuteAction(new PlayLandAction(0, bloodfell.InstanceId)).IsSuccess);
        PassRound(engine);
        Assert.Equal(41, state.GetPlayer(0).Life);

        Assert.True(engine.ExecuteAction(new CastSpellAction(0, swords.InstanceId, TargetIds: [bear.InstanceId])).IsSuccess);
        PassRound(engine); // Resuelve disparador de The Lord of Pain
        var lopChoice = Assert.Single(state.PendingTargetChoices);
        Assert.True(engine.ExecuteAction(new ResolveTargetChoiceAction(0, lopChoice.ChoiceId, 2, TargetIsPlayer: true)).IsSuccess);
        PassRound(engine); // Resuelve Swords to Plowshares
        Assert.Equal(40, state.GetPlayer(1).Life); // Bloqueado por The Lord of Pain

        // Sulfuric Vortex bloquea ganancia de vida de TODOS (incluido su controlador)
        state.MoveCardZone(lord.InstanceId, Zone.Graveyard);
        state.CreateCardInstance(Def("sv", "Sulfuric Vortex", ["Enchantment"]), 0, Zone.Battlefield);
        var zuran = state.CreateCardInstance(Def("zo", "Zuran Orb", ["Artifact"]), 0, Zone.Battlefield);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(0, zuran.InstanceId, 0, CostCardIds: [bloodfell.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(41, state.GetPlayer(0).Life); // No ganó +2 vidas por Sulfuric Vortex

        // Roiling Vortex {R} impide ganar vida a los oponentes este turno
        var vortex = state.CreateCardInstance(Def("rv", "Roiling Vortex", ["Enchantment"]), 1, Zone.Battlefield);
        state.GetPlayer(1).ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new ActivateAbilityAction(1, vortex.InstanceId, 0)).IsSuccess);
        PassRound(engine);
        Assert.True(state.GetPlayer(0).CantGainLifeThisTurn);
    }
}
