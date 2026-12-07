using System;
using System.Linq;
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

    public static bool HasOptionalCastOption(CardView card) =>
        HasGift(card) || HasAdventure(card) || IsRoom(card);

    public static bool IsConvokeCreature(CardView card) =>
        card.CurrentZone == MtgEngine.Core.State.Zone.Battlefield
        && card.TypeLine.Contains("Creature", StringComparison.OrdinalIgnoreCase);
}