using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Disparadores de encantamientos y efectos diferidos del mazo Bello (P-21):
/// Overlord of the Boilerbilges, Sight of the Scalelords, Thickest in the Thicket,
/// Glorious Sunrise, Sylvan Library y Kindred Charge.
/// </summary>
internal static class BelloEnchantmentTriggerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        // P-21: Overlord of the Boilerbilges — ETB/ataque: 4 de daño a cualquier objetivo; End Step: -1 contador Time.
        map["Overlord of the Boilerbilges"] =
        [
            new TriggerDefinition("overlord_boilerbilges_etb", TriggerKind.EntersBattlefield, "ETB: 4 daño a cualquier objetivo",
                IsSelfEtb, ResolveOverlordDamage),
            new TriggerDefinition("overlord_boilerbilges_attack", TriggerKind.Attacks, "Ataque: 4 daño a cualquier objetivo",
                IsSelfAttack, ResolveOverlordDamage),
            new TriggerDefinition("overlord_boilerbilges_impending_endstep", TriggerKind.EndStep, "End Step: Quitar 1 contador Time",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && self.Counters.GetValueOrDefault(CounterType.Time, 0) > 0,
                ResolveRemoveTimeCounter)
        ];

        // P-21: Sight of the Scalelords — inicio de combate en tu turno: criaturas con resistencia >= 4 obtienen +2/+2 y Vigilance.
        map["Sight of the Scalelords"] =
        [
            new TriggerDefinition("sight_of_the_scalelords_combat", TriggerKind.BeginningOfCombat, "Inicio de combate: +2/+2 y Vigilance a resistencia >= 4",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.BeginningOfCombat }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveSightOfTheScalelords)
        ];

        // P-21: Thickest in the Thicket — ETB dobla fuerza en contadores +1/+1; End Step roba 2 si controlas la mayor fuerza.
        map["Thickest in the Thicket"] =
        [
            new TriggerDefinition("thickest_thicket_etb", TriggerKind.EntersBattlefield, "ETB: Poner X contadores +1/+1 (X = fuerza)",
                IsSelfEtb, (s, i, e) => TargetChoiceManager.Queue(
                    s, i.ControllerId, i.SourceInstanceId, "Thickest in the Thicket",
                    "Elige una criatura objetivo para poner contadores +1/+1 iguales a su fuerza",
                    TargetKind.Creature, TargetChoiceEffectKind.DoublePowerAsCounters, 0, isOptional: false, e)),
            new TriggerDefinition("thickest_thicket_endstep", TriggerKind.EndStep, "End Step: Robar 2 si controlas la criatura de mayor fuerza",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                ResolveThickestEndStep)
        ];

        // P-21: Glorious Sunrise — inicio de combate en tu turno: elige 1 de 4 modos.
        map["Glorious Sunrise"] =
        [
            new TriggerDefinition("glorious_sunrise_combat", TriggerKind.BeginningOfCombat, "Inicio de combate: Elegir 1 de 4 modos",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.BeginningOfCombat }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Glorious Sunrise", "Glorious Sunrise — elige un modo:",
                    [
                        "Tus criaturas ganan +1/+1 y Trample hasta fin de turno",
                        "Tierra objetivo gana \"{T}: Add {G}{G}{G}\" hasta fin de turno",
                        "Robar 1 carta si controlas criatura con fuerza >= 3",
                        "Ganar 3 vidas"
                    ],
                    new OptionChoiceContinuation(BelloOptionChoiceRules.GloriousSunrise, i.ControllerId, [i.SourceInstanceId]), e))
        ];

        // P-21: Sylvan Library — inicio del paso de robo: opción de robar 2 adicionales y devolver o pagar 4 vidas por cada una.
        map["Sylvan Library"] =
        [
            new TriggerDefinition("sylvan_library_draw", TriggerKind.DrawStep, "Paso de robo: Opción de robar 2 adicionales",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.Draw }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
                (s, i, e) => OptionChoiceManager.Queue(
                    s, i.ControllerId, "Sylvan Library", "¿Robar 2 cartas adicionales con Sylvan Library?",
                    ["Robar 2 cartas adicionales", "No robar"],
                    new OptionChoiceContinuation(BelloOptionChoiceRules.SylvanLibraryDraw, i.ControllerId, [i.SourceInstanceId]), e))
        ];

        // P-21: Kindred Charge — disparador diferido de fin de turno para exiliar las fichas creadas.
        map["Kindred Charge"] =
        [
            new TriggerDefinition("kindred_charge_exile_tokens", TriggerKind.EndStep, "End Step: Exiliar fichas de Kindred Charge",
                MatchesKindredChargeDelayed, ResolveKindredChargeExile,
                GetTriggeredPlayerId: (_, source, _) => source.ControllerId,
                GetTargetIds: GetKindredChargeTokens)
        ];
    }

    private static bool IsSelfEtb(GameState _, CardInstance self, GameEvent ev) =>
        ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId;

    private static bool IsSelfAttack(GameState _, CardInstance self, GameEvent ev) =>
        ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId);

    private static void ResolveOverlordDamage(GameState state, StackItem item, List<GameEvent> events) =>
        TargetChoiceManager.Queue(
            state, item.ControllerId, item.SourceInstanceId, "Overlord of the Boilerbilges",
            "Elige cualquier objetivo para hacerle 4 de daño",
            TargetKind.CreatureOrPlayer, TargetChoiceEffectKind.DealDamage, 4, isOptional: false, events);

    private static void ResolveRemoveTimeCounter(GameState state, StackItem item, List<GameEvent> _)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var card) || card.CurrentZone != Zone.Battlefield) return;
        var current = card.Counters.GetValueOrDefault(CounterType.Time, 0);
        if (current <= 1) card.Counters.Remove(CounterType.Time);
        else card.Counters[CounterType.Time] = current - 1;
    }

    private static void ResolveSightOfTheScalelords(GameState state, StackItem item, List<GameEvent> _)
    {
        foreach (var id in state.Battlefield)
        {
            var card = state.GetCard(id);
            if (card.ControllerId != item.ControllerId || !CardCharacteristicEvaluator.IsCreature(state, card)) continue;
            if (CardCharacteristicEvaluator.GetEffectiveToughness(state, card) < 4) continue;
            card.UntilEndOfTurnPowerBonus += 2;
            card.UntilEndOfTurnToughnessBonus += 2;
            card.UntilEndOfTurnKeywords.Add("Vigilance");
        }
    }

    private static void ResolveThickestEndStep(GameState state, StackItem item, List<GameEvent> events)
    {
        var creatures = state.Battlefield
            .Select(state.GetCard)
            .Where(card => CardCharacteristicEvaluator.IsCreature(state, card))
            .Select(card => (card.ControllerId, Power: CardCharacteristicEvaluator.GetEffectivePower(state, card)))
            .ToArray();
        if (creatures.Length == 0) return;

        var maxPower = creatures.Max(entry => entry.Power);
        if (creatures.Any(entry => entry.ControllerId == item.ControllerId && entry.Power == maxPower))
            ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
    }

    private static bool MatchesKindredChargeDelayed(GameState state, CardInstance source, GameEvent ev) =>
        ev is PhaseChangedEvent { Step: TurnStep.EndStep }
        && state.Players[state.ActivePlayerIndex].PlayerId == source.ControllerId
        && GetKindredChargeTokens(state, source, ev).Count > 0;

    private static IReadOnlyList<int> GetKindredChargeTokens(GameState state, CardInstance source, GameEvent _) =>
        state.PendingDelayedEffects
            .Where(e => e.TriggerKey == "kindred_charge_exile_tokens" && e.SourceInstanceId == source.InstanceId)
            .SelectMany(e => e.CardInstanceIds)
            .Where(id => state.Cards.TryGetValue(id, out var card) && card.CurrentZone == Zone.Battlefield)
            .Distinct()
            .ToArray();

    private static void ResolveKindredChargeExile(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var tokenId in item.TargetIds)
        {
            if (!state.Cards.TryGetValue(tokenId, out var token) || token.CurrentZone != Zone.Battlefield) continue;
            state.MoveCardZone(tokenId, Zone.Exile);
            events.Add(new ZoneChangedEvent(tokenId, Zone.Battlefield, Zone.Exile));
        }
    }
}
