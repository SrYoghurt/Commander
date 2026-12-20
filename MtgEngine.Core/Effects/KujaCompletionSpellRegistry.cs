using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos de cierre para Kuja.txt (Hellish Rebuke, Mages' Contest, Plumb the Forbidden,
/// Transpose con Rebound, Twinflame y Wheel of Misfortune).
/// </summary>
internal static class KujaCompletionSpellRegistry
{
    public const string MagesContestBidKey = "kuja_mages_contest_bid";
    public const string WheelChoiceKey = "kuja_wheel_of_misfortune";
    public const string ReboundCastKey = "kuja_rebound_cast";
    public const string PlumbSacrificeKey = "kuja_plumb_sacrifice";

    private static readonly int[] WheelNumbers = [0, 1, 3, 5, 7, 10];
    private static readonly string[] WheelLabels = ["Elegir 0", "Elegir 1", "Elegir 3", "Elegir 5", "Elegir 7", "Elegir 10"];

    public static void RegisterSpells(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Hellish Rebuke"] = new(
            TargetKind.None, string.Empty,
            (s, i, _) => s.GetPlayer(i.ControllerId).HellishRebukeActiveThisTurn = true);

        map["Mages' Contest"] = new(
            TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila para pujar vidas",
            ResolveMagesContest);

        map["Plumb the Forbidden"] = new(
            TargetKind.None, string.Empty, ResolvePlumbTheForbidden);

        map["Transpose"] = new(
            TargetKind.None, string.Empty, ResolveTranspose);

        map["Twinflame"] = new(
            TargetKind.ControlledCreature, "Elige criatura controlada para copiar con Haste hasta el End Step",
            ResolveTwinflame);

        map["Wheel of Misfortune"] = new(
            TargetKind.None, string.Empty, ResolveWheelOfMisfortune);
    }

    public static bool TryResolveOption(
        GameState state, OptionChoiceContinuation continuation, int selectedOptionIndex, List<GameEvent> events)
    {
        if (continuation.Key == MagesContestBidKey) { ResolveMagesContestBid(state, continuation, selectedOptionIndex, events); return true; }
        if (continuation.Key == WheelChoiceKey) { ResolveWheelChoice(state, continuation, selectedOptionIndex, events); return true; }
        if (continuation.Key == ReboundCastKey) { ResolveReboundCast(state, continuation, selectedOptionIndex, events); return true; }
        return false;
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext ctx)
    {
        if (ctx.Continuation.Key != PlumbSacrificeKey || ctx.Args.Count == 0) return false;
        var sourceCardId = ctx.Args[0];
        for (var k = 0; k < ctx.ChosenCardIds.Count; k++)
            TargetChoiceManager.CastSpellCopyOnStack(ctx.State, ctx.ControllerId, sourceCardId, [], "Plumb the Forbidden", ctx.Events);
        return true;
    }

    private static void ResolveMagesContest(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0] && s.IsSpell);
        if (target is null) return;
        // Args: [casterId, targetControllerId, targetStackId, highBidderId, highBid]
        QueueNextBid(state, item.ControllerId, target.ControllerId, target.StackItemId,
            highBidderId: item.ControllerId, highBid: 1, nextBidderId: target.ControllerId, events);
    }

    private static void QueueNextBid(
        GameState state, int casterId, int oppId, int targetStackId,
        int highBidderId, int highBid, int nextBidderId, List<GameEvent> events)
    {
        var nextBid = highBid + 1;
        var nextPlayer = state.GetPlayer(nextBidderId);
        if (nextPlayer.HasLost || nextPlayer.Life < nextBid)
        {
            FinishMagesContest(state, casterId, targetStackId, highBidderId, highBid, events);
            return;
        }

        OptionChoiceManager.Queue(
            state, nextBidderId, "Mages' Contest",
            $"Puja actual: {highBid} vida(s). ¿Subir a {nextBid} o retirarte?",
            [$"Pujar {nextBid} vidas", "Retirarse"],
            new OptionChoiceContinuation(MagesContestBidKey, nextBidderId, [casterId, oppId, targetStackId, highBidderId, highBid]),
            events);
    }

    private static void ResolveMagesContestBid(
        GameState state, OptionChoiceContinuation cont, int selectedOptionIndex, List<GameEvent> events)
    {
        if (cont.Args.Count < 5) return;
        var (casterId, oppId, targetStackId, highBidderId, highBid) = (cont.Args[0], cont.Args[1], cont.Args[2], cont.Args[3], cont.Args[4]);
        if (selectedOptionIndex == 0)
        {
            var otherPlayer = cont.ControllerId == casterId ? oppId : casterId;
            QueueNextBid(state, casterId, oppId, targetStackId, cont.ControllerId, highBid + 1, otherPlayer, events);
            return;
        }

        FinishMagesContest(state, casterId, targetStackId, highBidderId, highBid, events);
    }

    private static void FinishMagesContest(
        GameState state, int casterId, int targetStackId, int winnerId, int winningBid, List<GameEvent> events)
    {
        ResourceEffectHandlers.AdjustLife(state.GetPlayer(winnerId), -winningBid, events);
        if (winnerId != casterId) return;
        var target = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId && s.IsSpell);
        if (target is null) return;
        InteractionEffectHandlers.CounterTargetSpell(state, new StackItem
        { StackItemId = 0, SourceInstanceId = 0, ControllerId = casterId, TargetIds = [targetStackId] }, 0, events);
    }

    private static void ResolvePlumbTheForbidden(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!item.IsCopy)
        {
            var ownCreatures = state.Battlefield.Where(id =>
                state.GetCard(id).ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))).ToArray();
            if (ownCreatures.Length > 0)
            {
                CardChoiceManager.Queue(
                    state, item.ControllerId, "Plumb the Forbidden",
                    "Puedes sacrificar cualquier número de criaturas para copiar Plumb the Forbidden",
                    Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: ownCreatures, OnlyIncludedIds: true),
                    CardChoiceOperation.Sacrifice, 0, ownCreatures.Length, events,
                    new CardChoiceContinuation(PlumbSacrificeKey, item.ControllerId, [item.SourceInstanceId]));
            }
        }
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 1, events);
    }

    private static void ResolveTranspose(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 1, 1, events);
        CardChoiceManager.Queue(
            state, item.ControllerId, "Transpose", "Descarta 1 carta de tu mano",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, 1, 1, events);

        if (item.IsCopy || item.CastFromZone != Zone.Hand) return;
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Wizard", 0, 1, events, "Creature Token — Wizard", colors: ["B"]);
        if (state.Cards.TryGetValue(item.SourceInstanceId, out var card) && card.CurrentZone == Zone.Graveyard)
        {
            state.MoveCardZone(card.InstanceId, Zone.Exile);
            events.Add(new ZoneChangedEvent(card.InstanceId, Zone.Graveyard, Zone.Exile));
            var player = state.GetPlayer(item.ControllerId);
            if (!player.ReboundExiledCardIds.Contains(card.InstanceId))
                player.ReboundExiledCardIds.Add(card.InstanceId);
        }
    }

    private static void ResolveReboundCast(
        GameState state, OptionChoiceContinuation cont, int selectedOptionIndex, List<GameEvent> events)
    {
        if (selectedOptionIndex != 0 || cont.Args.Count == 0) return;
        if (!state.Cards.TryGetValue(cont.Args[0], out var card) || card.CurrentZone != Zone.Exile) return;
        FreeCastPromptRules.CastExiledCardFreeOnStack(state, cont.ControllerId, card, [], events);
    }

    private static void ResolveTwinflame(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        var before = state.Battlefield.Count;
        ResourceEffectHandlers.CreateTokenCopies(state, item.ControllerId, target, 1, events);
        for (var idx = before; idx < state.Battlefield.Count; idx++)
        {
            var copy = state.GetCard(state.Battlefield[idx]);
            if (!copy.UntilEndOfTurnKeywords.Contains("Haste", StringComparer.OrdinalIgnoreCase))
                copy.UntilEndOfTurnKeywords.Add("Haste");
            copy.HasSummoningSickness = false;
            copy.ExileAtNextEndStep = true;
        }
    }

    private static void ResolveWheelOfMisfortune(GameState state, StackItem item, List<GameEvent> events)
    {
        var aliveIds = state.Players.Where(p => !p.HasLost).Select(p => p.PlayerId).ToArray();
        if (aliveIds.Length == 0) return;
        // Args: [sourceId, totalPlayers, nextIndex, p0, n0, p1, n1, ...]
        QueueWheelPlayer(state, item.SourceInstanceId, aliveIds, 0, [], events);
    }

    private static void QueueWheelPlayer(
        GameState state, int sourceId, int[] aliveIds, int index, List<int> pairs, List<GameEvent> events)
    {
        var args = new List<int> { sourceId, aliveIds.Length, index };
        args.AddRange(aliveIds);
        args.AddRange(pairs);
        OptionChoiceManager.Queue(
            state, aliveIds[index], "Wheel of Misfortune", "Elige un número secreto para Wheel of Misfortune",
            WheelLabels, new OptionChoiceContinuation(WheelChoiceKey, aliveIds[index], args), events);
    }

    private static void ResolveWheelChoice(
        GameState state, OptionChoiceContinuation cont, int selectedOptionIndex, List<GameEvent> events)
    {
        if (cont.Args.Count < 3) return;
        var sourceId = cont.Args[0];
        var count = cont.Args[1];
        var idx = cont.Args[2];
        var aliveIds = cont.Args.Skip(3).Take(count).ToArray();
        var pairs = cont.Args.Skip(3 + count).ToList();
        var chosen = WheelNumbers[Math.Clamp(selectedOptionIndex, 0, WheelNumbers.Length - 1)];
        pairs.Add(aliveIds[idx]);
        pairs.Add(chosen);

        if (idx + 1 < count)
        {
            QueueWheelPlayer(state, sourceId, aliveIds, idx + 1, pairs, events);
            return;
        }

        var results = new List<(int PlayerId, int Number)>();
        for (var i = 0; i + 1 < pairs.Count; i += 2) results.Add((pairs[i], pairs[i + 1]));
        var maxNum = results.Max(r => r.Number);
        var minNum = results.Min(r => r.Number);
        var source = state.Cards.GetValueOrDefault(sourceId);
        foreach (var (pid, num) in results)
        {
            var player = state.GetPlayer(pid);
            if (player.HasLost) continue;
            if (num == maxNum && maxNum > 0)
            {
                var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, pid, maxNum, false, true);
                ResourceEffectHandlers.ApplyDamageLifeLoss(player, dmg, events);
                events.Add(new DamageDealtEvent(sourceId, pid, dmg, false, false));
            }
            if (num != minNum)
            {
                foreach (var cid in player.Hand.ToArray())
                { state.MoveCardZone(cid, Zone.Graveyard); events.Add(new ZoneChangedEvent(cid, Zone.Hand, Zone.Graveyard)); }
                ResourceEffectHandlers.DrawCards(state, pid, 7, 0, events);
            }
        }
    }
}
