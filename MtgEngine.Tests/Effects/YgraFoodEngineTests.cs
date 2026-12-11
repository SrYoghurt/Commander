using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;

namespace MtgEngine.Tests.Effects;

public sealed class YgraFoodEngineTests
{
    [Fact]
    public void P21_CabbageMerchant_ShouldCreateFoodWhenAnOpponentCastsANoncreatureSpell()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(CabbageMerchantDefinition(), 0, Zone.Battlefield);
        var spell = state.CreateCardInstance(Def("opponent-instant", "Opponent Instant", ["Instant"], []), 1, Zone.Hand);
        Run(engine, new PassPriorityAction(0));

        Run(engine, new CastSpellAction(1, spell.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");
    }

    [Fact]
    public void P21_CabbageMerchant_ShouldSacrificeAFoodWhenACreatureDealsCombatDamageToItsController()
    {
        var (engine, state) = CreateMatch();
        state.CreateCardInstance(CabbageMerchantDefinition(), 0, Zone.Battlefield);
        var attacker = state.CreateCardInstance(Def("attacker", "Opponent Bear", ["Creature"], ["Bear"], "", "2", "2"), 1, Zone.Battlefield);
        var firstFood = CreateFood(state, 0);
        var secondFood = CreateFood(state, 0);
        var opponentFood = CreateFood(state, 1);
        var events = new List<GameEvent> { new DamageDealtEvent(attacker.InstanceId, 0, 2, true, false) };

        new TriggerManager().QueueTriggers(state, events, 0);
        Assert.Contains(state.Stack, item => item.TriggerKey == "cabbage_merchant_combat_food_sacrifice");
        ResolveTopOfStack(engine);

        var choice = Assert.Single(state.PendingCardChoices);
        Run(engine, new ResolveCardChoiceAction(0, choice.ChoiceId, [firstFood.InstanceId]));
        Assert.Equal(Zone.Graveyard, firstFood.CurrentZone);
        Assert.Equal(Zone.Battlefield, secondFood.CurrentZone);
        Assert.Equal(Zone.Battlefield, opponentFood.CurrentZone);
    }

    [Fact]
    public void P21_CabbageMerchant_ShouldTapTwoFoodsForOneChosenColor()
    {
        var (engine, state) = CreateMatch();
        var merchant = state.CreateCardInstance(CabbageMerchantDefinition(), 0, Zone.Battlefield);
        var firstFood = CreateFood(state, 0);
        var secondFood = CreateFood(state, 0);
        var opponentFood = CreateFood(state, 1);

        Run(engine, new ActivateAbilityAction(0, merchant.InstanceId, 0,
            ManaChoice: ManaColor.Blue, CostCardIds: [firstFood.InstanceId, secondFood.InstanceId]));

        Assert.True(firstFood.IsTapped);
        Assert.True(secondFood.IsTapped);
        Assert.False(opponentFood.IsTapped);
        Assert.Equal(1, state.Players[0].ManaPool.Blue);
    }

    [Fact]
    public void P21_CampsiteCuisine_ShouldCreateFoodWhenItOrALegendaryCreatureEnters()
    {
        var (engine, state) = CreateMatch();
        var cuisine = state.CreateCardInstance(CampsiteCuisineDefinition(), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        state.Players[0].ManaPool.Add(ManaColor.Colorless, 1);

        Run(engine, new CastSpellAction(0, cuisine.InstanceId));
        ResolveTopOfStack(engine);
        Assert.Single(state.Battlefield.Select(state.GetCard), card => card.IsToken && card.Definition.Name == "Food");

        var legendary = state.CreateCardInstance(Def("legendary-creature", "Legendary Bear", ["Creature"], ["Bear"], "", "2", "2",
            supertypes: ["Legendary"]), 0, Zone.Hand);
        state.Players[0].ManaPool.Add(ManaColor.Green, 1);
        Run(engine, new CastSpellAction(0, legendary.InstanceId));
        ResolveTopOfStack(engine);

        Assert.Equal(2, state.Battlefield.Select(state.GetCard).Count(card => card.IsToken && card.Definition.Name == "Food"));
    }

    private static (GameEngine Engine, GameState State) CreateMatch()
    {
        var players = new[] { new PlayerState(0, "J1"), new PlayerState(1, "J2") };
        var state = new GameState(players);
        foreach (var player in players)
            for (var index = 0; index < 8; index++)
                state.CreateCardInstance(TestCards.Forest(), player.PlayerId, Zone.Library);
        var engine = new GameEngine(state);
        engine.StartMatch();
        AdvanceToTurnStep(engine, 1, TurnStep.Main1);
        return (engine, state);
    }

    private static CardDefinition CabbageMerchantDefinition() => Def("cabbage-merchant", "The Cabbage Merchant", ["Creature"],
        ["Human", "Citizen"], "Whenever an opponent casts a noncreature spell, create a Food token.\n"
        + "Whenever a creature deals combat damage to you, sacrifice a Food token.\n"
        + "Tap two untapped Foods you control: Add one mana of any color.", "2", "2", "{2}{G}", 3,
        ["Food"], ["Legendary"]);

    private static CardDefinition CampsiteCuisineDefinition() => Def("campsite-cuisine", "Campsite Cuisine", ["Enchantment"], [],
        "Whenever this enchantment or a legendary creature you control enters, create a Food token.\n"
        + "Whenever you attack, you may sacrifice X Foods. When you do, up to X target attacking creatures each get +3/+3 and gain trample and indestructible until end of turn.",
        manaCost: "{1}{G}", manaValue: 2, colors: ["G"]);

    private static CardInstance CreateFood(GameState state, int controllerId) => state.CreateCardInstance(new CardDefinition
    {
        OracleId = $"food-{controllerId}-{state.Cards.Count}",
        ScryfallId = string.Empty,
        Name = "Food",
        TypeLine = "Artifact Token — Food",
        Types = ["Artifact"],
        Subtypes = ["Food"]
    }, controllerId, Zone.Battlefield, isToken: true);

    private static CardDefinition Def(
        string id,
        string name,
        string[] types,
        string[] subtypes,
        string oracleText = "",
        string power = "",
        string toughness = "",
        string manaCost = "",
        decimal manaValue = 0,
        string[]? keywords = null,
        string[]? supertypes = null,
        string[]? colors = null) => new()
    {
        OracleId = id,
        ScryfallId = id,
        Name = name,
        ManaCost = manaCost,
        ManaValue = manaValue,
        TypeLine = string.Join(" ", supertypes ?? []) + " " + string.Join(" ", types.Concat(subtypes)),
        Types = types,
        Subtypes = subtypes,
        Supertypes = supertypes ?? [],
        OracleText = oracleText,
        Keywords = keywords ?? [],
        Colors = colors ?? [],
        BasePower = string.IsNullOrEmpty(power) ? null : power,
        BaseToughness = string.IsNullOrEmpty(toughness) ? null : toughness
    };
}