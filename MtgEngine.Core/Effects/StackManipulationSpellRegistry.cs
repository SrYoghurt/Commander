using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de hechizos y disparadores de redirección en pila y copia de hechizos.
/// </summary>
internal static class StackManipulationSpellRegistry
{
    public static void RegisterSpells(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Bolt Bend"] = new(TargetKind.SpellOnStack, "Elige hechizo o habilidad en pila con 1 objetivo",
            (s, i, e) => StackManipulationRules.QueueRedirect(s, i.ControllerId, i.TargetIds[0], "Bolt Bend", e),
            ExtraTargetCheck: RequireSingleTargetStackObject);

        map["Imp's Mischief"] = new(TargetKind.SpellOnStack, "Elige hechizo en pila con 1 objetivo",
            ResolveImpsMischief, ExtraTargetCheck: RequireSingleTargetSpell);

        map["Untimely Malfunction"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes:
        [
            new("Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo",
                (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new("Cambiar objetivo de hechizo o habilidad con 1 objetivo", TargetKind.SpellOnStack, "Elige hechizo o habilidad en pila",
                (s, i, e) => StackManipulationRules.QueueRedirect(s, i.ControllerId, i.TargetIds[0], "Untimely Malfunction", e),
                ExtraTargetCheck: RequireSingleTargetStackObject),
            new("1 o 2 criaturas no pueden bloquear este turno", TargetKind.Creature, "Elige criatura que no podrá bloquear",
                (s, i, _) => { foreach (var tid in i.TargetIds) if (s.Cards.TryGetValue(tid, out var c)) c.CantBlockThisTurn = true; })
        ]);

        map["Chef's Kiss"] = new(TargetKind.SpellOnStack, "Elige hechizo en pila con 1 objetivo permanente o jugador",
            ResolveChefsKiss, ExtraTargetCheck: RequireSingleTargetSpell);

        map["Reverberate"] = new(TargetKind.SpellOnStack, "Elige instantáneo o conjuro en la pila",
            (s, i, e) => StackManipulationRules.CopySpellOnStack(s, i.ControllerId, i.TargetIds[0], "Reverberate", e),
            ExtraTargetCheck: StackManipulationRules.RequireInstantOrSorceryOnStack);

        map["Repeated Reverberation"] = new(TargetKind.None, string.Empty,
            (s, i, _) => s.GetPlayer(i.ControllerId).PendingNextSpellCopiesThisTurn += 2);

        map["Fury Storm"] = new(TargetKind.SpellOnStack, "Elige instantáneo o conjuro en la pila",
            (s, i, e) => StackManipulationRules.CopySpellOnStack(s, i.ControllerId, i.TargetIds[0], "Fury Storm", e),
            ExtraTargetCheck: StackManipulationRules.RequireInstantOrSorceryOnStack);
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Dualcaster Mage"] =
        [
            new TriggerDefinition("dualcaster_etb", TriggerKind.EntersBattlefield, "ETB: copiar instantáneo o conjuro en pila",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                ResolveDualcasterEtb)
        ];

        map["Fury Storm"] =
        [
            new TriggerDefinition("fury_storm_cast", TriggerKind.SpellCast, "Al lanzar: copiar por cada casteo de comandante",
                (_, self, ev) => ev is SpellPutOnStackEvent sp && sp.CardInstanceId == self.InstanceId,
                ResolveFuryStormCastTrigger)
        ];

        map["Mercurial Spelldancer"] =
        [
            new TriggerDefinition("spelldancer_oil", TriggerKind.SpellCast, "Hechizo no-criatura: +1 contador Oil",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && !CardTypeHelper.IsCreature(s.GetCard(sp.CardInstanceId).Definition),
                (s, i, e) => PermanentLifecycleHelper.AddCounters(s.GetCard(i.SourceInstanceId), i.ControllerId, CounterType.Oil, 1, e)),
            new TriggerDefinition("spelldancer_dmg", TriggerKind.CombatDamageToPlayer, "Daño de combate: quitar 2 Oil para copiar próximo hechizo",
                (_, self, ev) => ev is DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } dd
                    && dd.SourceId == self.InstanceId
                    && self.Counters.GetValueOrDefault(CounterType.Oil, 0) >= 2,
                (s, i, _) =>
                {
                    var card = s.GetCard(i.SourceInstanceId);
                    if (card.Counters.GetValueOrDefault(CounterType.Oil, 0) < 2) return;
                    card.Counters[CounterType.Oil] -= 2;
                    s.GetPlayer(i.ControllerId).PendingNextSpellCopiesThisTurn++;
                })
        ];

        map["Zada, Hedron Grinder"] =
        [
            new TriggerDefinition("zada_copy", TriggerKind.SpellCast, "Hechizo apunta solo a Zada: copiar para cada otra criatura",
                (s, self, ev) => ev is SpellPutOnStackEvent sp && sp.ControllerId == self.ControllerId
                    && sp.TargetIds.Count == 1 && sp.TargetIds[0] == self.InstanceId
                    && CardTypeHelper.IsInstantOrSorcery(s.GetCard(sp.CardInstanceId).Definition),
                ResolveZadaCopyTrigger)
        ];
    }

