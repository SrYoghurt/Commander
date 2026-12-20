using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos restantes para completar la cobertura funcional de ygra_beatdown.txt.
/// </summary>
internal static class YgraCompletionSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Deadly Dispute"] = new(
            TargetKind.None, string.Empty, ResolveDeadlyDispute,
            ExtraCastCheck: (s, p, _) => s.Battlefield.Any(id =>
            {
                var c = s.GetCard(id);
                return c.ControllerId == p && (CardCharacteristicEvaluator.IsCreature(s, c) || CardFaceHelper.HasType(c, "Artifact"));
            }) ? null : "Debes controlar un artefacto o criatura para sacrificar.",
            AdditionalCost: SpellAdditionalCostKind.SacrificeArtifactOrCreature);

        map["Tainted Strike"] = new(
            TargetKind.Creature, "Elige criatura objetivo", ResolveTaintedStrike);

        map["Legolas's Quick Reflexes"] = new(
            TargetKind.Creature, "Elige criatura objetivo", ResolveLegolasQuickReflexes);

        map["Saw in Half"] = new(
            TargetKind.Creature, "Elige criatura objetivo", ResolveSawInHalf);

        map["Second Harvest"] = new(
            TargetKind.None, string.Empty, ResolveSecondHarvest);

        map["Supper for Spiders"] = new(
            TargetKind.None, string.Empty, ResolveSupperForSpiders);

        map["Season of Gathering"] = new(
            TargetKind.None, string.Empty,
            (s, i, e) => YgraCompletionOptionRules.StartSeasonOfGathering(s, i.ControllerId, 5, e));

        map["Rootcast Apprenticeship"] = new(
            TargetKind.None, string.Empty,
            (s, i, e) => YgraCompletionOptionRules.StartRootcastApprenticeship(s, i.ControllerId, 3, e));
    }

    public static bool StackHasSplitSecond(GameState state) =>
        state.Stack.Any(item => item.IsSpell
            && state.Cards.TryGetValue(item.SourceInstanceId, out var card)
            && (CardCharacteristicEvaluator.HasKeyword(state, card, "Split Second")
                || card.Definition.OracleText.Contains("Split second", StringComparison.OrdinalIgnoreCase)
                || card.Definition.Name.Equals("Legolas's Quick Reflexes", StringComparison.OrdinalIgnoreCase)));

    private static void ResolveDeadlyDispute(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
        ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
    }

    private static void ResolveTaintedStrike(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        target.UntilEndOfTurnPowerBonus += 1;
        target.UntilEndOfTurnKeywords.Add("Infect");
    }

    private static void ResolveLegolasQuickReflexes(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        if (target.IsTapped)
        {
            target.IsTapped = false;
            events.Add(new PermanentTappedEvent(target.InstanceId, false));
        }

        target.UntilEndOfTurnKeywords.Add("Reach");
        target.UntilEndOfTurnKeywords.Add("Hexproof");
        target.HasLegolasReflexesTriggerThisTurn = true;
    }

    private static void ResolveSawInHalf(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;

        var controllerId = target.ControllerId;
        var baseDef = target.Definition;
        var halfPower = Math.Max(0, (CardCharacteristicEvaluator.GetEffectivePower(state, target) + 1) / 2);
        var halfToughness = Math.Max(0, (CardCharacteristicEvaluator.GetEffectiveToughness(state, target) + 1) / 2);

        InteractionEffectHandlers.DestroyTarget(state, item, false, false, 0, events);
        if (target.CurrentZone == Zone.Battlefield) return;

        for (var copy = 0; copy < 2; copy++)
            CreateHalfCopyToken(state, controllerId, baseDef, halfPower, halfToughness, events);
    }

    internal static CardInstance CreateTokenCopy(
        GameState state, int controllerId, CardDefinition originalDef, List<GameEvent> events)
    {
        var power = int.TryParse(originalDef.BasePower, out var p) ? p : 0;
        var toughness = int.TryParse(originalDef.BaseToughness, out var t) ? t : 0;
        var tokenDef = originalDef with
        {
            OracleId = $"tok-copy-{originalDef.OracleId}",
            ScryfallId = originalDef.ScryfallId
        };
        var instance = state.CreateCardInstance(tokenDef, controllerId, Zone.Battlefield, isToken: true);
        instance.HasSummoningSickness = CardFaceHelper.IsCreature(instance) && !CardCharacteristicEvaluator.HasKeyword(state, instance, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(instance.InstanceId, instance.Definition.Name, controllerId, false));
        _ = power;
        _ = toughness;
        return instance;
    }

    private static void CreateHalfCopyToken(
        GameState state, int controllerId, CardDefinition originalDef, int halfPower, int halfToughness, List<GameEvent> events)
    {
        var tokenDef = originalDef with
        {
            OracleId = $"tok-half-{originalDef.OracleId}",
            BasePower = halfPower.ToString(),
            BaseToughness = halfToughness.ToString()
        };
        var instance = state.CreateCardInstance(tokenDef, controllerId, Zone.Battlefield, isToken: true);
        instance.HasSummoningSickness = !CardCharacteristicEvaluator.HasKeyword(state, instance, "Haste");
        events.Add(new PermanentEnteredBattlefieldEvent(instance.InstanceId, instance.Definition.Name, controllerId, false));
    }

    private static void ResolveSecondHarvest(GameState state, StackItem item, List<GameEvent> events)
    {
        var snapshot = state.Battlefield
            .Select(state.GetCard)
            .Where(c => c.ControllerId == item.ControllerId && c.IsToken)
            .ToArray();
        foreach (var token in snapshot)
        {
            var p = int.TryParse(token.Definition.BasePower, out var pv) ? pv : 0;
            var t = int.TryParse(token.Definition.BaseToughness, out var tv) ? tv : 0;
            ResourceEffectHandlers.CreateToken(
                state, item.ControllerId, token.Definition.Name, p, t, events,
                token.Definition.TypeLine, token.Definition.Keywords.ToArray(), token.Definition.ColorIdentity.ToArray());
        }
    }

    private static void ResolveSupperForSpiders(GameState state, StackItem item, List<GameEvent> events)
    {
        var targets = state.Players
            .Where(p => p.PlayerId != item.ControllerId)
            .SelectMany(p => p.Graveyard.ToArray())
            .Select(state.GetCard)
            .Where(c => c.DiedFromBattlefieldThisTurn && CardTypeHelper.IsCreature(c.Definition))
            .ToArray();

        foreach (var card in targets)
        {
            if (!PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(
                    state, card.InstanceId, item.ControllerId, entersTapped: false, events))
                continue;
            card.IsSupperForSpidersFoodOnly = true;
            card.HasSummoningSickness = false;
        }
    }
}
