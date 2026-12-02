using System.Text.RegularExpressions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Resultado de traducir un archivo .txt de carta de Forge a <see cref="CompiledCardScript"/>.
/// </summary>
public sealed record ForgeParseResult(
    CompiledCardScript? Script,
    IReadOnlyList<string> UnsupportedVerbs);

/// <summary>
/// Parsea scripts declarativos de Card-Forge/forge (Name, A:SP$, A:AB$, T:Mode$, SVar:DB$)
/// en modelos declarativos ejecutables por <see cref="ScriptStepExecutor"/>.
/// </summary>
public static partial class ForgeScriptParser
{
    [GeneratedRegex(@"^PayLife<(\d+)>$", RegexOptions.IgnoreCase)]
    private static partial Regex PayLifeRegex();

    [GeneratedRegex(@"^([0-9]+|[WUBRGC]|(?:[WUBRG]/[WUBRGP2]))$", RegexOptions.IgnoreCase)]
    private static partial Regex ManaCostTokenRegex();

    public static ForgeParseResult Parse(string scriptText, string? fallbackCardName = null)
    {
        if (string.IsNullOrWhiteSpace(scriptText)) return new(null, []);

        var lines = scriptText.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cardName = fallbackCardName ?? string.Empty;
        var svars = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var abilityLines = new List<string>();
        var triggerLines = new List<string>();

        foreach (var line in lines)
        {
            if (line.StartsWith("ALTERNATE", StringComparison.OrdinalIgnoreCase)) break;
            if (line.StartsWith("Name:", StringComparison.OrdinalIgnoreCase)) cardName = line[5..].Trim();
            else if (line.StartsWith("SVar:", StringComparison.OrdinalIgnoreCase)) AddSvar(line[5..], svars);
            else if (line.StartsWith("A:", StringComparison.OrdinalIgnoreCase)) abilityLines.Add(line[2..].Trim());
            else if (line.StartsWith("T:", StringComparison.OrdinalIgnoreCase)) triggerLines.Add(line[2..].Trim());
        }

        if (string.IsNullOrWhiteSpace(cardName)) return new(null, []);

        var unsupported = new List<string>();
        var spellSteps = new List<ScriptStep>();
        var activated = new List<CompiledActivatedAbility>();
        var triggers = new List<CompiledTrigger>();

        foreach (var ab in abilityLines)
            ParseAbilityLine(ab, svars, spellSteps, activated, unsupported);

        for (var i = 0; i < triggerLines.Count; i++)
            if (ParseTriggerLine(cardName, i, triggerLines[i], svars, unsupported) is { } trig) triggers.Add(trig);

        var script = new CompiledCardScript
        {
            CardName = cardName,
            SpellSteps = spellSteps,
            ActivatedAbilities = activated,
            Triggers = triggers
        };
        return new(script.HasAnyBehavior ? script : null, unsupported.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    internal static ScriptStep? ParseDbLine(
        string dbLine,
        Dictionary<string, string> svars,
        HashSet<string> visitedSvars,
        List<string> unsupported)
    {
        var (prefix, verb, parameters) = SplitActionTokens(dbLine);
        if (!prefix.Equals("DB$", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(verb)) return null;
        return ForgeStepMapper.MapStep(verb, parameters, svars, visitedSvars, unsupported);
    }

    private static void ParseAbilityLine(
        string line,
        Dictionary<string, string> svars,
        List<ScriptStep> spellSteps,
        List<CompiledActivatedAbility> activated,
        List<string> unsupported)
    {
        var (prefix, verb, p) = SplitActionTokens(line);
        if (string.IsNullOrEmpty(verb)) return;

        if (prefix.Equals("SP$", StringComparison.OrdinalIgnoreCase))
        {
            if (ForgeStepMapper.MapStep(verb, p, svars, [], unsupported) is { } step) spellSteps.Add(step);
            return;
        }

        if (!prefix.Equals("AB$", StringComparison.OrdinalIgnoreCase)) return;
        if (!TryParseCost(p.GetValueOrDefault("Cost", ""), out var manaCost, out var tap, out var sacSelf, out var lifeCost)) return;
        if (ForgeStepMapper.MapStep(verb, p, svars, [], unsupported) is not { } abStep) return;

        var label = p.TryGetValue("SpellDescription", out var desc) && !string.IsNullOrWhiteSpace(desc)
            ? desc.Replace("CARDNAME", "esta carta", StringComparison.Ordinal)
            : $"{verb}";
        activated.Add(new CompiledActivatedAbility
        {
            Label = label.Length > 64 ? label[..64] : label,
            ManaCost = manaCost,
            RequiresTap = tap,
            SacrificeSelf = sacSelf,
            LifeCost = lifeCost,
            IsManaAbility = abStep.Verb == ScriptVerb.AddMana,
            TargetKind = abStep.TargetKind,
            Steps = [abStep]
        });
    }

    private static CompiledTrigger? ParseTriggerLine(
        string cardName, int index, string line,
        Dictionary<string, string> svars, List<string> unsupported)
    {
        var p = ParsePipeParams(line);
        if (!p.TryGetValue("Mode", out var mode) || !p.TryGetValue("Execute", out var execKey)) return null;
        if (!svars.TryGetValue(execKey, out var dbLine)) return null;

        var (kind, selfOnly, ownLand, ownSpell) = MapTriggerMode(mode, p);
        if (kind is null) return null;

        var step = ParseDbLine(dbLine, svars, [execKey], unsupported);
        if (step is null) return null;

        var label = p.GetValueOrDefault("TriggerDescription", $"{kind}");
        return new CompiledTrigger
        {
            TriggerKey = $"forge:{CardNameNormalizer.Fold(cardName)}:{index}",
            Kind = kind.Value,
            Label = label.Length > 64 ? label[..64] : label,
            SelfOnly = selfOnly,
            OwnLandOnly = ownLand,
            OwnInstantOrSorceryOnly = ownSpell,
            Steps = [step]
        };
    }

    private static (TriggerKind? Kind, bool SelfOnly, bool OwnLand, bool OwnSpell) MapTriggerMode(
        string mode, Dictionary<string, string> p)
    {
        if (mode.Equals("ChangesZone", StringComparison.OrdinalIgnoreCase))
        {
            var validCard = p.GetValueOrDefault("ValidCard", "");
            var origin = p.GetValueOrDefault("Origin", "");
            var dest = p.GetValueOrDefault("Destination", "");
            if (dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && validCard.Contains("Card.Self", StringComparison.OrdinalIgnoreCase))
                return (TriggerKind.EntersBattlefield, true, false, false);
            if (dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && validCard.Contains("Land.YouCtrl", StringComparison.OrdinalIgnoreCase))
                return (TriggerKind.Landfall, false, true, false);
            if (origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) && dest.Equals("Graveyard", StringComparison.OrdinalIgnoreCase)
                && validCard.Contains("Card.Self", StringComparison.OrdinalIgnoreCase))
                return (TriggerKind.Dies, true, false, false);
        }

        if (mode.Equals("SpellCast", StringComparison.OrdinalIgnoreCase)
            && p.GetValueOrDefault("ValidActivatingPlayer", "").Equals("You", StringComparison.OrdinalIgnoreCase)
            && p.GetValueOrDefault("ValidCard", "").Contains("Instant", StringComparison.OrdinalIgnoreCase))
            return (TriggerKind.SpellCast, false, false, true);

        if (mode.Equals("Attacks", StringComparison.OrdinalIgnoreCase)
            && p.GetValueOrDefault("ValidCard", "").Contains("Card.Self", StringComparison.OrdinalIgnoreCase))
            return (TriggerKind.Attacks, true, false, false);

        if (mode.Equals("Phase", StringComparison.OrdinalIgnoreCase))
        {
            var phase = p.GetValueOrDefault("Phase", "");
            if (phase.Equals("Upkeep", StringComparison.OrdinalIgnoreCase)) return (TriggerKind.Upkeep, true, false, false);
            if (phase.Contains("End", StringComparison.OrdinalIgnoreCase)) return (TriggerKind.EndStep, true, false, false);
        }

        return (null, false, false, false);
    }

    private static bool TryParseCost(
        string rawCost, out string manaCost, out bool requiresTap, out bool sacrificeSelf, out int lifeCost)
    {
        manaCost = string.Empty; requiresTap = false; sacrificeSelf = false; lifeCost = 0;
        if (string.IsNullOrWhiteSpace(rawCost)) return true;

        var manaParts = new List<string>();
        foreach (var token in rawCost.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (token.Equals("T", StringComparison.OrdinalIgnoreCase)) { requiresTap = true; continue; }
            if (token.Equals("Sac<1/CARDNAME>", StringComparison.OrdinalIgnoreCase)) { sacrificeSelf = true; continue; }
            if (PayLifeRegex().Match(token) is { Success: true } lifeMatch) { lifeCost += int.Parse(lifeMatch.Groups[1].Value); continue; }
            if (ManaCostTokenRegex().IsMatch(token)) { manaParts.Add($"{{{token.ToUpperInvariant()}}}"); continue; }
            return false; // Coste complejo no soportado aún (ej. descartar/exiliar específico)
        }

        manaCost = string.Concat(manaParts);
        return true;
    }

    private static void AddSvar(string body, Dictionary<string, string> svars)
    {
        var colon = body.IndexOf(':');
        if (colon <= 0) return;
        svars[body[..colon].Trim()] = body[(colon + 1)..].Trim();
    }

    private static (string Prefix, string Verb, Dictionary<string, string> Params) SplitActionTokens(string line)
    {
        var parts = line.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return (string.Empty, string.Empty, new());

        var header = parts[0].Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var prefix = header.Length > 0 ? header[0] : string.Empty;
        var verb = header.Length > 1 ? header[1] : string.Empty;
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < parts.Length; i++)
        {
            var dollar = parts[i].IndexOf('$');
            if (dollar <= 0) continue;
            map[parts[i][..dollar].Trim()] = parts[i][(dollar + 1)..].Trim();
        }
        return (prefix, verb, map);
    }

    private static Dictionary<string, string> ParsePipeParams(string line)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in line.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var dollar = part.IndexOf('$');
            if (dollar > 0) map[part[..dollar].Trim()] = part[(dollar + 1)..].Trim();
        }
        return map;
    }
}
