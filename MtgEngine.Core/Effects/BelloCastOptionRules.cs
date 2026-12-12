using System.Text.RegularExpressions;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Soporte declarativo para Offspring, Prototype, Impending y escudos de Regeneración (P-21).
/// </summary>
public static partial class BelloCastOptionRules
{
    [GeneratedRegex(@"\bOffspring\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex OffspringRegex();

    [GeneratedRegex(@"\bPrototype\s+((?:\{[^}]+\})+)\s*[—\-–]\s*(\d+)\s*/\s*(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PrototypeRegex();

    [GeneratedRegex(@"\bImpending\s+(\d+)\s*[—\-–]\s*((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex ImpendingRegex();

    public static bool TryGetOffspringCost(CardDefinition def, out ManaCost cost) =>
        TryGetOffspringInfo(def, out cost, out _);

    public static bool TryGetOffspringInfo(CardDefinition def, out ManaCost cost, out string costText)
    {
        cost = ManaCost.Zero;
        costText = string.Empty;
        if (string.IsNullOrWhiteSpace(def.OracleText)) return false;
        var match = OffspringRegex().Match(def.OracleText);
        if (!match.Success) return false;
        costText = match.Groups[1].Value;
        cost = ManaCostParser.Parse(costText);
        return true;
    }

    public static bool TryGetPrototypeInfo(
        CardDefinition def, out ManaCost cost, out int power, out int toughness, out string costText)
    {
        cost = ManaCost.Zero;
        power = 0;
        toughness = 0;
        costText = string.Empty;
        if (string.IsNullOrWhiteSpace(def.OracleText)) return false;
        var match = PrototypeRegex().Match(def.OracleText);
        if (!match.Success) return false;
        costText = match.Groups[1].Value;
        cost = ManaCostParser.Parse(costText);
        power = int.Parse(match.Groups[2].Value);
        toughness = int.Parse(match.Groups[3].Value);
        return true;
    }

    public static bool TryGetImpendingInfo(CardDefinition def, out int timeCounters, out ManaCost cost) =>
        TryGetImpendingInfo(def, out timeCounters, out cost, out _);

    public static bool TryGetImpendingInfo(CardDefinition def, out int timeCounters, out ManaCost cost, out string costText)
    {
        timeCounters = 0;
        cost = ManaCost.Zero;
        costText = string.Empty;
        if (string.IsNullOrWhiteSpace(def.OracleText)) return false;
        var match = ImpendingRegex().Match(def.OracleText);
        if (!match.Success) return false;
        timeCounters = int.Parse(match.Groups[1].Value);
        costText = match.Groups[2].Value;
        cost = ManaCostParser.Parse(costText);
        return true;
    }

    public static string? ValidateOption(CardDefinition def, CastOptionKind option) => option switch
    {
        CastOptionKind.Offspring => TryGetOffspringCost(def, out _) ? null : $"{def.Name} no tiene Offspring.",
        CastOptionKind.Prototype => TryGetPrototypeInfo(def, out _, out _, out _, out _) ? null : $"{def.Name} no tiene Prototype.",
        CastOptionKind.Impending => TryGetImpendingInfo(def, out _, out _) ? null : $"{def.Name} no tiene Impending.",
        _ => null
    };

    public static bool TryResolveEffectiveCost(CardDefinition def, CastOptionKind option, ManaCost baseCost, out ManaCost effective)
    {
        effective = baseCost;
        if (option == CastOptionKind.Offspring && TryGetOffspringCost(def, out var offspringCost))
        {
            effective = SpellCastOptionResolver.Add(baseCost, offspringCost);
            return true;
        }

        if (option == CastOptionKind.Prototype && TryGetPrototypeInfo(def, out var protoCost, out _, out _, out _))
        {
            effective = protoCost;
            return true;
        }

        if (option == CastOptionKind.Impending && TryGetImpendingInfo(def, out _, out var impCost))
        {
            effective = impCost;
            return true;
        }

        return false;
    }

    public static void ApplyOnSpellEnterBattlefield(CardInstance card, CastOptionKind castOption)
    {
        card.WasCastFromStack = true;
        card.EnteredWithOffspring = castOption == CastOptionKind.Offspring;
        card.IsPrototyped = castOption == CastOptionKind.Prototype;

        if (castOption == CastOptionKind.Prototype
            && TryGetPrototypeInfo(card.BaseDefinition, out var protoCost, out var pow, out var tgh, out var costText))
        {
            card.CopiedDefinition = card.BaseDefinition with
            {
                ManaCost = costText,
                ManaValue = protoCost.ManaValue,
                Colors = ExtractManaColors(protoCost),
                BasePower = pow.ToString(),
                BaseToughness = tgh.ToString()
            };
        }

        if (castOption == CastOptionKind.Impending && TryGetImpendingInfo(card.BaseDefinition, out var timeCount, out _))
        {
            card.Counters[CounterType.Time] = timeCount;
        }
    }

    public static bool TryConsumeRegenerationShield(GameState state, CardInstance card, List<GameEvent> events)
    {
        if (card.RegenerationShields <= 0) return false;
        card.RegenerationShields--;
        card.DamageMarked = 0;
        card.HasDeathtouchDamage = false;
        if (!card.IsTapped)
        {
            card.IsTapped = true;
            events.Add(new PermanentTappedEvent(card.InstanceId, true));
        }

        state.Combat.AttackerToDefender.Remove(card.InstanceId);
        state.Combat.AttackerToPlaneswalker.Remove(card.InstanceId);
        state.Combat.BlockerToAttacker.Remove(card.InstanceId);
        foreach (var blockerId in state.Combat.BlockerToAttacker
                     .Where(kvp => kvp.Value == card.InstanceId).Select(kvp => kvp.Key).ToArray())
            state.Combat.BlockerToAttacker.Remove(blockerId);
        return true;
    }

    private static IReadOnlyList<string> ExtractManaColors(ManaCost cost)
    {
        var colors = new List<string>();
        if (cost.White > 0) colors.Add("W");
        if (cost.Blue > 0) colors.Add("U");
        if (cost.Black > 0) colors.Add("B");
        if (cost.Red > 0) colors.Add("R");
        if (cost.Green > 0) colors.Add("G");
        return colors;
    }
}
