using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;
using MtgEngine.Tests.Support;
using static MtgEngine.Tests.Support.EngineTestDriver;
using static MtgEngine.Tests.Support.FourPlayerMatchHelper;

namespace MtgEngine.Tests.Effects;

/// <summary>
/// P-21: sexto lote de planeswalkers de Multiverse Reforged (Commodore Guff).
/// </summary>
public sealed class MultiversePlaneswalkerBatchSixTests
{
    [Fact]
    public void P21_CommodoreGuffPlusOneCreatesRedWizardToken()
    {
        var (engine, state) = CreateMain1();
        var guff = CreatePlaneswalker(state, "Commodore Guff", "Guff", 5);

        Run(engine, new ActivateAbilityAction(0, guff.InstanceId, 0));
        ResolveTopOfStack(engine);

        Assert.Equal(6, guff.Counters[CounterType.Loyalty]);
        var wizard = Assert.Single(state.Battlefield.Select(state.GetCard), card => card.Definition.Name == "Wizard");
        Assert.Equal(0, wizard.ControllerId);
        Assert.True(wizard.IsToken);
    }

    [Fact]
    public void P21_CommodoreGuffMinusThreeDrawsAndDamagesByPlaneswalkerCount()
    {
        var (engine, state) = CreateMain1();
        var guff = CreatePlaneswalker(state, "Commodore Guff", "Guff", 5);
        CreatePlaneswalker(state, "Other Walker", "Test", 4);
        for (var index = 0; index < 3; index++)
            state.CreateCardInstance(Def($"lib-{index}", $"Library {index}", ["Sorcery"]), 0, Zone.Library);
        var handBefore = state.GetPlayer(0).Hand.Count;
        var lifeBefore = state.GetPlayer(1).Life;

        Run(engine, new ActivateAbilityAction(0, guff.InstanceId, 1));
        ResolveTopOfStack(engine);

        Assert.Equal(2, guff.Counters[CounterType.Loyalty]);
        Assert.Equal(handBefore + 2, state.GetPlayer(0).Hand.Count);
        Assert.Equal(lifeBefore - 2, state.GetPlayer(1).Life);
    }

    private static CardInstance CreatePlaneswalker(GameState state, string name, string subtype, int loyalty)
    {
        var card = state.CreateCardInstance(new CardDefinition
        {
            OracleId = name,
            ScryfallId = name,
            Name = name,
            ManaValue = 4,
            TypeLine = $"Legendary Planeswalker — {subtype}",
            Types = ["Planeswalker"],
            Supertypes = ["Legendary"],
            Subtypes = [subtype],
            BaseLoyalty = loyalty.ToString()
        }, 0, Zone.Battlefield);
        card.Counters[CounterType.Loyalty] = loyalty;
        return card;
    }
}
