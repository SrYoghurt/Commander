using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class YgraFoodAbilityPromptTests
{
    [Fact]
    public void P21_CabbageMerchantPrompt_ShouldSelectTwoUntappedControlledFoodsThenManaColor()
    {
        var ability = new ActivatedAbilityView(0, "Tap two untapped Foods: Add one mana of any color",
            TargetKind.None, true, true, TapControlledTypeCost: "Food", TapControlledTypeCount: 2);
        var merchant = Card(1, "The Cabbage Merchant", "Legendary Creature — Human Citizen", [ability]);
        var firstFood = Card(2, "Food A", "Artifact Token — Food");
        var secondFood = Card(3, "Food B", "Artifact Token — Food");
        var tappedFood = Card(4, "Tapped Food", "Artifact Token — Food") with { IsTapped = true };
        var opponentFood = Card(5, "Opponent Food", "Artifact Token — Food") with { ControllerId = 1 };
        var state = State([merchant, firstFood, secondFood, tappedFood, opponentFood]);
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, merchant, out _));
        Assert.Null(prompts.SelectAbility(0, 0));
        var firstOptions = ActionPromptOptionBuilder.Build(state, prompts).Options;
        Assert.Equal(2, firstOptions.Count);
        Assert.Null(firstOptions[0].Execute());

        var secondOptions = ActionPromptOptionBuilder.Build(state, prompts).Options;
        Assert.Single(secondOptions);
        Assert.Null(secondOptions[0].Execute());
        var colorOptions = ActionPromptOptionBuilder.Build(state, prompts).Options;
        Assert.Equal(5, colorOptions.Count);
        var action = Assert.IsType<ActivateAbilityAction>(Assert.Single(colorOptions, option => option.AccentMana == ManaColor.Blue).Execute());

        Assert.Equal(new[] { firstFood.InstanceId, secondFood.InstanceId }, action.CostCardIds);
        Assert.Equal(ManaColor.Blue, action.ManaChoice);
    }

    [Fact]
    public void P21_GildedGoosePrompt_ShouldCollectFoodCostBeforeManaColor()
    {
        var ability = new ActivatedAbilityView(1, "Tap, Sacrifice a Food: Add one mana of any color",
            TargetKind.None, true, true, SacrificeControlledType: "Food");
        var goose = Card(10, "Gilded Goose", "Creature — Bird", [ability]);
        var food = Card(11, "Food", "Artifact Token — Food");
        var prompts = new TableActionPromptState();
        var state = State([goose, food]);

        Assert.True(prompts.TryResolveCardClick(state, goose, out _));
        Assert.Null(prompts.SelectAbility(0, 1));
        var foodOption = Assert.Single(ActionPromptOptionBuilder.Build(state, prompts).Options);
        Assert.Null(foodOption.Execute());
        var colorOption = Assert.Single(ActionPromptOptionBuilder.Build(state, prompts).Options,
            option => option.AccentMana == ManaColor.Black);
        var action = Assert.IsType<ActivateAbilityAction>(colorOption.Execute());

        Assert.Equal([food.InstanceId], action.CostCardIds);
        Assert.Equal(ManaColor.Black, action.ManaChoice);
    }

    private static PlayerViewState State(IReadOnlyList<CardView> battlefield) => new()
    {
        ViewerPlayerId = 0,
        ActivePlayerId = 0,
        PriorityPlayerId = 0,
        CurrentPhase = TurnPhase.PrecombatMain,
        ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
        Battlefield = battlefield,
        Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 }]
    };

    private static CardView Card(int id, string name, string typeLine, IReadOnlyList<ActivatedAbilityView>? abilities = null) => new()
    {
        InstanceId = id,
        Name = name,
        TypeLine = typeLine,
        OwnerId = 0,
        ControllerId = 0,
        CurrentZone = Zone.Battlefield,
        AvailableAbilities = abilities ?? []
    };
}