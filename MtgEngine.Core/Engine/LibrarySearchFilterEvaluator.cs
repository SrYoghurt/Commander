using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Evaluador puro (CQS) que determina qué cartas de una biblioteca cumplen el filtro de un tutor.
/// </summary>
public static class LibrarySearchFilterEvaluator
{
    public static List<int> GetEligibleCardIds(
        GameState state,
        PlayerState player,
        LibrarySearchFilterKind filterKind,
        IReadOnlyList<string>? allowedSubtypes,
        int maxNumericValue)
    {
        var eligible = new List<int>();
        foreach (var cardId in player.Library)
        {
            var card = state.GetCard(cardId);
            if (Matches(card.Definition, filterKind, allowedSubtypes, maxNumericValue))
            {
                eligible.Add(cardId);
            }
        }

        return eligible;
    }

    public static bool Matches(
        CardDefinition def,
        LibrarySearchFilterKind filterKind,
        IReadOnlyList<string>? allowedSubtypes,
        int maxNumericValue) => filterKind switch
    {
        LibrarySearchFilterKind.AnyCard => true,
        LibrarySearchFilterKind.BasicLand => IsBasicLand(def),
        LibrarySearchFilterKind.BasicLandWithSubtypes => IsBasicLand(def) && HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.LandWithSubtypes => CardTypeHelper.IsLand(def) && HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.AnyLand => CardTypeHelper.IsLand(def),
        LibrarySearchFilterKind.InstantOrSorcery => CardTypeHelper.IsInstantOrSorcery(def),
        LibrarySearchFilterKind.BlueInstant => CardTypeHelper.HasType(def, "Instant") && InteractionEffectHandlers.IsBlueCard(def),
        LibrarySearchFilterKind.ArtifactOrEnchantment => CardTypeHelper.HasType(def, "Artifact") || CardTypeHelper.HasType(def, "Enchantment"),
        LibrarySearchFilterKind.ArtifactMaxManaValue => CardTypeHelper.HasType(def, "Artifact") && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.CreatureMaxPower => CardTypeHelper.IsCreature(def) && ParsePower(def.BasePower) <= maxNumericValue,
        LibrarySearchFilterKind.CreatureMaxManaValue => CardTypeHelper.IsCreature(def) && def.ManaValue <= maxNumericValue,
        _ => false
    };

    private static bool IsBasicLand(CardDefinition def) =>
        CardTypeHelper.IsLand(def)
        && def.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));

    private static bool HasAnySubtype(CardDefinition def, IReadOnlyList<string>? allowedSubtypes) =>
        allowedSubtypes is { Count: > 0 }
        && def.Subtypes.Any(st => allowedSubtypes.Contains(st, StringComparer.OrdinalIgnoreCase));

    private static int ParsePower(string? raw) => int.TryParse(raw, out var value) ? value : 0;
}
