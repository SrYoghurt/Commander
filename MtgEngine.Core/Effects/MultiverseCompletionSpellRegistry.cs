using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos y resoluciones de TargetChoice restantes para Multiverse_Reforged.txt.
/// </summary>
internal static class MultiverseCompletionSpellRegistry
{
    public const string ElderspellDestroyKey = "multiverse_elderspell_destroy";

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Blasphemous Edict"] = new(
            TargetKind.None, string.Empty, ResolveBlasphemousEdict,
            AlternativeCost: new SpellAlternativeCostDefinition("{B}", MinimumCreaturesOnBattlefield: 13));

        map["Mana Drain"] = new(
            TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila", ResolveManaDrain);

        map["Restoration Seminar"] = new(
            TargetKind.NonlandPermanentInOwnGraveyard,
            "Elige una carta de permanente no tierra en tu cementerio",
            ResolveRestorationSeminar,
            ExileOnResolve: true);

        map["Tale's End"] = new(
            TargetKind.StackItem,
            "Elige habilidad activada, disparada o hechizo legendario en la pila",
            ResolveTalesEnd,
            ExtraTargetCheck: ValidateTalesEndTarget);

        map["The Elderspell"] = new(
            TargetKind.None, string.Empty, ResolveTheElderspell);
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (isPlayer || !state.Cards.TryGetValue(targetId, out var target) || target.CurrentZone != Zone.Battlefield)
            return false;

        switch (choice.EffectKind)
        {
            case TargetChoiceEffectKind.IchormoonAddCounter:
                var counterType = target.Counters.Where(kv => kv.Value > 0).Select(kv => kv.Key).FirstOrDefault();
                if (target.Counters.GetValueOrDefault(counterType) > 0)
                    PermanentLifecycleHelper.AddCounters(target, choice.PlayerId, counterType, 1, events);
                return true;
            case TargetChoiceEffectKind.OathOfTeferiFlicker:
                state.MoveCardZone(target.InstanceId, Zone.Exile);
                events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Exile));
                state.GetPlayer(choice.PlayerId).OathOfTeferiReturnCardIds.Add(target.InstanceId);
                return true;
            case TargetChoiceEffectKind.ElderspellBoostPlaneswalker:
                PermanentLifecycleHelper.AddCounters(target, choice.PlayerId, CounterType.Loyalty, choice.Amount, events);
                return true;
            default:
                return false;
        }
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        if (ctx.Continuation.Key != ElderspellDestroyKey) return false;
        var destroyed = 0;
        foreach (var id in ctx.ChosenCardIds)
        {
            if (!ctx.State.Cards.TryGetValue(id, out var pw) || pw.CurrentZone != Zone.Battlefield) continue;
            InteractionEffectHandlers.DestroyTarget(ctx.State, new StackItem
            {
                StackItemId = 0, SourceInstanceId = 0, ControllerId = ctx.ControllerId, TargetIds = [id]
            }, false, false, 0, ctx.Events);
            if (pw.CurrentZone != Zone.Battlefield) destroyed++;
        }

        if (destroyed <= 0) return true;
        var hasOwnPw = ctx.State.Battlefield.Any(id =>
            ctx.State.GetCard(id).ControllerId == ctx.ControllerId && CardFaceHelper.IsPlaneswalker(ctx.State.GetCard(id)));
        if (hasOwnPw)
        {
            TargetChoiceManager.Queue(
                ctx.State, ctx.ControllerId, 0, "The Elderspell",
                $"Elige un planeswalker que controles para poner {destroyed * 2} contadores de lealtad",
                TargetKind.Planeswalker, TargetChoiceEffectKind.ElderspellBoostPlaneswalker,
                destroyed * 2, isOptional: false, ctx.Events,
                cardFilter: id => ctx.State.GetCard(id).ControllerId == ctx.ControllerId);
        }
        return true;
    }

    private static void ResolveBlasphemousEdict(GameState state, StackItem _, List<GameEvent> events)
    {
        foreach (var player in state.Players.Where(p => !p.HasLost))
        {
            var creatures = state.Battlefield
                .Where(id => state.GetCard(id).ControllerId == player.PlayerId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)))
                .ToArray();
            if (creatures.Length == 0) continue;
            if (creatures.Length <= 13)
            {
                PermanentLifecycleHelper.SacrificePermanents(state, creatures, events);
                continue;
            }

            CardChoiceManager.Queue(
                state, player.PlayerId, "Blasphemous Edict",
                "Elige 13 criaturas que controles para sacrificar",
                Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(Types: ["Creature"]),
                CardChoiceOperation.Sacrifice, 13, 13, events);
        }
    }

    private static void ResolveManaDrain(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var targetStack = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetStack is null || !targetStack.IsSpell) return;
        var targetCard = state.GetCard(targetStack.SourceInstanceId);
        var mv = (int)targetCard.Definition.ManaValue + targetStack.XValue;

        var countBefore = state.Stack.Count;
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        if (state.Stack.Count < countBefore && mv > 0)
            state.GetPlayer(item.ControllerId).PendingManaDrainColorless += mv;
    }

    private static void ResolveRestorationSeminar(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0)
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, item.TargetIds[0], item.ControllerId, false, events);

        var player = state.GetPlayer(item.ControllerId);
        if (!item.IsCopy && !player.ParadigmExiledCardIds.Contains(item.SourceInstanceId))
            player.ParadigmExiledCardIds.Add(item.SourceInstanceId);
    }

    private static string? ValidateTalesEndTarget(GameState state, int _, int targetStackId)
    {
        var stackItem = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId);
        if (stackItem is null) return "El objetivo debe estar en la pila.";
        if (!stackItem.IsSpell) return null;
        return CardTypeHelper.IsLegendary(state.GetCard(stackItem.SourceInstanceId).Definition)
            ? null : "Tale's End solo contrarresta habilidades o hechizos legendarios.";
    }

    private static void ResolveTalesEnd(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var stackItem = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (stackItem is null) return;
        if (stackItem.IsSpell) { InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events); return; }
        state.Stack.Remove(stackItem);
        events.Add(new SpellCounteredEvent(stackItem.StackItemId, item.ControllerId));
    }

    private static void ResolveTheElderspell(GameState state, StackItem item, List<GameEvent> events)
    {
        var pwIds = state.Battlefield
            .Where(id => SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, TargetKind.Planeswalker, id))
            .ToArray();
        if (pwIds.Length == 0) return;
        CardChoiceManager.Queue(
            state, item.ControllerId, "The Elderspell",
            "Elige cualquier número de planeswalkers objetivo para destruir",
            Zone.Battlefield, CardChoiceScope.AnyPlayer,
            new CardChoiceFilter(Types: ["Planeswalker"], IncludeCardIds: pwIds, OnlyIncludedIds: true),
            CardChoiceOperation.SelectOnly, 0, pwIds.Length, events,
            new CardChoiceContinuation(ElderspellDestroyKey, item.ControllerId, []));
    }
}
