using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos y continuaciones interactivas de cierre para chunli.txt
/// (Dig Through Time, Nexus of Fate, Restoration Magic, Reins of Power, Single Combat,
/// Mystic Sanctuary, Hurkyl, Sphinx-Bone Wand).
/// </summary>
internal static class ChunLiCompletionSpellRegistry
{
    public const string DigThroughTimeKey = "chunli_dig_through_time";
    public const string SingleCombatKeepKey = "chunli_single_combat_keep";
    public const string MysticSanctuaryTopKey = "chunli_mystic_sanctuary_top";
    public const string HurkylRevealKey = "chunli_hurkyl_reveal";

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Dig Through Time"] = new SpellEffectDefinition(
            TargetKind.None, string.Empty, ResolveDigThroughTime,
            AdditionalCost: SpellAdditionalCostKind.Delve);

        map["Nexus of Fate"] = new SpellEffectDefinition(
            TargetKind.None, string.Empty,
            (s, i, _) => s.ExtraTurnPlayerIds.Add(i.ControllerId));

        map["Restoration Magic"] = new SpellEffectDefinition(
            TargetKind.None, string.Empty, (_, _, _) => { },
            Modes:
            [
                new SpellModeDefinition("Cure — {0}: Hexproof e Indestructible a permanente objetivo",
                    TargetKind.Permanent, "Elige permanente objetivo",
                    (s, i, _) => GrantProtectionToTarget(s, i, 0, [])),
                new SpellModeDefinition("Cura — {1}: Hexproof e Indestructible a permanente objetivo y +3 vidas",
                    TargetKind.Permanent, "Elige permanente objetivo",
                    (s, i, e) => GrantProtectionToTarget(s, i, 3, e), AdditionalManaCost: "{1}"),
                new SpellModeDefinition("Curaga — {3}{W}: Todos tus permanentes ganan Hexproof e Indestructible y +6 vidas",
                    TargetKind.None, string.Empty, ResolveCuraga, AdditionalManaCost: "{3}{W}")
            ]);

        map["Reins of Power"] = new SpellEffectDefinition(
            TargetKind.Player, "Elige un oponente objetivo",
            ResolveReinsOfPower, ExtraTargetCheck: SpellCastRules.RequireOpponentPlayer);

        map["Single Combat"] = new SpellEffectDefinition(
            TargetKind.None, string.Empty, ResolveSingleCombat);
    }

    public static bool TryRunCardChoiceContinuation(CardChoiceContinuationContext context)
    {
        var (state, cont, selectedIds, events) = (context.State, context.Continuation, context.ChosenCardIds, context.Events);
        switch (cont.Key)
        {
            case DigThroughTimeKey:
                foreach (var id in cont.Args)
                    if (!selectedIds.Contains(id) && state.Cards.TryGetValue(id, out var card) && card.CurrentZone == Zone.Library)
                        state.MoveCardToBottomOfLibrary(id);
                return true;

            case SingleCombatKeepKey when cont.Args.Count > 0:
                var playerId = cont.Args[0];
                var kept = selectedIds.Count > 0 ? selectedIds[0] : -1;
                foreach (var id in state.Battlefield.ToArray())
                {
                    if (id == kept) continue;
                    var perm = state.GetCard(id);
                    if (perm.ControllerId == playerId
                        && (CardCharacteristicEvaluator.IsCreature(state, perm) || CardFaceHelper.IsPlaneswalker(perm)))
                        PermanentLifecycleHelper.SacrificePermanent(state, id, events);
                }
                return true;

            case MysticSanctuaryTopKey:
                if (selectedIds.Count > 0 && state.Cards.TryGetValue(selectedIds[0], out var gyCard) && gyCard.CurrentZone == Zone.Graveyard)
                {
                    state.MoveCardZone(gyCard.InstanceId, Zone.Library);
                    events.Add(new ZoneChangedEvent(gyCard.InstanceId, Zone.Graveyard, Zone.Library));
                }
                return true;

            case HurkylRevealKey:
                foreach (var id in cont.Args)
                    if (!selectedIds.Contains(id) && state.Cards.TryGetValue(id, out var card) && card.CurrentZone == Zone.Library)
                        state.MoveCardToBottomOfLibrary(id);
                return true;

            default:
                return false;
        }
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (choice.EffectKind != TargetChoiceEffectKind.SphinxBoneWandDamage) return false;
        if (!state.Cards.TryGetValue(choice.SourceInstanceId, out var wand) || wand.CurrentZone != Zone.Battlefield) return true;
        PermanentLifecycleHelper.AddCounters(wand, choice.PlayerId, CounterType.Charge, 1, events);
        var dmg = wand.Counters.GetValueOrDefault(CounterType.Charge, 0);
        if (dmg <= 0) return true;
        if (isPlayer)
        {
            var target = state.GetPlayer(targetId);
            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, wand, targetId, dmg, false, targetIsPlayer: true);
            ResourceEffectHandlers.ApplyDamageLifeLoss(target, finalDmg, events);
            events.Add(new DamageDealtEvent(wand.InstanceId, targetId, finalDmg, false, false));
        }
        else if (state.Cards.TryGetValue(targetId, out var perm) && perm.CurrentZone == Zone.Battlefield)
        {
            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, wand, perm.ControllerId, dmg, false);
            if (CardCharacteristicEvaluator.IsCreature(state, perm)) perm.DamageMarked += finalDmg;
            if (CardFaceHelper.IsPlaneswalker(perm))
                perm.Counters[CounterType.Loyalty] = Math.Max(0, perm.Counters.GetValueOrDefault(CounterType.Loyalty, 0) - finalDmg);
            events.Add(new DamageDealtEvent(wand.InstanceId, perm.InstanceId, finalDmg, false, false));
        }
        return true;
    }

    private static void ResolveDigThroughTime(GameState state, StackItem item, List<GameEvent> events)
    {
        var lib = state.GetPlayer(item.ControllerId).Library;
        var take = Math.Min(7, lib.Count);
        if (take == 0) return;
        var topIds = Enumerable.Range(1, take).Select(off => lib[^off]).ToArray();
        var pickCount = Math.Min(2, topIds.Length);
        CardChoiceManager.Queue(state, item.ControllerId, "Dig Through Time",
            $"Elige {pickCount} carta(s) de las {take} superiores para tu mano (el resto va al fondo)",
            Zone.Library, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: topIds, OnlyIncludedIds: true),
            CardChoiceOperation.ReturnToHand, pickCount, pickCount, events,
            new CardChoiceContinuation(DigThroughTimeKey, item.ControllerId, topIds));
    }

    private static void GrantProtectionToTarget(GameState state, StackItem item, int lifeGain, List<GameEvent> events)
    {
        if (item.TargetIds.Count > 0 && state.Cards.TryGetValue(item.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
        {
            target.UntilEndOfTurnKeywords.Add("Hexproof");
            target.UntilEndOfTurnKeywords.Add("Indestructible");
        }
        if (lifeGain > 0) ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), lifeGain, events);
    }

    private static void ResolveCuraga(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            if (c.ControllerId != item.ControllerId) continue;
            c.UntilEndOfTurnKeywords.Add("Hexproof");
            c.UntilEndOfTurnKeywords.Add("Indestructible");
        }
        ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(item.ControllerId), 6, events);
    }

    private static void ResolveReinsOfPower(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var oppId = item.TargetIds[0];
        var myCreatures = state.Battlefield.Select(state.GetCard)
            .Where(c => c.ControllerId == item.ControllerId && CardCharacteristicEvaluator.IsCreature(state, c)).ToArray();
        var oppCreatures = state.Battlefield.Select(state.GetCard)
            .Where(c => c.ControllerId == oppId && CardCharacteristicEvaluator.IsCreature(state, c)).ToArray();

        SwapControlUntilEot(myCreatures, item.ControllerId, oppId, events);
        SwapControlUntilEot(oppCreatures, oppId, item.ControllerId, events);
    }

    private static void SwapControlUntilEot(CardInstance[] creatures, int oldController, int newController, List<GameEvent> events)
    {
        foreach (var c in creatures)
        {
            if (c.IsTapped) { c.IsTapped = false; events.Add(new PermanentTappedEvent(c.InstanceId, false)); }
            c.ReturnControlAtEndOfTurnToPlayerId ??= oldController;
            c.ControllerId = newController;
            c.UntilEndOfTurnKeywords.Add("Haste");
            c.HasSummoningSickness = false;
        }
    }

    private static void ResolveSingleCombat(GameState state, StackItem item, List<GameEvent> events)
    {
        state.SingleCombatLockedUntilEndOfPlayerTurnId = item.ControllerId;
        state.SingleCombatCastTurnNumber = state.TurnNumber;
        foreach (var player in state.Players.Where(p => !p.HasLost))
        {
            var eligible = state.Battlefield.Where(id =>
            {
                var c = state.GetCard(id);
                return c.ControllerId == player.PlayerId
                    && (CardCharacteristicEvaluator.IsCreature(state, c) || CardFaceHelper.IsPlaneswalker(c));
            }).ToArray();
            if (eligible.Length <= 1) continue;
            CardChoiceManager.Queue(state, player.PlayerId, "Single Combat",
                "Elige 1 criatura o planeswalker para conservar (sacrificarás el resto)",
                Zone.Battlefield, CardChoiceScope.Own, new CardChoiceFilter(IncludeCardIds: eligible, OnlyIncludedIds: true),
                CardChoiceOperation.SelectOnly, 1, 1, events,
                new CardChoiceContinuation(SingleCombatKeepKey, player.PlayerId, [player.PlayerId]));
        }
    }
}
