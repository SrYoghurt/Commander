using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Evaluador puro (CQS) que determina qué cartas de una biblioteca cumplen el filtro de un tutor o buscador.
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
        var candidateIds = IsTopNLookFilter(filterKind)
            ? player.Library.TakeLast(Math.Max(0, maxNumericValue))
            : player.Library;

        var eligible = new List<int>();
        foreach (var cardId in candidateIds)
        {
            var card = state.GetCard(cardId);
            if (Matches(card.Definition, filterKind, allowedSubtypes, maxNumericValue))
            {
                eligible.Add(cardId);
            }
        }

        return eligible;
    }

    public static bool IsTopNLookFilter(LibrarySearchFilterKind filterKind) =>
        filterKind is LibrarySearchFilterKind.LandsInTopN or LibrarySearchFilterKind.HistoricInTopN;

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
        LibrarySearchFilterKind.AnyLand or LibrarySearchFilterKind.LandsInTopN => CardTypeHelper.IsLand(def),
        LibrarySearchFilterKind.InstantOrSorcery => CardTypeHelper.IsInstantOrSorcery(def),
        LibrarySearchFilterKind.InstantOrSorceryMaxManaValue => CardTypeHelper.IsInstantOrSorcery(def) && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.BlueInstant => CardTypeHelper.HasType(def, "Instant") && InteractionEffectHandlers.IsBlueCard(def),
        LibrarySearchFilterKind.Sorcery => CardTypeHelper.HasType(def, "Sorcery"),
        LibrarySearchFilterKind.Artifact => CardTypeHelper.HasType(def, "Artifact"),
        LibrarySearchFilterKind.Enchantment => CardTypeHelper.HasType(def, "Enchantment"),
        LibrarySearchFilterKind.ArtifactOrEnchantment => CardTypeHelper.HasType(def, "Artifact") || CardTypeHelper.HasType(def, "Enchantment"),
        LibrarySearchFilterKind.ArtifactMaxManaValue => CardTypeHelper.HasType(def, "Artifact") && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.ArtifactExactManaValue => CardTypeHelper.HasType(def, "Artifact") && def.ManaValue == maxNumericValue,
        LibrarySearchFilterKind.Creature => CardTypeHelper.IsCreature(def),
        LibrarySearchFilterKind.CreatureMaxPower => CardTypeHelper.IsCreature(def) && ParseStat(def.BasePower) <= maxNumericValue,
        LibrarySearchFilterKind.CreatureMaxToughness => CardTypeHelper.IsCreature(def) && ParseStat(def.BaseToughness) <= maxNumericValue,
        LibrarySearchFilterKind.CreatureMaxManaValue => CardTypeHelper.IsCreature(def) && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.GreenCreatureMaxManaValue => CardTypeHelper.IsCreature(def) && IsGreenCard(def) && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.CardWithSubtype => HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.HistoricInTopN => IsHistoric(def),
        _ => false
    };

    private static bool IsBasicLand(CardDefinition def) =>
        CardTypeHelper.IsLand(def)
        && def.Supertypes.Any(s => s.Equals("Basic", StringComparison.OrdinalIgnoreCase));

    private static bool HasAnySubtype(CardDefinition def, IReadOnlyList<string>? allowedSubtypes) =>
        allowedSubtypes is { Count: > 0 }
        && def.Subtypes.Any(st => allowedSubtypes.Contains(st, StringComparer.OrdinalIgnoreCase));

    private static bool IsGreenCard(CardDefinition def) =>
        def.ManaCost.Contains("{G}", StringComparison.OrdinalIgnoreCase)
        || def.ManaCost.Contains("G}", StringComparison.OrdinalIgnoreCase)
        || def.ColorIdentity.Any(c => c.Equals("G", StringComparison.OrdinalIgnoreCase));

    private static bool IsHistoric(CardDefinition def) =>
        CardTypeHelper.HasType(def, "Artifact")
        || CardTypeHelper.IsLegendary(def)
        || def.Subtypes.Any(st => st.Equals("Saga", StringComparison.OrdinalIgnoreCase));

    private static int ParseStat(string? raw) => int.TryParse(raw, out var value) ? value : 0;
}
