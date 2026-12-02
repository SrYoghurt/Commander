using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Mapea líneas de disparador T:Mode$ de Forge a <see cref="CompiledTrigger"/>.
/// </summary>
internal static class ForgeTriggerMapper
{
    public static CompiledTrigger? ParseTriggerLine(
        string cardName, int index, string line, Dictionary<string, string> svars, List<string> unsupported)
    {
        var p = ForgeScriptParser.ParsePipeParams(line);
        if (!p.TryGetValue("Mode", out var mode) || !p.TryGetValue("Execute", out var execKey)) return null;
        if (!svars.TryGetValue(execKey, out var dbLine)) return null;

        var spec = MapTriggerHeader(mode, p);
        if (spec is null) return null;

        var step = ParseTriggerExecute(dbLine, svars, [execKey], unsupported);
        if (step is null) return null;

        var label = p.GetValueOrDefault("TriggerDescription", $"{spec.Kind}").Replace("CARDNAME", cardName, StringComparison.Ordinal);
        return spec with
        {
            TriggerKey = $"forge:{CardNameNormalizer.Fold(cardName)}:{index}",
            Label = label.Length > 64 ? label[..64] : label,
            Steps = [step]
        };
    }

    private static ScriptStep? ParseTriggerExecute(
        string dbLine, Dictionary<string, string> svars, HashSet<string> visited, List<string> unsupported)
    {
        var (prefix, verb, parameters) = ForgeScriptParser.SplitActionTokens(dbLine);
        if (!prefix.Equals("DB$", StringComparison.OrdinalIgnoreCase)) return null;
        return verb.Equals("Charm", StringComparison.OrdinalIgnoreCase)
            ? MapTriggerCharmFallback(parameters, svars, visited, unsupported)
            : ForgeStepMapper.MapStep(verb, parameters, svars, visited, unsupported);
    }

