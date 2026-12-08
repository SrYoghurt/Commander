using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

internal static class ProsperDeckSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        // P-24: these impulsive-draw spells use the shared exile permission model.
        map["Apex of Power"] = NoTarget(ResolveApexOfPower);
        map["Commune with Lava"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, i.XValue, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Galvanic Relay"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 1, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Glimpse the Impossible"] = NoTarget(ResolveGlimpseTheImpossible);
        map["Ignite the Future"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 3, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e,
            freeCast: i.CastFromZone == Zone.Graveyard));
        map["Inspired Tinkering"] = NoTarget(ResolveInspiredTinkering);
        map["March of Reckless Joy"] = new(TargetKind.None, string.Empty, ResolveMarchOfRecklessJoy,
            AdditionalCost: SpellAdditionalCostKind.ExileRedCards);
        map["Reckless Impulse"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(
            s, i.ControllerId, 2, ExilePlayExpiry.EndOfCurrentTurn, e));
    }

    private static void ResolveApexOfPower(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.CastFromZone == Zone.Hand)
            ResourceEffectHandlers.AddMana(state, item.ControllerId, ManaColor.Red, 10, events);
        PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, 7, ExilePlayExpiry.EndOfCurrentTurn, events,
            card => !CardTypeHelper.IsLand(card.Definition), freeCast: true);
    }

    private static void ResolveInspiredTinkering(GameState state, StackItem item, List<GameEvent> events)
    {
        PermanentLifecycleHelper.ExileTopPlayable(
            state, item.ControllerId, 3, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, events);
        ResourceEffectHandlers.CreateTokens(state, item.ControllerId, 3, "Treasure", 0, 0, events,
            "Artifact Token — Treasure");
    }

    private static void ResolveMarchOfRecklessJoy(GameState state, StackItem item, List<GameEvent> events)
    {
        var exiledIds = PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, item.XValue,
            ExilePlayExpiry.EndOfAllowedPlayerNextTurn, events, permissionFilter: _ => false);
        CardChoiceManager.Queue(state, item.ControllerId, "March of Reckless Joy",
            "Elige hasta dos de esas cartas para poder jugarlas hasta el final de tu próximo turno",
            Zone.Exile, CardChoiceScope.Own,
            new CardChoiceFilter(IncludeCardIds: exiledIds, OnlyIncludedIds: true),
            CardChoiceOperation.GrantExilePlayPermission, 0, 2, events,
            grantedExilePlayPermission: new PlayFromExilePermission(
                item.ControllerId, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, state.TurnNumber));
    }

    private static void ResolveGlimpseTheImpossible(GameState state, StackItem item, List<GameEvent> events)
    {
        var exiledIds = PermanentLifecycleHelper.ExileTopPlayable(state, item.ControllerId, 3,
            ExilePlayExpiry.EndOfCurrentTurn, events, linkedSourceId: item.SourceInstanceId);
        if (exiledIds.Count > 0)
            state.PendingDelayedEffects.Add(new PendingDelayedEffect(
                "glimpse_delayed_cleanup", item.SourceInstanceId, item.ControllerId, state.TurnNumber, exiledIds));
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);
}