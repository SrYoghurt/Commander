using System.Text.RegularExpressions;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Traduce búsquedas en biblioteca (ChangeZone Origin$Library y DigUntil) de Forge a <see cref="ScriptStep"/>.
/// </summary>
internal static partial class ForgeLibrarySearchMapper
{
    [GeneratedRegex(@"powerLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PowerLeRegex();

    [GeneratedRegex(@"toughnessLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ToughnessLeRegex();

    [GeneratedRegex(@"cmcLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex CmcLeRegex();

    public static ScriptStep MapLibrarySearch(Dictionary<string, string> p, string dest)
    {
        var changeType = p.GetValueOrDefault("ChangeType", "Card");
        var (filter, subtypes, maxNum) = MapSearchFilter(changeType);
        var destination = MapDestination(dest, p.GetValueOrDefault("Tapped", "").Equals("True", StringComparison.OrdinalIgnoreCase));
        var maxSelect = ForgeParameterParser.ParseInt(p, "ChangeNum", 1);
        var desc = p.GetValueOrDefault("ChangeTypeDesc", changeType);
        return new()
        {
            Verb = ScriptVerb.SearchLibrary,
            SearchFilterKind = filter,
            SearchDestination = destination,
            SearchSubtypes = subtypes,
            SearchMaxNumericValue = maxNum,
            SearchMaxSelect = maxSelect,
            TargetPrompt = $"Elige hasta {maxSelect} {desc} ({destination})"
        };
    }

    public static ScriptStep MapDigUntil(Dictionary<string, string> p)
    {
        var (filter, subtypes, maxNum) = MapSearchFilter(p.GetValueOrDefault("Valid", "Land"));
        var dest = MapDestination(p.GetValueOrDefault("FoundDestination", "Hand"), p.GetValueOrDefault("Tapped", "").Equals("True", StringComparison.OrdinalIgnoreCase));
        return new()
        {
            Verb = ScriptVerb.DigUntil,
            SearchFilterKind = filter,
            SearchDestination = dest,
            SearchSubtypes = subtypes,
            SearchMaxNumericValue = maxNum
        };
    }

    private static LibrarySearchDestination MapDestination(string dest, bool tapped) => dest.ToLowerInvariant() switch
    {
        "battlefield" => tapped ? LibrarySearchDestination.BattlefieldTapped : LibrarySearchDestination.BattlefieldUntapped,
        "library" => LibrarySearchDestination.TopOfLibrary,
        "graveyard" => LibrarySearchDestination.Graveyard,
        "exile" => LibrarySearchDestination.Exile,
        _ => LibrarySearchDestination.Hand
    };

    private static (LibrarySearchFilterKind Filter, string[] Subtypes, int MaxNum) MapSearchFilter(string raw)
    {
        if (raw.Contains("Land.Basic", StringComparison.OrdinalIgnoreCase))
        {
            var subs = ExtractBasicSubtypes(raw);
            return subs.Length > 0 ? (LibrarySearchFilterKind.BasicLandWithSubtypes, subs, 0) : (LibrarySearchFilterKind.BasicLand, [], 0);
        }
        if (raw.StartsWith("Land", StringComparison.OrdinalIgnoreCase))
        {
            var subs = ExtractBasicSubtypes(raw);
            return subs.Length > 0 ? (LibrarySearchFilterKind.LandWithSubtypes, subs, 0) : (LibrarySearchFilterKind.AnyLand, [], 0);
        }
        if (PowerLeRegex().Match(raw) is { Success: true } pm) return (LibrarySearchFilterKind.CreatureMaxPower, [], int.Parse(pm.Groups[1].Value));
        if (ToughnessLeRegex().Match(raw) is { Success: true } tm) return (LibrarySearchFilterKind.CreatureMaxToughness, [], int.Parse(tm.Groups[1].Value));
        if (raw.StartsWith("Creature", StringComparison.OrdinalIgnoreCase))
        {
            var cm = CmcLeRegex().Match(raw);
            return cm.Success ? (LibrarySearchFilterKind.CreatureMaxManaValue, [], int.Parse(cm.Groups[1].Value)) : (LibrarySearchFilterKind.Creature, [], 0);
        }
        if (raw.Contains("Instant", StringComparison.OrdinalIgnoreCase) && raw.Contains("Sorcery", StringComparison.OrdinalIgnoreCase))
            return (LibrarySearchFilterKind.InstantOrSorcery, [], 0);
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase) && raw.Contains("Enchantment", StringComparison.OrdinalIgnoreCase))
            return (LibrarySearchFilterKind.ArtifactOrEnchantment, [], 0);
        if (raw.Equals("Artifact", StringComparison.OrdinalIgnoreCase)) return (LibrarySearchFilterKind.Artifact, [], 0);
        if (raw.Equals("Enchantment", StringComparison.OrdinalIgnoreCase)) return (LibrarySearchFilterKind.Enchantment, [], 0);
        if (raw.Equals("Sorcery", StringComparison.OrdinalIgnoreCase)) return (LibrarySearchFilterKind.Sorcery, [], 0);
        return (LibrarySearchFilterKind.AnyCard, [], 0);
    }

    private static string[] ExtractBasicSubtypes(string raw) =>
        new[] { "Plains", "Island", "Swamp", "Mountain", "Forest" }
            .Where(s => raw.Contains(s, StringComparison.OrdinalIgnoreCase))
            .ToArray();
}
