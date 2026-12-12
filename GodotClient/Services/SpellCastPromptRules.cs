using System;
using System.Collections.Generic;
using System.Linq;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Views;

namespace GodotClient.Services;

public static class SpellCastPromptRules
{
    public static bool HasGift(CardView card) =>
        card.OracleText.Contains("Gift a card", StringComparison.OrdinalIgnoreCase)
        || card.OracleText.Contains("Gift a Treasure", StringComparison.OrdinalIgnoreCase)
        || card.OracleText.Contains("Gift a tapped Fish", StringComparison.OrdinalIgnoreCase)
        || card.OracleText.Contains("Gift an extra turn", StringComparison.OrdinalIgnoreCase);

    public static bool HasAdventure(CardView card) =>
        card.BackFace?.TypeLine.Contains("Adventure", StringComparison.OrdinalIgnoreCase) == true;

    public static bool IsRoom(CardView card) =>
        card.TypeLine.Contains("Room", StringComparison.OrdinalIgnoreCase)
        || card.BackFace?.TypeLine.Contains("Room", StringComparison.OrdinalIgnoreCase) == true;

    public static bool HasConvoke(CardView card) =>
        card.Keywords.Any(keyword => keyword.Equals("Convoke", StringComparison.OrdinalIgnoreCase))
        || card.OracleText.Contains("Convoke", StringComparison.OrdinalIgnoreCase);

    public static bool HasPrototype(CardView card) => card.HasPrototype;
    public static bool HasImpending(CardView card) => card.HasImpending;
    public static bool HasOffspring(CardView card) => card.HasOffspring;

    public static bool HasOptionalCastOption(CardView card) =>
        HasGift(card) || HasAdventure(card) || IsRoom(card) || card.AlternativeCost is not null
        || HasPrototype(card) || HasImpending(card) || HasOffspring(card);

    public static bool CanAffordAnyCastOption(CardView card) =>
        card.CanAffordWithAutoTap
        || card.CanAffordPrototypeWithAutoTap
        || card.CanAffordImpendingWithAutoTap
        || card.CanAffordOffspringWithAutoTap;

    public static string BuildPrototypeLabel(CardView card)
    {
        var cost = string.IsNullOrWhiteSpace(card.PrototypeCostText) ? string.Empty : $" {card.PrototypeCostText}";
        var stats = string.IsNullOrWhiteSpace(card.PrototypeStatsText) ? string.Empty : $" ({card.PrototypeStatsText})";
        return $"Lanzar Prototype{cost}{stats}";
    }

    public static string BuildImpendingLabel(CardView card)
    {
        var counters = card.ImpendingCounters > 0 ? $" {card.ImpendingCounters}" : string.Empty;
        var cost = string.IsNullOrWhiteSpace(card.ImpendingCostText) ? string.Empty : $" — {card.ImpendingCostText}";
        return $"Lanzar Impending{counters}{cost}";
    }

    public static string BuildOffspringLabel(CardView card) =>
        string.IsNullOrWhiteSpace(card.OffspringCostText)
            ? "Lanzar con Offspring"
            : $"Lanzar con Offspring {card.OffspringCostText}";

    public static void AddSpecialCostOptions(
        List<PromptOption> options, CardView card, Func<MtgEngine.Core.Actions.CastOptionKind, MtgEngine.Core.Actions.PlayerAction?> execute)
    {
        if (card.HasPrototype)
            options.Add(new(BuildPrototypeLabel(card), () => execute(MtgEngine.Core.Actions.CastOptionKind.Prototype), !card.CanAffordPrototypeWithAutoTap));
        if (card.HasImpending)
            options.Add(new(BuildImpendingLabel(card), () => execute(MtgEngine.Core.Actions.CastOptionKind.Impending), !card.CanAffordImpendingWithAutoTap));
        if (card.HasOffspring)
            options.Add(new(BuildOffspringLabel(card), () => execute(MtgEngine.Core.Actions.CastOptionKind.Offspring), !card.CanAffordOffspringWithAutoTap));
    }

    public static string BuildAlternativeCostLabel(CardView card)
    {
        var cost = card.AlternativeCost!;
        var parts = new List<string>();
        var color = ColorAdjective(cost.RequiredCardColor);
        if (!string.IsNullOrWhiteSpace(cost.ManaCost)) parts.Add(cost.ManaCost);
        if (cost.LifeCost > 0) parts.Add($"pagar {cost.LifeCost} vida(s)");
        if (cost.CardPaymentKind == SpellAlternativeCostCardPaymentKind.ExileFromHand)
            parts.Add($"exiliar una carta{color} de la mano");
        if (cost.CardPaymentKind == SpellAlternativeCostCardPaymentKind.SacrificeCreature)
            parts.Add($"sacrificar una criatura{color}");
        if (cost.CardPaymentKind == SpellAlternativeCostCardPaymentKind.ReturnToHand)
            parts.Add($"devolver {cost.RequiredCardCount} {cost.RequiredCardSubtype ?? "permanente(s)"} a la mano");
        if (cost.RequiresControlledCommander) parts.Add("controlar un comandante");
        if (cost.OpponentTurnOnly) parts.Add("solo en turno de oponente");
        if (cost.MinimumOpponentSpellsCastThisTurn > 0)
            parts.Add($"si un oponente lanzó {cost.MinimumOpponentSpellsCastThisTurn} o más hechizos este turno");
        if (cost.RequiredPermanentSubtype is { } subtype)
            parts.Add(subtype == "Swamp" ? "controlar un pantano" : $"controlar un permanente con subtipo {subtype}");
        return $"Pagar coste alternativo de {card.Name}: {string.Join(", ", parts)}";
    }

    private static string ColorAdjective(string? color) => color?.ToUpperInvariant() switch
    {
        "W" => " blanca",
        "U" => " azul",
        "B" => " negra",
        "R" => " roja",
        "G" => " verde",
        _ => string.Empty
    };

    public static bool IsConvokeCreature(CardView card) =>
        card.CurrentZone == MtgEngine.Core.State.Zone.Battlefield
        && card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase);
}