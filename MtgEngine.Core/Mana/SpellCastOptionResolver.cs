using System.Text.RegularExpressions;
using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Mana;

/// <summary>
/// Resuelve declarativamente costes alternativos y adicionales unificados (Kicker, Multikicker,
/// Overload, Flashback, Spectacle y Spree) a partir del texto Oracle y la definición modal (CQS puro).
/// </summary>
public static partial class SpellCastOptionResolver
{
    [GeneratedRegex(@"\bMultikicker\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex MultikickerRegex();

    [GeneratedRegex(@"(?<!Multi)\bKicker\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex KickerRegex();

    [GeneratedRegex(@"\bOverload\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex OverloadRegex();

    [GeneratedRegex(@"\bFlashback\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex FlashbackRegex();

    [GeneratedRegex(@"\bSpectacle\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex SpectacleRegex();

    public static bool TryGetFlashbackCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(FlashbackRegex(), def.OracleText, out cost);

    public static bool TryGetOverloadCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(OverloadRegex(), def.OracleText, out cost);

    public static bool TryGetSpectacleCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(SpectacleRegex(), def.OracleText, out cost);

    public static bool TryGetKickerCost(CardDefinition def, out ManaCost cost, out bool isMultikicker)
    {
        if (TryParseOptionCost(MultikickerRegex(), def.OracleText, out cost)) { isMultikicker = true; return true; }
        isMultikicker = false;
        return TryParseOptionCost(KickerRegex(), def.OracleText, out cost);
    }

    public static string? ValidateCastOption(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        if (action.CastOption == CastOptionKind.Normal && card.CurrentZone == Zone.Graveyard)
            return "Desde el cementerio debes lanzar el hechizo usando Flashback.";

        return action.CastOption switch
        {
            CastOptionKind.Normal => action.KickerCount == 0 ? null : "Solo puedes pagar Kicker seleccionando CastOptionKind.Kicker.",
            CastOptionKind.Kicker => ValidateKicker(card.Definition, action.KickerCount),
            CastOptionKind.Overload => TryGetOverloadCost(card.Definition, out _) ? null : $"{card.Definition.Name} no tiene Overload.",
            CastOptionKind.Flashback => ValidateFlashback(card),
            CastOptionKind.Spectacle => ValidateSpectacle(state, player.PlayerId, card.Definition),
            CastOptionKind.Spree => card.Definition.OracleText.Contains("Spree", StringComparison.OrdinalIgnoreCase)
                ? null : $"{card.Definition.Name} no tiene Spree.",
            _ => "Opción de lanzamiento no reconocida."
        };
    }

    public static ManaCost ResolveEffectiveCost(
        CardInstance card,
        SpellEffectDefinition? spellDef,
        CastOptionKind option,
        int kickerCount,
        IReadOnlyList<int>? selectedModes)
    {
        var baseCost = ManaCostParser.Parse(card.Definition.ManaCost);
        if (option == CastOptionKind.Overload && TryGetOverloadCost(card.Definition, out var overloadCost))
            return overloadCost;
        if (option == CastOptionKind.Flashback && TryGetFlashbackCost(card.Definition, out var fbCost))
            return fbCost;
        if (option == CastOptionKind.Spectacle && TryGetSpectacleCost(card.Definition, out var specCost))
            return specCost;

        var total = baseCost;
        if (option == CastOptionKind.Kicker && kickerCount > 0 && TryGetKickerCost(card.Definition, out var kickCost, out _))
        {
            for (var i = 0; i < kickerCount; i++) total = Add(total, kickCost);
        }

        if (spellDef?.Modes is { Count: > 0 } modes && selectedModes is { Count: > 0 })
        {
            foreach (var idx in selectedModes)
            {
                if (idx >= 0 && idx < modes.Count && !string.IsNullOrWhiteSpace(modes[idx].AdditionalManaCost))
                    total = Add(total, ManaCostParser.Parse(modes[idx].AdditionalManaCost));
            }
        }

        return total;
    }

    public static ManaCost Add(ManaCost a, ManaCost b) => new()
    {
        Generic = a.Generic + b.Generic,
        White = a.White + b.White,
        Blue = a.Blue + b.Blue,
        Black = a.Black + b.Black,
        Red = a.Red + b.Red,
        Green = a.Green + b.Green,
        Colorless = a.Colorless + b.Colorless,
        XCount = a.XCount + b.XCount,
        HybridRequirements = [.. a.HybridRequirements, .. b.HybridRequirements],
        PhyrexianRequirements = [.. a.PhyrexianRequirements, .. b.PhyrexianRequirements]
    };

    private static string? ValidateKicker(CardDefinition def, int kickerCount)
    {
        if (!TryGetKickerCost(def, out _, out var isMulti)) return $"{def.Name} no tiene Kicker ni Multikicker.";
        if (kickerCount <= 0) return "Debes indicar KickerCount >= 1 al lanzar con Kicker.";
        return !isMulti && kickerCount > 1 ? $"{def.Name} solo puede patearse una vez." : null;
    }

    private static string? ValidateFlashback(CardInstance card)
    {
        if (card.CurrentZone != Zone.Graveyard) return "Flashback solo puede usarse desde el cementerio.";
        return TryGetFlashbackCost(card.Definition, out _) ? null : $"{card.Definition.Name} no tiene Flashback.";
    }

    private static string? ValidateSpectacle(GameState state, int casterId, CardDefinition def)
    {
        if (!TryGetSpectacleCost(def, out _)) return $"{def.Name} no tiene Spectacle.";
        return StaticPermissionRules.GetOpponentsLifeLostThisTurn(state, casterId) > 0
            ? null
            : "Spectacle requiere que un oponente haya perdido vida este turno.";
    }

    private static bool TryParseOptionCost(Regex regex, string oracleText, out ManaCost cost)
    {
        cost = ManaCost.Zero;
        if (string.IsNullOrWhiteSpace(oracleText)) return false;
        var match = regex.Match(oracleText);
        if (!match.Success) return false;
        cost = ManaCostParser.Parse(match.Groups[1].Value);
        return true;
    }
}
