using MtgEngine.Core.Cards;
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
        var hasOppMindcensor = !IsTopNLookFilter(filterKind) && state.Battlefield.Any(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId != player.PlayerId
                && CardFaceHelper.GetName(perm).Equals("Aven Mindcensor", StringComparison.OrdinalIgnoreCase);
        });
        var candidateIds = IsTopNLookFilter(filterKind)
            ? player.Library.TakeLast(Math.Max(0, maxNumericValue))
            : hasOppMindcensor
                ? player.Library.TakeLast(4)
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
        LibrarySearchFilterKind.BasicLand => CardTypeHelper.IsBasicLand(def),
        LibrarySearchFilterKind.BasicLandWithSubtypes => CardTypeHelper.IsBasicLand(def) && HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.LandWithSubtypes => CardTypeHelper.IsLand(def) && HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.AnyLand or LibrarySearchFilterKind.LandsInTopN => CardTypeHelper.IsLand(def),
        LibrarySearchFilterKind.InstantOrSorcery => CardTypeHelper.IsInstantOrSorcery(def),
        LibrarySearchFilterKind.InstantOrSorceryMaxManaValue => CardTypeHelper.IsInstantOrSorcery(def) && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.BlueInstant => CardTypeHelper.HasType(def, "Instant") && CardTypeHelper.HasColor(def, "U"),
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
        LibrarySearchFilterKind.GreenCreatureMaxManaValue => CardTypeHelper.IsCreature(def) && CardTypeHelper.HasColor(def, "G") && def.ManaValue <= maxNumericValue,
        LibrarySearchFilterKind.Planeswalker => CardTypeHelper.HasType(def, "Planeswalker"),
        LibrarySearchFilterKind.ColorlessNonland => !CardTypeHelper.IsLand(def) && CardTypeHelper.IsColorless(def),
        LibrarySearchFilterKind.CardWithSubtype => HasAnySubtype(def, allowedSubtypes),
        LibrarySearchFilterKind.HistoricInTopN => IsHistoric(def),
        _ => false
    };

    private static bool HasAnySubtype(CardDefinition def, IReadOnlyList<string>? allowedSubtypes) =>
        allowedSubtypes is { Count: > 0 }
        && def.Subtypes.Any(st => allowedSubtypes.Contains(st, StringComparer.OrdinalIgnoreCase));

    private static bool IsHistoric(CardDefinition def) =>
        CardTypeHelper.HasType(def, "Artifact")
        || CardTypeHelper.IsLegendary(def)
        || def.Subtypes.Any(st => st.Equals("Saga", StringComparison.OrdinalIgnoreCase));

    private static int ParseStat(string? raw) => int.TryParse(raw, out var value) ? value : 0;
}
