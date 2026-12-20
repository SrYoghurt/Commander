using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores genéricos basados en palabras clave (Prowess, Exalted, Ward) sin acoplarse a nombres de carta.
/// </summary>
public static partial class KeywordTriggerRegistry
{
    public const string ProwessKey = "keyword_prowess";
    public const string ExaltedKey = "keyword_exalted";
    public const string WardKey = "keyword_ward";

    private static readonly TriggerDefinition ProwessTrigger = new(
        ProwessKey, TriggerKind.SpellCast, "Prowess: +1/+1 hasta fin de turno",
        (s, self, ev) => ev is SpellPutOnStackEvent sp
            && sp.ControllerId == self.ControllerId
            && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
        (s, i, _) =>
        {
            if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
            c.UntilEndOfTurnPowerBonus += 1;
            c.UntilEndOfTurnToughnessBonus += 1;
        });

    private static readonly TriggerDefinition ExaltedTrigger = new(
        ExaltedKey, TriggerKind.Attacks, "Exalted: atacante solitario +1/+1",
        (s, self, ev) => ev is AttackersDeclaredEvent { AttackerToDefenderMap.Count: 1 } ad
            && s.GetCard(ad.AttackerToDefenderMap.Keys.First()).ControllerId == self.ControllerId,
        (s, i, _) =>
        {
            if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var atk) || atk.CurrentZone != Zone.Battlefield) return;
            atk.UntilEndOfTurnPowerBonus += 1;
            atk.UntilEndOfTurnToughnessBonus += 1;
        });

    private static readonly TriggerDefinition WardTrigger = new(
        WardKey, TriggerKind.Targeted, "Ward: pagar coste o contrarrestar",
        (s, self, ev) => ev switch
        {
            SpellPutOnStackEvent sp => sp.ControllerId != self.ControllerId && sp.TargetIds.Contains(self.InstanceId)
                && !(CardCharacteristicEvaluator.IsCreature(s, self) && StaticPermissionRules.ControlsNowhereToRun(s, sp.ControllerId)),
            AbilityActivatedEvent ab => ab.ControllerId != self.ControllerId && ab.TargetIds.Contains(self.InstanceId)
                && !(CardCharacteristicEvaluator.IsCreature(s, self) && StaticPermissionRules.ControlsNowhereToRun(s, ab.ControllerId)),
            _ => false
        },
        ResolveWard);

    [GeneratedRegex(@"Ward[—\-]\s*Pay\s+(\d+)\s+life", RegexOptions.IgnoreCase)]
    private static partial Regex WardLifeRegex();

    [GeneratedRegex(@"Ward\s*\{(\d+)\}", RegexOptions.IgnoreCase)]
    private static partial Regex WardManaRegex();

    public static IEnumerable<TriggerDefinition> GetTriggersFor(GameState state, CardInstance source)
    {
        if (source.CurrentZone != Zone.Battlefield) yield break;
        if (CardCharacteristicEvaluator.HasKeyword(state, source, "Prowess")) yield return ProwessTrigger;
        if (CardCharacteristicEvaluator.HasKeyword(state, source, "Exalted")) yield return ExaltedTrigger;
        if (CardCharacteristicEvaluator.HasKeyword(state, source, "Ward")) yield return WardTrigger;
    }

    public static TriggerDefinition? FindByKey(string key) => key switch
    {
        ProwessKey => ProwessTrigger,
        ExaltedKey => ExaltedTrigger,
        WardKey => WardTrigger,
        _ => null
    };

    private static void ResolveWard(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || item.TriggeredPlayerId is not int casterId) return;
        var targetStackItem = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetStackItem is null) return;

        var oracle = state.Cards.TryGetValue(item.SourceInstanceId, out var src) ? src.Definition.OracleText : string.Empty;
        var caster = state.GetPlayer(casterId);

        if (oracle.Contains("Ward", StringComparison.OrdinalIgnoreCase)
            && oracle.Contains("Sacrifice a Food", StringComparison.OrdinalIgnoreCase))
        {
            var foodIds = state.Battlefield.Where(id =>
            {
                var permanent = state.GetCard(id);
                return permanent.ControllerId == casterId
                    && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, permanent)
                        .Any(subtype => subtype.Equals("Food", StringComparison.OrdinalIgnoreCase));
            }).ToArray();
            CardChoiceManager.Queue(
                state, casterId, CardFaceHelper.GetName(src!), "Elige un Food para pagar Ward (o ninguno para que se contrarreste el hechizo)",
                Zone.Battlefield, CardChoiceScope.Own,
                new CardChoiceFilter(IncludeCardIds: foodIds, OnlyIncludedIds: true), CardChoiceOperation.Sacrifice,
                0, 1, events,
                CardChoiceContinuations.CounterWardUnlessFoodSacrificedFor(casterId, item.TargetIds[0], item.SourceInstanceId, item.ControllerId));
            return;
        }

        var lifeMatch = WardLifeRegex().Match(oracle);
        if (lifeMatch.Success && int.TryParse(lifeMatch.Groups[1].Value, out var lifeCost))
        {
            if (caster.Life >= lifeCost) { ResourceEffectHandlers.AdjustLife(caster, -lifeCost, events); return; }
            InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
            return;
        }

        var manaMatch = WardManaRegex().Match(oracle);
        if (manaMatch.Success && int.TryParse(manaMatch.Groups[1].Value, out var genericCost))
        {
            if (ManaPaymentSolver.TryPay(caster.ManaPool, new ManaCost { Generic = genericCost })) return;
            InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        }
    }
}