    private static void ResolveImpsMischief(GameState state, StackItem item, List<GameEvent> events)
    {
        var targetSpell = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (targetSpell is null) return;
        var mv = (int)state.GetCard(targetSpell.SourceInstanceId).Definition.ManaValue;
        StackManipulationRules.QueueRedirect(state, item.ControllerId, targetSpell.StackItemId, "Imp's Mischief", events);
        if (mv > 0) ResourceEffectHandlers.AdjustLife(state.GetPlayer(item.ControllerId), -mv, events);
    }

    private static void ResolveChefsKiss(GameState state, StackItem item, List<GameEvent> events)
    {
        var idx = state.Stack.FindIndex(s => s.StackItemId == item.TargetIds[0]);
        if (idx < 0) return;

        var taken = state.Stack[idx] with { ControllerId = item.ControllerId };
        state.Stack[idx] = taken;
        var copy = StackManipulationRules.CopySpellOnStack(state, item.ControllerId, taken.StackItemId, "Chef's Kiss", events, allowNewTargetChoice: false);
        var kind = StackManipulationRules.ResolveStackItemTargetKind(state, taken);
        if (kind == TargetKind.None) return;

        var candidates = CollectLegalNonOwnTargets(state, item.ControllerId, kind);
        if (candidates.Count == 0) return;
        state.Stack[idx] = taken with { TargetIds = [candidates[Random.Shared.Next(candidates.Count)]] };
        if (copy is not null)
        {
            var copyIdx = state.Stack.FindIndex(s => s.StackItemId == copy.StackItemId);
            if (copyIdx >= 0) state.Stack[copyIdx] = copy with { TargetIds = [candidates[Random.Shared.Next(candidates.Count)]] };
        }
    }

    private static List<int> CollectLegalNonOwnTargets(GameState state, int casterId, TargetKind kind)
    {
        var list = new List<int>();
        if (kind is TargetKind.Player or TargetKind.CreatureOrPlayer)
            list.AddRange(state.Players.Where(p => !p.HasLost && p.PlayerId != casterId).Select(p => p.PlayerId));
        if (kind != TargetKind.Player)
        {
            var permKind = kind == TargetKind.CreatureOrPlayer ? TargetKind.CreatureOrPlaneswalker : kind;
            list.AddRange(state.Battlefield.Where(id =>
                state.GetCard(id).ControllerId != casterId && SpellTargetValidator.IsTargetStillLegal(state, casterId, permKind, id)));
        }
        return list;
    }

    private static void ResolveDualcasterEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        var candidate = state.Stack.LastOrDefault(s => s.IsSpell && CardTypeHelper.IsInstantOrSorcery(state.GetCard(s.SourceInstanceId).Definition));
        if (candidate is not null) StackManipulationRules.CopySpellOnStack(state, item.ControllerId, candidate.StackItemId, "Dualcaster Mage", events);
    }

    private static void ResolveFuryStormCastTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        var stormCount = state.GetPlayer(item.ControllerId).CommanderCastCount.Values.Sum();
        var original = state.Stack.FirstOrDefault(s => s.SourceInstanceId == item.SourceInstanceId && s.IsSpell && !s.IsCopy);
        if (original is null) return;
        for (var i = 0; i < stormCount; i++)
            StackManipulationRules.CopySpellOnStack(state, item.ControllerId, original.StackItemId, "Fury Storm", events, allowNewTargetChoice: true);
    }

    private static void ResolveZadaCopyTrigger(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var original = state.Stack.FirstOrDefault(s => s.StackItemId == item.TargetIds[0]);
        if (original is null) return;
        var kind = StackManipulationRules.ResolveStackItemTargetKind(state, original);
        var card = state.GetCard(original.SourceInstanceId);

        foreach (var id in state.Battlefield.ToArray())
        {
            if (id == item.SourceInstanceId || state.GetCard(id).ControllerId != item.ControllerId) continue;
            if (!CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id))) continue;
            if (kind != TargetKind.None && !SpellTargetValidator.IsTargetStillLegal(state, item.ControllerId, kind, id)) continue;
            var copy = original with { StackItemId = state.AllocateStackItemId(), IsCopy = true, TargetIds = [id], DisplayLabel = $"{card.Definition.Name} (Copia Zada)" };
            state.Stack.Add(copy);
            events.Add(new SpellPutOnStackEvent(copy.StackItemId, card.InstanceId, item.ControllerId, copy.TargetIds, Zone.Stack, NoManaSpent: true));
        }
    }

    private static string? RequireSingleTargetStackObject(GameState state, int _, int stackId) =>
        state.Stack.FirstOrDefault(s => s.StackItemId == stackId)?.TargetIds.Count == 1 ? null : "Requiere un hechizo o habilidad en pila con exactamente 1 objetivo.";

    private static string? RequireSingleTargetSpell(GameState state, int _, int stackId) =>
        state.Stack.FirstOrDefault(s => s.StackItemId == stackId && s.IsSpell)?.TargetIds.Count == 1 ? null : "Requiere un hechizo en pila con exactamente 1 objetivo.";
}
