using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Scripting;

/// <summary>
/// Registro de respaldo en memoria para cartas traducidas desde scripts declarativos (Forge).
/// Los registros manuales en C# siempre tienen precedencia sobre este respaldo.
/// </summary>
public static class CompiledScriptRegistry
{
    private static readonly object Sync = new();
    private static Dictionary<string, SpellEffectDefinition> _spells = new(StringComparer.Ordinal);
    private static Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> _abilities = new(StringComparer.Ordinal);
    private static Dictionary<string, IReadOnlyList<TriggerDefinition>> _triggers = new(StringComparer.Ordinal);
    private static Dictionary<string, TriggerDefinition> _triggersByKey = new(StringComparer.Ordinal);

    public static int LoadedCount
    {
        get { lock (Sync) return _spells.Count + _abilities.Count + _triggers.Count; }
    }

    public static void Load(IEnumerable<CompiledCardScript> scripts)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        var spells = new Dictionary<string, SpellEffectDefinition>(StringComparer.Ordinal);
        var abilities = new Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>>(StringComparer.Ordinal);
        var triggers = new Dictionary<string, IReadOnlyList<TriggerDefinition>>(StringComparer.Ordinal);
        var triggersByKey = new Dictionary<string, TriggerDefinition>(StringComparer.Ordinal);

        foreach (var script in scripts)
        {
            var key = CardNameNormalizer.Fold(script.CardName);
            if (string.IsNullOrEmpty(key)) continue;

            if (script.SpellSteps.Count > 0) spells[key] = BuildSpellDef(script);
            if (script.ActivatedAbilities.Count > 0) abilities[key] = BuildAbilities(script);
            if (script.Triggers.Count > 0)
            {
                var list = BuildTriggers(script);
                triggers[key] = list;
                foreach (var t in list) triggersByKey[t.TriggerKey] = t;
            }
        }

        lock (Sync)
        {
            _spells = spells;
            _abilities = abilities;
            _triggers = triggers;
            _triggersByKey = triggersByKey;
        }
    }

    public static void Clear() => Load([]);

    public static SpellEffectDefinition? TryGetSpellDefinition(string cardName)
    {
        var key = CardNameNormalizer.Fold(cardName);
        lock (Sync) return _spells.TryGetValue(key, out var def) ? def : null;
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> GetActivatedAbilities(string cardName)
    {
        var key = CardNameNormalizer.Fold(cardName);
        lock (Sync) return _abilities.TryGetValue(key, out var list) ? list : [];
    }

    public static IReadOnlyList<TriggerDefinition> GetTriggers(string cardName)
    {
        var key = CardNameNormalizer.Fold(cardName);
        lock (Sync) return _triggers.TryGetValue(key, out var list) ? list : [];
    }

    public static TriggerDefinition? FindTriggerByKey(string triggerKey)
    {
        lock (Sync) return _triggersByKey.TryGetValue(triggerKey, out var def) ? def : null;
    }

    private static SpellEffectDefinition BuildSpellDef(CompiledCardScript script)
    {
        var primary = script.SpellSteps[0];
        return new SpellEffectDefinition(
            primary.TargetKind,
            primary.TargetPrompt,
            (s, i, e) => ScriptStepExecutor.ExecuteSteps(s, i, script.CardName, script.SpellSteps, e));
    }

    private static IReadOnlyList<ActivatedAbilityDefinition> BuildAbilities(CompiledCardScript script) =>
        script.ActivatedAbilities.Select((ab, idx) => new ActivatedAbilityDefinition(
            idx,
            ab.Label,
            ManaCost: ab.ManaCost,
            RequiresTap: ab.RequiresTap,
            SacrificeSelf: ab.SacrificeSelf,
            LifeCost: ab.LifeCost,
            IsManaAbility: ab.IsManaAbility,
            TargetKind: ab.TargetKind,
            Resolve: (s, i, _, e) => ScriptStepExecutor.ExecuteSteps(s, i, script.CardName, ab.Steps, e)))
        .ToArray();

    private static IReadOnlyList<TriggerDefinition> BuildTriggers(CompiledCardScript script) =>
        script.Triggers.Select(t => new TriggerDefinition(
            t.TriggerKey,
            t.Kind,
            t.Label,
            BuildTriggerMatcher(t),
            (s, i, e) => ScriptStepExecutor.ExecuteSteps(s, i, script.CardName, t.Steps, e)))
        .ToArray();

    private static Func<GameState, CardInstance, GameEvent, bool> BuildTriggerMatcher(CompiledTrigger t) => t.Kind switch
    {
        TriggerKind.EntersBattlefield => (_, self, ev) =>
            ev is PermanentEnteredBattlefieldEvent pe && (!t.SelfOnly || pe.PermanentId == self.InstanceId),
        TriggerKind.Dies => (_, self, ev) =>
            ev is ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } zc && (!t.SelfOnly || zc.CardInstanceId == self.InstanceId),
        TriggerKind.Landfall => (s, self, ev) =>
            ev is PermanentEnteredBattlefieldEvent pe && pe.ControllerId == self.ControllerId && CardFaceHelper.IsLand(s.GetCard(pe.PermanentId)),
        TriggerKind.SpellCast => (s, self, ev) =>
            ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
            && (!t.OwnInstantOrSorceryOnly || CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition)),
        TriggerKind.Attacks => (_, self, ev) =>
            ev is AttackersDeclaredEvent ad && ad.AttackerToDefenderMap.ContainsKey(self.InstanceId),
        TriggerKind.Upkeep => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.Upkeep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
        TriggerKind.EndStep => (s, self, ev) =>
            ev is PhaseChangedEvent { Step: TurnStep.EndStep } && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId,
        _ => (_, _, _) => false
    };
}
