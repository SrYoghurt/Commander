using GodotClient.Services;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Core.Views;

namespace GodotClient.Tests.Services;

public sealed class TableAbilityCostPromptTests
{
    [Fact]
    public void SavvyHunter_ShouldSendBothFoodIdsAsSacrificeCosts()
    {
        var savvy = Card(1, "Savvy Hunter", "Creature — Human Warrior", []);
        savvy = savvy with
        {
            AvailableAbilities =
            [
                new ActivatedAbilityView(0, "Sacrificar dos Foods: robar una carta", TargetKind.None, false, true,
                    SacrificeControlledType: "Food", SacrificeControlledCount: 2)
            ]
        };
        var foodA = Card(2, "Food A", "Artifact — Food", []);
        var foodB = Card(3, "Food B", "Artifact — Food", []);
        var state = new PlayerViewState
        {
            ViewerPlayerId = 0,
            ActivePlayerId = 0,
            PriorityPlayerId = 0,
            CurrentPhase = TurnPhase.PrecombatMain,
            ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
            Battlefield = [savvy, foodA, foodB],
            Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", MaxLandsPerTurn = 1 }]
        };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, savvy, out _));
        Assert.Null(prompts.SelectAbility(0, 0));
        var options = ActionPromptOptionBuilder.Build(state, prompts).Options;
        Assert.Equal(2, options.Count);
        Assert.Null(options[0].Execute());
        var action = Assert.IsType<ActivateAbilityAction>(options[1].Execute());

        Assert.Equal(new[] { foodA.InstanceId, foodB.InstanceId }, action.CostCardIds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CamelliaForage_ShouldConfirmOneFoodOrThreeGraveyardCards(bool useGraveyardCards)
    {
        var forage = new ActivatedAbilityView(0, "{2}, Forage", TargetKind.None, false, true, ForageCost: true);
        var camellia = Card(10, "Camellia, the Seedmiser", "Creature — Squirrel Druid", [forage]);
        var food = Card(11, "Food", "Artifact — Food", []);
        var graveyardCards = new[]
        {
            Card(12, "Forest A", "Basic Land — Forest", []),
            Card(13, "Forest B", "Basic Land — Forest", []),
            Card(14, "Forest C", "Basic Land — Forest", [])
        }.Select(card => card with { CurrentZone = Zone.Graveyard }).ToArray();
        var state = new PlayerViewState
        {
            ViewerPlayerId = 0,
            ActivePlayerId = 0,
            PriorityPlayerId = 0,
            CurrentPhase = TurnPhase.PrecombatMain,
            ViewerManaPool = new ManaPoolView(0, 0, 0, 0, 0, 0, 0),
            Battlefield = [camellia, food],
            Players = [new PlayerPublicView { PlayerId = 0, Name = "Local", Graveyard = graveyardCards }]
        };
        var prompts = new TableActionPromptState();

        Assert.True(prompts.TryResolveCardClick(state, camellia, out _));
        Assert.Null(prompts.SelectAbility(0, 0));
        var selectedCosts = useGraveyardCards ? graveyardCards : [food];
        foreach (var cost in selectedCosts)
        {
            var options = ActionPromptOptionBuilder.Build(state, prompts).Options;
            Assert.Null(Assert.Single(options, option => option.Text.EndsWith(cost.Name, StringComparison.Ordinal)).Execute());
        }

        var finalOptions = ActionPromptOptionBuilder.Build(state, prompts).Options;
        var confirm = Assert.Single(finalOptions, option => option.Text == "Confirmar Forage");
        Assert.False(confirm.Disabled);
        var action = Assert.IsType<ActivateAbilityAction>(confirm.Execute());

        Assert.Equal(selectedCosts.Select(card => card.InstanceId), action.CostCardIds);
    }

    private static CardView Card(int id, string name, string typeLine, IReadOnlyList<ActivatedAbilityView> abilities) => new()
    {
        InstanceId = id,
        Name = name,
        TypeLine = typeLine,
        OwnerId = 0,
        ControllerId = 0,
        CurrentZone = Zone.Battlefield,
        AvailableAbilities = abilities
    };
}