using System.Text.RegularExpressions;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Traduce un bloque de parámetros SP$/AB$/DB$ de Forge a un <see cref="ScriptStep"/> ejecutable.
/// </summary>
internal static partial class ForgeStepMapper
{
    [GeneratedRegex(@"powerLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex PowerLeRegex();

    [GeneratedRegex(@"toughnessLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ToughnessLeRegex();

    [GeneratedRegex(@"cmcLE(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex CmcLeRegex();

    public static ScriptStep? MapStep(
        string verb,
        Dictionary<string, string> p,
        Dictionary<string, string> svars,
        HashSet<string> visitedSvars,
        List<string> unsupported)
    {
        var step = MapSingleVerb(verb, p);
        if (step is null)
        {
            unsupported.Add(verb);
            return null;
        }

        if (!p.TryGetValue("SubAbility", out var subKey) || !svars.TryGetValue(subKey, out var subLine))
        {
            return step;
        }

        if (!visitedSvars.Add(subKey)) return step;
        var subStep = ForgeScriptParser.ParseDbLine(subLine, svars, visitedSvars, unsupported);
        return subStep is null ? step : step with { SubSteps = [subStep] };
    }

    private static ScriptStep? MapSingleVerb(string verb, Dictionary<string, string> p) => verb switch
    {
        "DealDamage" => MapDealDamage(p),
        "DamageAll" => new ScriptStep { Verb = ScriptVerb.DamageAllCreatures, Amount = ParseInt(p, "NumDmg", 1) },
        "Destroy" => MapTargeted(ScriptVerb.DestroyTarget, p, TargetKind.Creature),
        "DestroyAll" when p.GetValueOrDefault("ValidCards", "").Contains("Creature", StringComparison.OrdinalIgnoreCase) =>
            new ScriptStep { Verb = ScriptVerb.DestroyAllCreatures },
        "Draw" => new ScriptStep { Verb = ScriptVerb.DrawCards, Amount = ParseInt(p, "NumCards", 1), TargetKind = ParseOptionalTarget(p) },
        "GainLife" => new ScriptStep { Verb = ScriptVerb.GainLife, Amount = ParseInt(p, "LifeAmount", 1) },
        "LoseLife" => new ScriptStep
        {
            Verb = ScriptVerb.LoseLife,
            Amount = ParseInt(p, "LifeAmount", 1),
            AffectsEachOpponent = p.GetValueOrDefault("Defined", "").Contains("Opponent", StringComparison.OrdinalIgnoreCase)
        },
        "Mill" => new ScriptStep { Verb = ScriptVerb.MillCards, Amount = ParseInt(p, "NumCards", 1), TargetKind = ParseOptionalTarget(p) },
        "Counter" => new ScriptStep { Verb = ScriptVerb.CounterSpell, TargetKind = TargetKind.SpellOnStack, TargetPrompt = "Elige hechizo en la pila" },
        "Mana" => MapMana(p),
        "Pump" => MapPump(p),
        "PutCounter" when p.GetValueOrDefault("CounterType", "P1P1").Equals("P1P1", StringComparison.OrdinalIgnoreCase) =>
            MapTargeted(ScriptVerb.PutPlusOneCounter, p, TargetKind.Creature, ParseInt(p, "CounterNum", 1)),
        "Token" => MapToken(p),
        "ChangeZone" => MapChangeZone(p),
        "UntapAll" when p.GetValueOrDefault("ValidCards", "").Contains("Land", StringComparison.OrdinalIgnoreCase) =>
            new ScriptStep { Verb = ScriptVerb.UntapLands, Amount = 10 },
        "Discard" => new ScriptStep { Verb = ScriptVerb.DiscardCards, Amount = ParseInt(p, "NumCards", 1) },
        "Fight" => MapTargeted(ScriptVerb.FightTarget, p, TargetKind.Creature),
        "Dig" => new ScriptStep { Verb = ScriptVerb.DigTopToHand, Amount = ParseInt(p, "DigNum", 3), SearchMaxSelect = ParseInt(p, "ChangeNum", 1) },
        _ => null
    };

    private static ScriptStep MapDealDamage(Dictionary<string, string> p)
    {
        var eachOpp = p.GetValueOrDefault("Defined", "").Contains("Opponent", StringComparison.OrdinalIgnoreCase);
        var kind = eachOpp ? TargetKind.None : ParseTargetKind(p.GetValueOrDefault("ValidTgts", "Any"));
        return new() { Verb = ScriptVerb.DealDamage, Amount = ParseInt(p, "NumDmg", 1), TargetKind = kind, TargetPrompt = BuildTargetPrompt(kind), AffectsEachOpponent = eachOpp };
    }

    private static ScriptStep MapTargeted(ScriptVerb verb, Dictionary<string, string> p, TargetKind fallback, int amount = 1)
    {
        var kind = p.TryGetValue("ValidTgts", out var raw) ? ParseTargetKind(raw) : fallback;
        return new() { Verb = verb, TargetKind = kind, TargetPrompt = BuildTargetPrompt(kind), Amount = amount };
    }

    private static ScriptStep? MapMana(Dictionary<string, string> p)
    {
        var raw = p.GetValueOrDefault("Produced", "C").Trim();
        var color = raw switch
        {
            "W" => ManaColor.White, "U" => ManaColor.Blue, "B" => ManaColor.Black,
            "R" => ManaColor.Red, "G" => ManaColor.Green, "C" => ManaColor.Colorless,
            "Any" => ManaColor.Green,
            _ when raw.StartsWith("Combo", StringComparison.OrdinalIgnoreCase) => ManaColor.Colorless,
            _ => (ManaColor?)null
        };
        return color is null ? null : new ScriptStep { Verb = ScriptVerb.AddMana, ManaColor = color.Value, Amount = ParseInt(p, "Amount", 1) };
    }

    private static ScriptStep MapPump(Dictionary<string, string> p)
    {
        var kind = p.TryGetValue("ValidTgts", out var raw) ? ParseTargetKind(raw) : TargetKind.None;
        var kws = p.TryGetValue("KW", out var kwRaw) ? kwRaw.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) : [];
        return new() { Verb = ScriptVerb.PumpTarget, TargetKind = kind, TargetPrompt = BuildTargetPrompt(kind), PowerDelta = ParseInt(p, "NumAtt", 0), ToughnessDelta = ParseInt(p, "NumDef", 0), Keywords = kws };
    }

    private static ScriptStep MapToken(Dictionary<string, string> p)
    {
        var spec = ForgeTokenScriptParser.ParseFromSlug(p.GetValueOrDefault("TokenScript", ""));
        return new()
        {
            Verb = ScriptVerb.CreateToken,
            Amount = ParseInt(p, "TokenAmount", 1),
            TokenName = spec.Name,
            TokenTypeLine = spec.TypeLine,
            PowerDelta = spec.Power,
            ToughnessDelta = spec.Toughness,
            Keywords = spec.Keywords
        };
    }

    private static ScriptStep? MapChangeZone(Dictionary<string, string> p)
    {
        var origin = p.GetValueOrDefault("Origin", "");
        var dest = p.GetValueOrDefault("Destination", "");

        if (origin.Equals("Library", StringComparison.OrdinalIgnoreCase))
            return MapLibrarySearch(p, dest);
        if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && dest.Equals("Exile", StringComparison.OrdinalIgnoreCase))
            return MapTargeted(ScriptVerb.ExileTarget, p, TargetKind.Creature);
        if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return MapTargeted(ScriptVerb.BounceTarget, p, TargetKind.NonlandPermanent);
        if (origin.Equals("Graveyard", StringComparison.OrdinalIgnoreCase) && dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.ReanimateTarget, TargetKind = TargetKind.CreatureInGraveyard, TargetPrompt = "Elige criatura en cementerio" };
        if (origin.Equals("Graveyard", StringComparison.OrdinalIgnoreCase) && dest.Equals("Hand", StringComparison.OrdinalIgnoreCase))
            return new() { Verb = ScriptVerb.RegrowthTarget, TargetKind = TargetKind.CardInGraveyard, TargetPrompt = "Elige carta en cementerio" };

        return null;
    }

    private static ScriptStep MapLibrarySearch(Dictionary<string, string> p, string dest)
    {
        var changeType = p.GetValueOrDefault("ChangeType", "Card");
        var (filter, subtypes, maxNum) = MapSearchFilter(changeType);
        var tapped = p.GetValueOrDefault("Tapped", "").Equals("True", StringComparison.OrdinalIgnoreCase);
        var destination = dest.ToLowerInvariant() switch
        {
            "battlefield" => tapped ? LibrarySearchDestination.BattlefieldTapped : LibrarySearchDestination.BattlefieldUntapped,
            "library" => LibrarySearchDestination.TopOfLibrary,
            "graveyard" => LibrarySearchDestination.Graveyard,
            "exile" => LibrarySearchDestination.Exile,
            _ => LibrarySearchDestination.Hand
        };
        var maxSelect = ParseInt(p, "ChangeNum", 1);
        var desc = p.GetValueOrDefault("ChangeTypeDesc", changeType);
        return new ScriptStep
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

    private static TargetKind ParseOptionalTarget(Dictionary<string, string> p) =>
        p.TryGetValue("ValidTgts", out var raw) ? ParseTargetKind(raw) : TargetKind.None;

    private static TargetKind ParseTargetKind(string raw)
    {
        if (raw.Equals("Any", StringComparison.OrdinalIgnoreCase) || raw.Contains("Creature,Player", StringComparison.OrdinalIgnoreCase))
            return TargetKind.CreatureOrPlayer;
        if (raw.Contains("Spell", StringComparison.OrdinalIgnoreCase)) return TargetKind.SpellOnStack;
        if (raw.Contains("Creature.YouCtrl", StringComparison.OrdinalIgnoreCase)) return TargetKind.ControlledCreature;
        if (raw.Contains("Creature", StringComparison.OrdinalIgnoreCase)) return TargetKind.Creature;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase) && raw.Contains("Enchantment", StringComparison.OrdinalIgnoreCase))
            return TargetKind.ArtifactOrEnchantment;
        if (raw.Contains("Artifact", StringComparison.OrdinalIgnoreCase)) return TargetKind.Artifact;
        if (raw.Contains("Land.nonBasic", StringComparison.OrdinalIgnoreCase)) return TargetKind.NonbasicLand;
        if (raw.Contains("Land", StringComparison.OrdinalIgnoreCase)) return TargetKind.Land;
        if (raw.Contains("Permanent.nonLand", StringComparison.OrdinalIgnoreCase)) return TargetKind.NonlandPermanent;
        if (raw.Contains("Permanent", StringComparison.OrdinalIgnoreCase)) return TargetKind.Permanent;
        if (raw.Contains("Player", StringComparison.OrdinalIgnoreCase) || raw.Contains("Opponent", StringComparison.OrdinalIgnoreCase))
            return TargetKind.Player;
        return TargetKind.None;
    }

    private static string BuildTargetPrompt(TargetKind kind) => kind switch
    {
        TargetKind.CreatureOrPlayer => "Elige criatura o jugador objetivo",
        TargetKind.Creature => "Elige criatura objetivo",
        TargetKind.ControlledCreature => "Elige criatura controlada",
        TargetKind.Player => "Elige jugador objetivo",
        TargetKind.Artifact => "Elige artefacto objetivo",
        TargetKind.ArtifactOrEnchantment => "Elige artefacto o encantamiento",
        TargetKind.Permanent => "Elige permanente objetivo",
        TargetKind.NonlandPermanent => "Elige permanente no tierra",
        TargetKind.Land => "Elige tierra objetivo",
        TargetKind.NonbasicLand => "Elige tierra no básica",
        TargetKind.SpellOnStack => "Elige hechizo en la pila",
        _ => string.Empty
    };

    private static int ParseInt(Dictionary<string, string> p, string key, int fallback) =>
        p.TryGetValue(key, out var raw) && int.TryParse(raw.Trim(), out var v) ? v : fallback;
}
