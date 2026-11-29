using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace MtgEngine.Tests.Effects;

public sealed class LayerAndDamageReplacementTests
{
    [Fact]
    public void Bello_WithStreetRiot_ShouldAnimateArtifactsAndEnchantmentsInCr613OrderAndDrawOnCombatDamage()
    {
        var bello = Def("bl", "Bello, Bard of the Brambles", "{1}{R}{G}", ["Creature"], ["Raccoon", "Bard"], "", "3", "3", mv: 3);
        var lotus = Def("gl", "Gilded Lotus", "{5}", ["Artifact"], [], "", mv: 5);
        var riot = Def("sr", "Street Riot", "{4}{R}", ["Enchantment"], [], "", mv: 5);
        var equipment = Def("eq", "Sword of Feast and Famine", "{4}", ["Artifact"], ["Equipment"], "", mv: 4);
        var terminate = Def("tm", "Terminate", "{B}{R}", ["Instant"], [], "", mv: 2);

        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(bello, 0, Zone.Battlefield);
        var lotusCard = state.CreateCardInstance(lotus, 0, Zone.Battlefield);
        lotusCard.HasSummoningSickness = true; // Haste de Bello debe permitir atacar
        var riotCard = state.CreateCardInstance(riot, 0, Zone.Battlefield);
        var equipCard = state.CreateCardInstance(equipment, 0, Zone.Battlefield);
        var termId = state.CreateCardInstance(terminate, 1, Zone.Hand).InstanceId;

        // Capa 4 + 6 + 7b + 7c en turno del controlador: Gilded Lotus y Street Riot son 5/4 Elemental con Indestructible, Haste, Trample
        var view = PlayerViewStateBuilder.Build(state, 0);
        var lotusView = view.Battlefield.Single(c => c.InstanceId == lotusCard.InstanceId);
        var riotView = view.Battlefield.Single(c => c.InstanceId == riotCard.InstanceId);
        var equipView = view.Battlefield.Single(c => c.InstanceId == equipCard.InstanceId);

        Assert.Contains("Creature", lotusView.TypeLine);
        Assert.Contains("Elemental", lotusView.TypeLine);
        Assert.Equal(5, lotusView.EffectivePower);
        Assert.Equal(4, lotusView.EffectiveToughness);
        Assert.Contains("Indestructible", lotusView.Keywords);
        Assert.Contains("Haste", lotusView.Keywords);
        Assert.Contains("Trample", lotusView.Keywords);
        Assert.Equal(5, riotView.EffectivePower);
        Assert.DoesNotContain("Creature", equipView.TypeLine); // Equipment no se anima

        // Oponente puede hacer objetivo con Terminate (porque es Creature), pero Indestructible lo protege
        state.Players[1].ManaPool.Add(ManaColor.Black, 1);
        state.Players[1].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new PassPriorityAction(0)).IsSuccess);
        Assert.True(engine.ExecuteAction(new CastSpellAction(1, termId, [lotusCard.InstanceId])).IsSuccess);
        PassRound(engine);
        Assert.Equal(Zone.Battlefield, lotusCard.CurrentZone);

        // Avanzar a DeclareAttackers y atacar con Gilded Lotus animado -> 5 daño + roba 1 carta por trigger de Bello
        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        var handBefore = state.Players[0].Hand.Count;
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [lotusCard.InstanceId] = 1 })).IsSuccess);
        PassRound(engine); // DeclareBlockers -> CombatDamage + trigger de robo de Bello
        PassRound(engine); // Resuelve trigger de robo

        Assert.Equal(35, state.Players[1].Life);
        Assert.Equal(handBefore + 1, state.Players[0].Hand.Count);

        // En el turno del oponente, Bello deja de animar
        Assert.True(engine.ExecuteAction(new EndTurnAction(0)).IsSuccess);
        AdvanceToStep(engine, TurnStep.Main1);
        Assert.Equal(1, state.Players[state.ActivePlayerIndex].PlayerId);
        Assert.False(CardCharacteristicEvaluator.IsCreature(state, lotusCard));
        Assert.False(CardCharacteristicEvaluator.HasKeyword(state, lotusCard, "Indestructible"));
    }

    [Fact]
    public void DamageReplacementModifiers_ShouldApplyCityGratuitousSolphimAndTorbranInCr616Order()
    {
        var city = Def("cf", "City on Fire", "{5}{R}{R}{R}", ["Enchantment"], [], "", mv: 8);
        var violence = Def("gv", "Gratuitous Violence", "{2}{R}{R}{R}", ["Enchantment"], [], "", mv: 5);
        var solphim = Def("sm", "Solphim, Mayhem Dominus", "{2}{R}{R}", ["Creature"], ["Horror"], "", "5", "4", mv: 4, colorIdentity: ["R"]);
        var torbran = Def("tb", "Torbran, Thane of Red Fell", "{1}{R}{R}{R}", ["Creature"], ["Dwarf"], "", "2", "4", mv: 4, colorIdentity: ["R"]);
        var bear = Def("br", "Grizzly Bears", "{1}{G}", ["Creature"], ["Bear"], "", "2", "2", mv: 2);
        var bolt = Def("lb", "Lightning Bolt", "{R}", ["Instant"], [], "", mv: 1, colorIdentity: ["R"]);

        var (engine, state) = CreateTwoPlayerMain1();
        state.CreateCardInstance(solphim, 0, Zone.Battlefield);
        state.CreateCardInstance(torbran, 0, Zone.Battlefield);
        var boltId = state.CreateCardInstance(bolt, 0, Zone.Hand).InstanceId;

        // Lightning Bolt (3 base, rojo, no-combate a oponente): (3 * 2 [Solphim]) + 2 [Torbran] = 8
        state.Players[0].ManaPool.Add(ManaColor.Red, 1);
        Assert.True(engine.ExecuteAction(new CastSpellAction(0, boltId, [1])).IsSuccess);
        PassRound(engine);
        Assert.Equal(32, state.Players[1].Life);

        // Gratuitous Violence (x2 solo criaturas) + City on Fire (x3): Grizzly Bears 2/2 -> 2 * 2 * 3 = 12 daño de combate
        state.CreateCardInstance(violence, 0, Zone.Battlefield);
        state.CreateCardInstance(city, 0, Zone.Battlefield);
        var bearId = state.CreateCardInstance(bear, 0, Zone.Battlefield).InstanceId;

        AdvanceToStep(engine, TurnStep.DeclareAttackers);
        Assert.True(engine.ExecuteAction(new DeclareAttackersAction(0, new Dictionary<int, int> { [bearId] = 1 })).IsSuccess);
        PassRound(engine); // DeclareBlockers -> CombatDamage
        Assert.Equal(20, state.Players[1].Life);
    }

    private static (GameEngine Engine, GameState State) CreateTwoPlayerMain1()
    {
        var players = new List<PlayerState> { new(0, "J1"), new(1, "J2") };
        var state = new GameState(players);
        var filler = Def("f", "Mountain", "", ["Land"], ["Mountain"], "");
        foreach (var p in players)
            for (var i = 0; i < 15; i++) state.CreateCardInstance(filler, p.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToStep(engine, TurnStep.Main1);
        return (engine, state);
    }

    private static void AdvanceToStep(GameEngine engine, TurnStep step)
    {
        var guard = 0;
        while (engine.State.CurrentStep != step && guard++ < 40)
            engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId));
        Assert.Equal(step, engine.State.CurrentStep);
    }

    private static void PassRound(GameEngine engine)
    {
        for (var i = 0; i < 2; i++)
            Assert.True(engine.ExecuteAction(new PassPriorityAction(engine.State.Players[engine.State.PriorityPlayerIndex].PlayerId)).IsSuccess);
    }

    private static CardDefinition Def(
        string id,
        string name,
        string manaCost,
        string[] types,
        string[] subtypes,
        string oracleText,
        string power = "",
        string toughness = "",
        decimal mv = 0,
        string[]? colorIdentity = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = mv,
        TypeLine = string.Join(" ", types),
        Types = types,
        Subtypes = subtypes,
        OracleText = oracleText,
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness,
        ColorIdentity = colorIdentity ?? []
    };
}
