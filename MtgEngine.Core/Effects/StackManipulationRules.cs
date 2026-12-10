using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Primitivos declarativos de manipulación de la pila: redirección de objetivos (CR 115.7),
/// copia de hechizos/habilidades en pila y copias retardadas para el próximo hechizo del turno.
/// </summary>
public static class StackManipulationRules
{
    public static bool TryGetDualCastingAbility(GameState state, CardInstance creature, int abilityIndex, out ActivatedAbilityDefinition ability)
    {
        ability = null!;
        var hasAura = creature.Attachments.Any(id =>
            state.Cards.TryGetValue(id, out var att) && att.CurrentZone == Zone.Battlefield
            && att.Definition.Name.Equals("Dual Casting", StringComparison.OrdinalIgnoreCase));
        if (!hasAura) return false;

        ability = new ActivatedAbilityDefinition(
            abilityIndex, "{R}, {T}: Copiar instantáneo o conjuro que controles en la pila",
            ManaCost: "{R}", RequiresTap: true, TargetKind: TargetKind.SpellOnStack,
            Resolve: (s, i, _, e) =>
            {
                if (i.TargetIds.Count == 0) return;
                var target = s.Stack.FirstOrDefault(st => st.StackItemId == i.TargetIds[0]);
                if (target is not null && target.ControllerId == i.ControllerId && RequireInstantOrSorceryOnStack(s, i.ControllerId, target.StackItemId) is null)
                    CopySpellOnStack(s, i.ControllerId, target.StackItemId, "Dual Casting", e);
            });
        return true;
    }

    public static void ConsumePendingSpellCopies(GameState state, StackItem originalSpell, List<GameEvent> events)
    {
        if (originalSpell.IsCopy) return;
        if (!CardTypeHelper.IsInstantOrSorcery(state.GetCard(originalSpell.SourceInstanceId).Definition)) return;

        var player = state.GetPlayer(originalSpell.ControllerId);
        var count = player.PendingNextSpellCopiesThisTurn;
        player.PendingNextSpellCopiesThisTurn = 0;
        for (var i = 0; i < count; i++)
            CopySpellOnStack(state, player.PlayerId, originalSpell.StackItemId, "Copia retardada", events, allowNewTargetChoice: true);

        for (var i = 0; i < state.BonusRoundCountThisTurn; i++)
            CopySpellOnStack(state, player.PlayerId, originalSpell.StackItemId, "Bonus Round", events, allowNewTargetChoice: true);
    }

    public static void ConsumePendingLoyaltyCopies(GameState state, StackItem originalAbility, List<GameEvent> events)
    {
        var player = state.GetPlayer(originalAbility.ControllerId);
        if (player.PendingNextSpellCopiesThisTurn <= 0 || originalAbility.IsCopy) return;
        if (!CardFaceHelper.IsPlaneswalker(state.GetCard(originalAbility.SourceInstanceId))) return;

        var count = player.PendingNextSpellCopiesThisTurn;
        player.PendingNextSpellCopiesThisTurn = 0;
        for (var i = 0; i < count; i++)
        {
            var copy = originalAbility with { StackItemId = state.AllocateStackItemId(), IsCopy = true, DisplayLabel = $"{originalAbility.DisplayLabel} (Copia)" };
            state.Stack.Add(copy);
            events.Add(new AbilityActivatedEvent(copy.StackItemId, copy.SourceInstanceId, copy.ControllerId, copy.DisplayLabel ?? "Copia", copy.TargetIds));
        }
    }

    public static void ApplyRedirectTarget(GameState state, PendingTargetChoice choice, int newTargetId)
    {
        var idx = state.Stack.FindIndex(s => s.StackItemId == choice.Amount);
        if (idx < 0) return;
        state.Stack[idx] = state.Stack[idx] with { TargetIds = [newTargetId] };
    }

    public static StackItem? CopySpellOnStack(
        GameState state, int controllerId, int targetStackItemId, string sourceName, List<GameEvent> events, bool allowNewTargetChoice = true)
    {
        var original = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackItemId);
        if (original is null || !original.IsSpell) return null;

        var card = state.GetCard(original.SourceInstanceId);
        var copy = original with
        {
            StackItemId = state.AllocateStackItemId(),
            ControllerId = controllerId,
            IsCopy = true,
            DisplayLabel = $"{card.Definition.Name} (Copia {sourceName})"
        };
        state.Stack.Add(copy);
        events.Add(new SpellPutOnStackEvent(copy.StackItemId, card.InstanceId, controllerId, copy.TargetIds, Zone.Stack, NoManaSpent: true));

        if (allowNewTargetChoice && copy.TargetIds.Count == 1)
            QueueRedirect(state, controllerId, copy.StackItemId, $"Copia de {card.Definition.Name}", events, isOptional: true);
        return copy;
    }

    public static void QueueRedirect(
        GameState state, int chooserId, int stackItemId, string sourceName, List<GameEvent> events, bool isOptional = false)
    {
        var item = state.Stack.FirstOrDefault(s => s.StackItemId == stackItemId);
        if (item is null || item.TargetIds.Count != 1) return;

        var targetKind = ResolveStackItemTargetKind(state, item);
        if (targetKind == TargetKind.None) return;

        var currentTarget = item.TargetIds[0];
        Func<int, bool>? filter = isOptional ? null : id => id != currentTarget;
        TargetChoiceManager.Queue(
            state, chooserId, item.SourceInstanceId, sourceName,
            isOptional ? "Puedes elegir un nuevo objetivo para la copia" : "Elige el nuevo objetivo para el hechizo o habilidad",
            targetKind, TargetChoiceEffectKind.RedirectStackTarget, stackItemId, isOptional, events,
            playerFilter: filter, cardFilter: filter);
    }

    internal static TargetKind ResolveStackItemTargetKind(GameState state, StackItem item)
    {
        var card = state.GetCard(item.SourceInstanceId);
        if (item.IsSpell)
        {
            var def = SpellEffectRegistry.GetDefinition(card.Definition.Name);
            if (def?.Modes is { Count: > 0 } modes && item.SelectedModes.Count > 0)
                return modes[item.SelectedModes[0]].TargetKind;
            return def?.TargetKind ?? TargetKind.None;
        }

        return item.AbilityIndex is int idx ? ActivatedAbilityRegistry.GetAbility(state, card, idx)?.TargetKind ?? TargetKind.None : TargetKind.None;
    }

    internal static string? RequireInstantOrSorceryOnStack(GameState state, int _, int stackId) =>
        state.Stack.FirstOrDefault(s => s.StackItemId == stackId && s.IsSpell) is { } st
        && CardTypeHelper.IsInstantOrSorcery(state.GetCard(st.SourceInstanceId).Definition)
            ? null : "Debes elegir un instantáneo o conjuro en la pila.";
}
