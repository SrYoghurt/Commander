using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Soporte declarativo para Vehículos y habilidad Crew N (CR 702.122) usando CardChoiceManager y Capa 4.
/// </summary>
public static partial class VehicleCrewRules
{
    [GeneratedRegex(@"\bCrew\s+(\d+)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CrewRegex();

    public static bool IsVehicle(CardDefinition definition) =>
        definition.Subtypes.Any(st => st.Equals("Vehicle", StringComparison.OrdinalIgnoreCase));

    public static bool TryGetCrewValue(CardDefinition definition, out int crewValue)
    {
        crewValue = 0;
        if (!IsVehicle(definition)) return false;

        foreach (var kw in definition.Keywords)
        {
            var km = CrewRegex().Match(kw);
            if (km.Success && int.TryParse(km.Groups[1].Value, out crewValue) && crewValue > 0) return true;
        }

        var om = CrewRegex().Match(definition.OracleText);
        return om.Success && int.TryParse(om.Groups[1].Value, out crewValue) && crewValue > 0;
    }

    public static bool TryGetCrewAbility(CardDefinition definition, int abilityIndex, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        if (!TryGetCrewValue(definition, out var crewValue)) return false;

        ability = new ActivatedAbilityDefinition(
            abilityIndex,
            $"Crew {crewValue}: Girar criaturas con fuerza total >= {crewValue} para animar hasta fin de turno",
            ExtraValidator: (s, vehicle) => HasEnoughCrewPower(s, vehicle.ControllerId, vehicle.InstanceId, crewValue)
                ? null
                : $"Requiere criaturas enderezadas con fuerza total >= {crewValue} para Crew {crewValue}.",
            Resolve: (s, item, _, e) => QueueCrewChoice(s, item, crewValue, e));
        return true;
    }

    public static void ApplyCrewSelection(
        GameState state, int vehicleId, int requiredPower, IReadOnlyList<int> chosenCreatureIds, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(vehicleId, out var vehicle) || vehicle.CurrentZone != Zone.Battlefield) return;
        var totalPower = 0;
        var toTap = new List<CardInstance>();

        foreach (var id in chosenCreatureIds)
        {
            if (!state.Cards.TryGetValue(id, out var c) || c.CurrentZone != Zone.Battlefield || c.IsTapped) continue;
            totalPower += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, c));
            toTap.Add(c);
        }

        if (totalPower < requiredPower) return;

        foreach (var c in toTap)
        {
            c.IsTapped = true;
            events.Add(new PermanentTappedEvent(c.InstanceId, true));
        }

        var pow = int.TryParse(CardFaceHelper.GetBasePower(vehicle), out var p) ? p : 0;
        var tgh = int.TryParse(CardFaceHelper.GetBaseToughness(vehicle), out var t) ? t : 0;
        vehicle.AnimationEffect = new PermanentAnimationEffect(pow, tgh, [], [], ExpiresAtEndOfTurn: true);
    }

    private static bool HasEnoughCrewPower(GameState state, int controllerId, int vehicleId, int requiredPower)
    {
        var total = 0;
        foreach (var id in state.Battlefield)
        {
            if (id == vehicleId) continue;
            var c = state.GetCard(id);
            if (c.ControllerId != controllerId || c.IsTapped || !CardCharacteristicEvaluator.IsCreature(state, c)) continue;
            total += Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, c));
            if (total >= requiredPower) return true;
        }
        return false;
    }

    private static void QueueCrewChoice(GameState state, StackItem item, int crewValue, List<GameEvent> events) =>
        CardChoiceManager.Queue(
            state, item.ControllerId, state.GetCard(item.SourceInstanceId).Definition.Name,
            $"Crew {crewValue}: elige criaturas enderezadas con fuerza total >= {crewValue} para girar",
            Zone.Battlefield, CardChoiceScope.Own,
            new CardChoiceFilter(Types: ["Creature"], ExcludeCardIds: [item.SourceInstanceId], OnlyUntapped: true),
            CardChoiceOperation.SelectOnly, 1, int.MaxValue, events,
            CardChoiceContinuations.CrewVehicleFor(item.ControllerId, item.SourceInstanceId, crewValue));
}
