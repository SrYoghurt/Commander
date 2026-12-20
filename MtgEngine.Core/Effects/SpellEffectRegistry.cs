using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.Scripting;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro centralizado de efectos Nivel 1–3 por nombre de carta sin cadenas de switch.
/// </summary>
public static partial class SpellEffectRegistry
{
    private static readonly Dictionary<string, SpellEffectDefinition> Registry = BuildRegistry();
    private static readonly Dictionary<string, SpellEffectDefinition> NormalizedRegistry = RegistryNameIndex.Build(Registry);

    public static bool HasManualDefinition(string cardName) =>
        RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, cardName, out _);

    public static SpellEffectDefinition? GetDefinition(string cardName) =>
        RegistryNameIndex.TryGetValue(Registry, NormalizedRegistry, cardName, out var def)
            ? def
            : CompiledScriptRegistry.TryGetSpellDefinition(cardName);

    public static TargetKind GetTargetKind(string cardName) =>
        GetDefinition(cardName)?.TargetKind ?? TargetKind.None;

    public static string GetTargetPrompt(string cardName) =>
        GetDefinition(cardName)?.TargetPrompt ?? string.Empty;

    public static bool TryResolve(GameState state, StackItem item, string cardName, List<GameEvent> events)
    {
        var def = GetDefinition(cardName);
        if (def is null)
        {
            return false;
        }

        if (def.Modes is { Count: > 0 } modes)
        {
            ResolveModalSpell(state, item, cardName, modes, events);
            return true;
        }

        var usesGiftSlots = item.CastOption == CastOptionKind.Gift && def.GiftTargetSlots is { Count: > 0 };
        if (item.CastOption != CastOptionKind.Overload && def.TargetSlots is null && !usesGiftSlots)
        {
            var effKind = item.CastOption == CastOptionKind.Kicker && def.KickedTargetKind is TargetKind kk ? kk : def.TargetKind;
            if (effKind != TargetKind.None &&
                (item.TargetIds.Count == 0 || !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, effKind, item.TargetIds[0])))
            {
                events.Add(new SpellFizzledEvent(item.StackItemId, item.SourceInstanceId, cardName));
                return true;
            }
        }

        def.Resolve(state, item, events);
        return true;
    }

    private static void ResolveModalSpell(
        GameState state, StackItem item, string cardName, IReadOnlyList<SpellModeDefinition> modes, List<GameEvent> events)
    {
        var cursor = 0;
        var targetedModes = 0;
        var resolvedModes = 0;
        foreach (var modeIdx in item.SelectedModes)
        {
            if (modeIdx < 0 || modeIdx >= modes.Count) continue;
            var mode = modes[modeIdx];
            if (mode.TargetKind == TargetKind.None)
            {
                mode.Resolve(state, item, events);
                resolvedModes++;
                continue;
            }

            targetedModes++;
            if (cursor >= item.TargetIds.Count) continue;
            var tid = item.TargetIds[cursor++];
            if (!SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, mode.TargetKind, tid)) continue;
            mode.Resolve(state, item with { TargetIds = [tid] }, events);
            resolvedModes++;
        }

        if (targetedModes > 0 && resolvedModes == 0)
        {
            events.Add(new SpellFizzledEvent(item.StackItemId, item.SourceInstanceId, cardName));
        }
    }

    private static Dictionary<string, SpellEffectDefinition> BuildRegistry()
    {
        var map = new Dictionary<string, SpellEffectDefinition>(StringComparer.OrdinalIgnoreCase);
        RegisterRampAndMana(map);
        RegisterDrawAndGraveyard(map);
        RegisterInteractionAndWipes(map);
        DeckInteractionSpellRegistry.Register(map);
        ModalSpellRegistry.Register(map);
        TutorSpellRegistry.Register(map);
        LibrarySearchSpellRegistry.Register(map);
        GiftSpellRegistry.Register(map);
        StackManipulationSpellRegistry.RegisterSpells(map);
        return NewDeckSpellRegistry.Register(map);
    }

    private static SpellEffectDefinition NoTarget(
        Action<GameState, StackItem, List<GameEvent>> resolve,
        Func<GameState, int, int, string?>? extraCastCheck = null) =>
        new(TargetKind.None, string.Empty, resolve, ExtraCastCheck: extraCastCheck);

    private static SpellEffectDefinition DiscardCostSpell(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve, ExtraCastCheck: SpellCastRules.RequireOtherCardInHand, AdditionalCost: SpellAdditionalCostKind.DiscardCard);

    private static SpellEffectDefinition Target(
        TargetKind kind,
        string prompt,
        Action<GameState, StackItem, List<GameEvent>> resolve,
        Func<GameState, int, int, string?>? extraTargetCheck = null) =>
        new(kind, prompt, resolve, ExtraTargetCheck: extraTargetCheck);
}
