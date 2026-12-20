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

    [GeneratedRegex(@"\bHarmonize\s+((?:\{[^}]+\})+)", RegexOptions.IgnoreCase)]
    private static partial Regex HarmonizeRegex();

    public static bool TryGetFlashbackCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(FlashbackRegex(), def.OracleText, out cost);

    public static bool TryGetHarmonizeCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(HarmonizeRegex(), def.OracleText, out cost);

    public static bool TryGetOverloadCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(OverloadRegex(), def.OracleText, out cost);

    public static bool TryGetSpectacleCost(CardDefinition def, out ManaCost cost) =>
        TryParseOptionCost(SpectacleRegex(), def.OracleText, out cost);

    public static bool TryGetKickerCost(CardDefinition def, out ManaCost cost, out bool isMultikicker) =>
        TryGetKickerInfo(def, out cost, out _, out isMultikicker);

    public static bool TryGetKickerInfo(CardDefinition def, out ManaCost cost, out string costText, out bool isMultikicker)
    {
        if (TryParseOptionCost(MultikickerRegex(), def.OracleText, out cost, out costText)) { isMultikicker = true; return true; }
        isMultikicker = false;
        return TryParseOptionCost(KickerRegex(), def.OracleText, out cost, out costText);
    }

    public static string? ValidateCastOption(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        var hasRegisteredMultipleCardCost = SpellEffectRegistry.GetDefinition(card.Definition.Name)?.AdditionalCost
            is SpellAdditionalCostKind.ExileRedCards or SpellAdditionalCostKind.ExileSixFromGraveyard or SpellAdditionalCostKind.Delve;
        if (action.CastOption != CastOptionKind.Escape && action.AdditionalCostCardIds is { Count: > 0 }
            && !hasRegisteredMultipleCardCost)
            return "Solo puedes exiliar varias cartas como coste adicional al escapar.";

        if (action.CastOption == CastOptionKind.Normal && card.CurrentZone == Zone.Graveyard)
            return "Desde el cementerio debes usar uno de los permisos de lanzamiento disponibles.";

        return action.CastOption switch
        {
            CastOptionKind.Normal => action.KickerCount != 0
                ? "Solo puedes pagar Kicker seleccionando CastOptionKind.Kicker."
                : action.GiftRecipientPlayerId is not null
                    ? "Solo puedes prometer un Gift seleccionando CastOptionKind.Gift."
                    : null,
            CastOptionKind.Kicker => ValidateKicker(card.Definition, action.KickerCount),
            CastOptionKind.Overload => TryGetOverloadCost(card.Definition, out _) ? null : $"{card.Definition.Name} no tiene Overload.",
            CastOptionKind.Flashback => ValidateFlashback(card),
            CastOptionKind.Escape => ValidateEscape(state, player, card, action),
            CastOptionKind.Retrace => ValidateRetrace(state, player, card, action),
            CastOptionKind.ExplorationBroodship => card.CurrentZone == Zone.Graveyard
                && StaticPermissionRules.CanCastWithExplorationBroodshipFromGraveyard(state, player, card)
                    ? null
                    : $"No tienes un permiso disponible de Exploration Broodship para lanzar {card.Definition.Name} desde el cementerio.",
            CastOptionKind.Spectacle => ValidateSpectacle(state, player.PlayerId, card.Definition),
            CastOptionKind.Alternative => SpellAlternativeCostRules.ValidateOption(state, player, card),
            CastOptionKind.Spree => card.Definition.OracleText.Contains("Spree", StringComparison.OrdinalIgnoreCase)
                ? null : $"{card.Definition.Name} no tiene Spree.",
            CastOptionKind.Gift => GiftRules.ValidateGiftCast(state, player.PlayerId, card.Definition, action),
            CastOptionKind.Adventure => SplitAndSpecialMechanicsRules.IsAdventureCard(card.Definition) ? null : $"{card.Definition.Name} no tiene cara Adventure.",
            CastOptionKind.RoomBackHalf => SplitAndSpecialMechanicsRules.IsRoomCard(card.Definition) ? null : $"{card.Definition.Name} no es una carta Room.",
            CastOptionKind.Harmonize => ValidateHarmonize(state, player, card, action),
            CastOptionKind.BackFace => ValidateBackFaceCast(card),
            CastOptionKind.Offspring or CastOptionKind.Prototype or CastOptionKind.Impending
                => BelloCastOptionRules.ValidateOption(card.Definition, action.CastOption),
            CastOptionKind.AsForetold => MultiverseLandRules.CanUseAsForetold(state, player, card)
                ? null : "No puedes lanzar este hechizo con As Foretold en este momento.",
            CastOptionKind.OneWithMultiverse => MultiverseLandRules.CanUseOneWithMultiverse(state, player, card)
                ? null : "No puedes lanzar este hechizo gratis con One with the Multiverse en este momento.",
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
        if (option is CastOptionKind.Adventure or CastOptionKind.RoomBackHalf or CastOptionKind.BackFace
            && card.Definition.BackFace is { } bf && !string.IsNullOrWhiteSpace(bf.ManaCost))
            return ManaCostParser.Parse(bf.ManaCost);
        if (option == CastOptionKind.Overload && TryGetOverloadCost(card.Definition, out var overloadCost))
            return overloadCost;
        if (option == CastOptionKind.Flashback)
            return TryGetFlashbackCost(card.Definition, out var fbCost) ? fbCost : baseCost;
        if (option == CastOptionKind.Harmonize && TryGetHarmonizeCost(card.Definition, out var harmCost))
            return harmCost;
        if (option == CastOptionKind.Spectacle && TryGetSpectacleCost(card.Definition, out var specCost))
            return specCost;
        if (option == CastOptionKind.Alternative && spellDef?.AlternativeCost is { } alternativeCost)
            return ManaCostParser.Parse(alternativeCost.ManaCost);
        if (option is CastOptionKind.AsForetold or CastOptionKind.OneWithMultiverse)
            return ManaCost.Zero;
        if (BelloCastOptionRules.TryResolveEffectiveCost(card.Definition, option, baseCost, out var belloCost))
            return belloCost;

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
        return card.GrantedFlashbackUntilEndOfTurn || TryGetFlashbackCost(card.Definition, out _)
            ? null : $"{card.Definition.Name} no tiene Flashback.";
    }

    private static string? ValidateHarmonize(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        if (card.CurrentZone != Zone.Graveyard) return "Harmonize solo puede usarse desde el cementerio.";
        if (!TryGetHarmonizeCost(card.Definition, out _)) return $"{card.Definition.Name} no tiene Harmonize.";
        if (action.AdditionalCostCardId is not int creatureId) return null;
        return state.Cards.TryGetValue(creatureId, out var creature)
            && creature.CurrentZone == Zone.Battlefield
            && creature.ControllerId == player.PlayerId
            && !creature.IsTapped
            && CardCharacteristicEvaluator.IsCreature(state, creature)
                ? null : "Harmonize solo puede girar una criatura enderezada que controles.";
    }

    private static string? ValidateBackFaceCast(CardInstance card)
    {
        if (card.Definition.BackFace is not { } bf) return $"{card.Definition.Name} no tiene cara trasera lanzable.";
        return bf.Types.Any(t => t.Equals("Land", StringComparison.OrdinalIgnoreCase))
            ? "La cara trasera es una tierra y debe jugarse con PlayLandAction."
            : null;
    }

    private static string? ValidateEscape(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        if (card.CurrentZone != Zone.Graveyard) return "Escape solo puede usarse desde el cementerio.";
        if (!StaticPermissionRules.CanCastWithEscapeFromGraveyard(state, player, card))
            return $"No tienes un efecto que permita escapar {card.Definition.Name} del cementerio.";
        if (action.AdditionalCostCardId is not null) return "Escape requiere seleccionar tres cartas para exiliar, no una carta individual.";
        if (action.AdditionalCostCardIds is not { Count: 3 } ids || ids.Distinct().Count() != 3)
            return "Escape requiere exiliar exactamente tres otras cartas de tu cementerio.";

        foreach (var id in ids)
        {
            if (id == card.InstanceId || !state.Cards.TryGetValue(id, out var costCard)
                || costCard.OwnerId != player.PlayerId || costCard.CurrentZone != Zone.Graveyard)
                return "Las cartas exiliadas para Escape deben ser otras cartas de tu cementerio.";
        }

        return null;
    }

    private static string? ValidateRetrace(GameState state, PlayerState player, CardInstance card, CastSpellAction action)
    {
        if (card.CurrentZone != Zone.Graveyard) return "Retrace solo puede usarse desde el cementerio.";
        if (!StaticPermissionRules.CanCastWithRetraceFromGraveyard(state, player, card))
            return $"No tienes un efecto que permita lanzar {card.Definition.Name} con Retrace.";
        if (action.AdditionalCostCardIds is { Count: > 0 }) return "Retrace solo requiere descartar una tierra.";
        if (action.AdditionalCostCardId is not int id || !state.Cards.TryGetValue(id, out var land)
            || land.OwnerId != player.PlayerId || land.CurrentZone != Zone.Hand || !CardTypeHelper.IsLand(land.Definition))
            return "Retrace requiere descartar una tierra de tu mano.";
        return null;
    }

    private static string? ValidateSpectacle(GameState state, int casterId, CardDefinition def)
    {
        if (!TryGetSpectacleCost(def, out _)) return $"{def.Name} no tiene Spectacle.";
        return StaticPermissionRules.GetOpponentsLifeLostThisTurn(state, casterId) > 0
            ? null
            : "Spectacle requiere que un oponente haya perdido vida este turno.";
    }

    private static bool TryParseOptionCost(Regex regex, string oracleText, out ManaCost cost) =>
        TryParseOptionCost(regex, oracleText, out cost, out _);

    private static bool TryParseOptionCost(Regex regex, string oracleText, out ManaCost cost, out string costText)
    {
        cost = ManaCost.Zero;
        costText = string.Empty;
        if (string.IsNullOrWhiteSpace(oracleText)) return false;
        var match = regex.Match(oracleText);
        if (!match.Success) return false;
        costText = match.Groups[1].Value;
        cost = ManaCostParser.Parse(costText);
        return true;
    }
}