    private static ScriptStep? MapTriggerCharmFallback(
        Dictionary<string, string> p, Dictionary<string, string> svars, HashSet<string> visited, List<string> unsupported)
    {
        if (!p.TryGetValue("Choices", out var rawChoices)) return null;
        ScriptStep? firstValid = null;
        foreach (var key in rawChoices.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!svars.TryGetValue(key, out var choiceLine) || !visited.Add(key)) continue;
            var step = ForgeScriptParser.ParseDbLine(choiceLine, svars, visited, unsupported);
            if (step is null) continue;
            if (step.TargetKind == TargetKind.None) return step;
            firstValid ??= step;
        }
        return firstValid;
    }

    private static CompiledTrigger? MapTriggerHeader(string mode, Dictionary<string, string> p) => mode.ToLowerInvariant() switch
    {
        "changeszone" => MapChangesZone(p),
        "changeszoneall" => MapChangesZoneAll(p),
        "drawn" => MapDrawn(p),
        "landplayed" => Base(TriggerKind.EntersBattlefield, false, scope: ParsePlayerScope(p.GetValueOrDefault("ValidCard", "")), cardFilter: TriggerCardFilter.Land),
        "spellcast" => MapSpellCast(p),
        "attacks" when p.GetValueOrDefault("ValidCard", "").Contains("Card.Self", StringComparison.OrdinalIgnoreCase) => Base(TriggerKind.Attacks, true, cardFilter: TriggerCardFilter.Self),
        "phase" => MapPhase(p),
        "sacrificed" => MapSacrificed(p),
        "damagedone" or "damagedealtonce" => MapDamageDone(p),
        "lifelostall" => MapLifeLostAll(p),
        "tapsformana" when p.GetValueOrDefault("ValidCard", "").Contains("Land", StringComparison.OrdinalIgnoreCase) => Base(TriggerKind.LandTappedForMana, false, cardFilter: TriggerCardFilter.Land),
        _ => null
    };

    private static CompiledTrigger? MapChangesZone(Dictionary<string, string> p)
    {
        var validCard = p.GetValueOrDefault("ValidCard", "");
        var origin = p.GetValueOrDefault("Origin", "");
        var dest = p.GetValueOrDefault("Destination", "");
        if (dest.Equals("Battlefield", StringComparison.OrdinalIgnoreCase)) return MapEntersBattlefield(validCard);
        if (!origin.Equals("Battlefield", StringComparison.OrdinalIgnoreCase) || !dest.Equals("Graveyard", StringComparison.OrdinalIgnoreCase)) return null;
        if (validCard.Contains("Card.Self", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.Dies, true, cardFilter: TriggerCardFilter.Self);
        if (validCard.Contains("Creature.Other", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.Dies, false, cardFilter: TriggerCardFilter.OtherCreature);
        return validCard.Contains("Creature", StringComparison.OrdinalIgnoreCase) ? Base(TriggerKind.Dies, false, cardFilter: TriggerCardFilter.Creature) : null;
    }

    private static CompiledTrigger? MapEntersBattlefield(string validCard)
    {
        if (validCard.Contains("Card.Self", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.EntersBattlefield, true, cardFilter: TriggerCardFilter.Self);
        var scope = ParsePlayerScope(validCard);
        if (validCard.Contains("Permanent.tapped", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.EntersBattlefield, false, scope: scope, cardFilter: TriggerCardFilter.TappedPermanent);
        if (validCard.Contains("Land.tapped", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.EntersBattlefield, false, scope: scope, cardFilter: TriggerCardFilter.TappedLand);
        if (validCard.Contains("Land.YouCtrl", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.Landfall, false, ownLand: true, scope: TriggerPlayerScope.You, cardFilter: TriggerCardFilter.Land);
        if (validCard.Contains("Land", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.EntersBattlefield, false, scope: scope, cardFilter: TriggerCardFilter.Land);
        if (validCard.Contains("Creature", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.EntersBattlefield, false, scope: scope, cardFilter: TriggerCardFilter.Creature);
        var subtype = new[] { "Plains", "Island", "Swamp", "Mountain", "Forest" }.FirstOrDefault(st => validCard.Contains(st, StringComparison.OrdinalIgnoreCase));
        return subtype is not null ? Base(TriggerKind.EntersBattlefield, false, scope: scope, cardFilter: TriggerCardFilter.Subtype, subtype: subtype) : null;
    }

    private static CompiledTrigger? MapChangesZoneAll(Dictionary<string, string> p)
    {
        var validCards = p.GetValueOrDefault("ValidCards", "");
        if (!p.GetValueOrDefault("Origin", "").Equals("Battlefield", StringComparison.OrdinalIgnoreCase)
            || !p.GetValueOrDefault("Destination", "").Equals("Graveyard", StringComparison.OrdinalIgnoreCase)
            || !validCards.Contains("Creature", StringComparison.OrdinalIgnoreCase)) return null;
        var filter = validCards.Contains("Other", StringComparison.OrdinalIgnoreCase) ? TriggerCardFilter.OtherCreature : TriggerCardFilter.Creature;
        return Base(TriggerKind.Dies, false, cardFilter: filter);
    }

    private static CompiledTrigger MapDrawn(Dictionary<string, string> p)
    {
        var validCard = p.GetValueOrDefault("ValidCard", "");
        var scope = validCard.Contains("Opp", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.Opponent
            : validCard.Contains("You", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.You : TriggerPlayerScope.Any;
        return Base(TriggerKind.CardDrawn, false, scope: scope) with
        {
            RequiresRedPermanentControlled = p.GetValueOrDefault("IsPresent", "").Contains("Red", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static CompiledTrigger MapSpellCast(Dictionary<string, string> p)
    {
        var validCard = p.GetValueOrDefault("ValidCard", "");
        if (validCard.Contains("Card.Self", StringComparison.OrdinalIgnoreCase))
            return Base(TriggerKind.SpellCast, true, scope: TriggerPlayerScope.You, cardFilter: TriggerCardFilter.Self);

        var activator = p.GetValueOrDefault("ValidActivatingPlayer", "");
        var scope = activator.Equals("You", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.You
            : activator.Equals("Opponent", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.Opponent : TriggerPlayerScope.Any;
        var isInstSorc = validCard.Contains("Instant", StringComparison.OrdinalIgnoreCase) || validCard.Contains("Sorcery", StringComparison.OrdinalIgnoreCase);
        var filter = isInstSorc ? TriggerCardFilter.InstantOrSorcery
            : validCard.Contains("nonCreature", StringComparison.OrdinalIgnoreCase) ? TriggerCardFilter.NonCreature : TriggerCardFilter.Any;
        return Base(TriggerKind.SpellCast, false, ownSpell: isInstSorc && scope == TriggerPlayerScope.You, scope: scope, cardFilter: filter) with
        {
            ExactSpellCountThisTurn = ParseExactCount(p.GetValueOrDefault("ActivatorThisTurnCast", "")),
            RequiresYourTurn = p.GetValueOrDefault("PlayerTurn", "").Equals("True", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static CompiledTrigger? MapPhase(Dictionary<string, string> p)
    {
        var phase = p.GetValueOrDefault("Phase", "");
        var scope = p.GetValueOrDefault("ValidPlayer", "").Equals("You", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.You : TriggerPlayerScope.Any;
        if (phase.Equals("Upkeep", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.Upkeep, true, scope: scope);
        if (phase.Equals("Main1", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.PrecombatMain, true, scope: scope);
        if (phase.Equals("BeginCombat", StringComparison.OrdinalIgnoreCase)) return Base(TriggerKind.BeginningOfCombat, true, scope: scope);
        return phase.Contains("End", StringComparison.OrdinalIgnoreCase) ? Base(TriggerKind.EndStep, true, scope: scope) : null;
    }

    private static CompiledTrigger MapSacrificed(Dictionary<string, string> p)
    {
        var validCard = p.GetValueOrDefault("ValidCard", "");
        var scope = p.GetValueOrDefault("ValidPlayer", "").Equals("You", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.You : ParsePlayerScope(validCard);
        var filter = validCard.Contains("!token", StringComparison.OrdinalIgnoreCase) ? TriggerCardFilter.NonTokenPermanent : TriggerCardFilter.Any;
        return Base(TriggerKind.Sacrificed, false, scope: scope, cardFilter: filter) with
        {
            RequiresYourTurn = p.GetValueOrDefault("PlayerTurn", "").Equals("True", StringComparison.OrdinalIgnoreCase)
        };
    }

    private static CompiledTrigger? MapDamageDone(Dictionary<string, string> p)
    {
        var validSource = p.GetValueOrDefault("ValidSource", "");
        var combatOnly = p.GetValueOrDefault("CombatDamage", "").Equals("True", StringComparison.OrdinalIgnoreCase);
        if (combatOnly && validSource.Contains("Card.Self", StringComparison.OrdinalIgnoreCase))
            return Base(TriggerKind.CombatDamageToPlayer, true, scope: TriggerPlayerScope.You) with { RequiresCombatDamage = true };
        return validSource.Contains("RedSource", StringComparison.OrdinalIgnoreCase)
            ? Base(TriggerKind.DamageDealt, false, scope: TriggerPlayerScope.You) with { RequiresRedSource = true }
            : null;
    }

    private static CompiledTrigger MapLifeLostAll(Dictionary<string, string> p) =>
        Base(TriggerKind.OpponentLostLife, false,
            scope: p.GetValueOrDefault("ValidPlayer", "").Contains("Opponent", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.Opponent : TriggerPlayerScope.Any) with
        {
            RequiresExactLifeLossOne = p.GetValueOrDefault("ValidAmountEach", "").Equals("EQ1", StringComparison.OrdinalIgnoreCase)
        };

    private static TriggerPlayerScope ParsePlayerScope(string raw) =>
        raw.Contains("YouCtrl", StringComparison.OrdinalIgnoreCase) || raw.Contains("YouOwn", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.You
        : raw.Contains("OppCtrl", StringComparison.OrdinalIgnoreCase) || raw.Contains("OppOwn", StringComparison.OrdinalIgnoreCase) ? TriggerPlayerScope.Opponent
        : TriggerPlayerScope.Any;

    private static int ParseExactCount(string raw) =>
        raw.StartsWith("EQ", StringComparison.OrdinalIgnoreCase) && int.TryParse(raw[2..], out var n) ? n : 0;

    private static CompiledTrigger Base(
        TriggerKind kind, bool selfOnly = true, bool ownLand = false, bool ownSpell = false,
        TriggerPlayerScope scope = TriggerPlayerScope.Any, TriggerCardFilter cardFilter = TriggerCardFilter.Any, string subtype = "") => new()
    {
        TriggerKey = string.Empty, Kind = kind, Label = string.Empty,
        SelfOnly = selfOnly, OwnLandOnly = ownLand, OwnInstantOrSorceryOnly = ownSpell,
        PlayerScope = scope, CardFilter = cardFilter, FilterSubtype = subtype
    };
}
