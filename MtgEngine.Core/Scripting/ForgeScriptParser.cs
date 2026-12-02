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
public static class ForgeScriptParser
{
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
        var spellModes = new List<CompiledSpellMode>();
        var activated = new List<CompiledActivatedAbility>();
        var triggers = new List<CompiledTrigger>();

        foreach (var ab in abilityLines)
            ParseAbilityLine(ab, svars, spellSteps, spellModes, activated, unsupported);

        for (var i = 0; i < triggerLines.Count; i++)
            if (ForgeTriggerMapper.ParseTriggerLine(cardName, i, triggerLines[i], svars, unsupported) is { } trig) triggers.Add(trig);

        var script = new CompiledCardScript
        {
            CardName = cardName,
            SpellSteps = spellSteps,
            SpellModes = spellModes,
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
        List<CompiledSpellMode> spellModes,
        List<CompiledActivatedAbility> activated,
        List<string> unsupported)
    {
        var (prefix, verb, p) = SplitActionTokens(line);
        if (string.IsNullOrEmpty(verb)) return;

        if (prefix.Equals("SP$", StringComparison.OrdinalIgnoreCase))
        {
            if (verb.Equals("Charm", StringComparison.OrdinalIgnoreCase))
                ParseCharmModes(p, svars, spellModes, unsupported);
            else if (ForgeStepMapper.MapStep(verb, p, svars, [], unsupported) is { } step)
                spellSteps.Add(step);
            return;
        }

        if (!prefix.Equals("AB$", StringComparison.OrdinalIgnoreCase)) return;
        if (!ForgeCostParser.TryParse(p, out var cost)) return;
        if (ForgeStepMapper.MapStep(verb, p, svars, [], unsupported) is not { } abStep) return;

        var label = p.TryGetValue("SpellDescription", out var desc) && !string.IsNullOrWhiteSpace(desc)
            ? desc.Replace("CARDNAME", "esta carta", StringComparison.Ordinal)
            : verb;
        activated.Add(new CompiledActivatedAbility
        {
            Label = label.Length > 64 ? label[..64] : label,
            ManaCost = cost.ManaCost,
            RequiresTap = cost.RequiresTap,
            SacrificeSelf = cost.SacrificeSelf,
            LifeCost = cost.LifeCost,
            LoyaltyDelta = cost.LoyaltyDelta,
            SorcerySpeedOnly = cost.SorcerySpeedOnly,
            OncePerTurn = cost.OncePerTurn,
            DiscardFromHandCount = cost.DiscardCount,
            DiscardLandOnly = cost.DiscardLandOnly,
            SacrificeControlledType = cost.SacrificeType,
            SacrificeCannotBeSelf = cost.SacrificeNotSelf,
            ExileSelf = cost.ExileSelf,
            IsManaAbility = abStep.Verb == ScriptVerb.AddMana,
            TargetKind = abStep.TargetKind,
            Steps = [abStep]
        });
    }

    private static void ParseCharmModes(
        Dictionary<string, string> p,
        Dictionary<string, string> svars,
        List<CompiledSpellMode> spellModes,
        List<string> unsupported)
    {
        if (!p.TryGetValue("Choices", out var rawChoices)) { unsupported.Add("Charm"); return; }

        var parsed = new List<CompiledSpellMode>();
        foreach (var key in rawChoices.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!svars.TryGetValue(key, out var dbLine)) continue;
            var (_, _, cp) = SplitActionTokens(dbLine);
            var step = ParseDbLine(dbLine, svars, [key], unsupported);
            if (step is null) continue;

            var label = cp.GetValueOrDefault("SpellDescription", key);
            parsed.Add(new CompiledSpellMode
            {
                Label = label.Length > 64 ? label[..64] : label,
                TargetKind = step.TargetKind,
                TargetPrompt = step.TargetPrompt,
                Steps = [step]
            });
        }

        if (parsed.Count > 0) spellModes.AddRange(parsed);
        else unsupported.Add("Charm");
    }

    private static void AddSvar(string body, Dictionary<string, string> svars)
    {
        var colon = body.IndexOf(':');
        if (colon <= 0) return;
        svars[body[..colon].Trim()] = body[(colon + 1)..].Trim();
    }

    internal static (string Prefix, string Verb, Dictionary<string, string> Params) SplitActionTokens(string line)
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

    internal static Dictionary<string, string> ParsePipeParams(string line)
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
