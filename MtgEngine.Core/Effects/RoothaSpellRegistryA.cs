using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Hechizos modales, daño, copia y robo de cierre para rootha_casino mage.txt (bloque A).
/// </summary>
internal static class RoothaSpellRegistryA
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Ashling's Command"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, AllowMultipleModes: true, Modes:
        [
            new("Crear copia ficha de Elemental propio objetivo", TargetKind.Creature, "Elige Elemental propio objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var c) && c.CurrentZone == Zone.Battlefield) ResourceEffectHandlers.CreateTokenCopies(s, i.ControllerId, c, 1, e); }),
            new("Jugador objetivo roba 2 cartas", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0) ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 2, 0, e); }),
            new("2 daño a cada criatura que controla jugador objetivo", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0) DamagePlayerCreatures(s, i.SourceInstanceId, i.TargetIds[0], 2, e); }),
            new("Jugador objetivo crea 2 Treasures", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0) ResourceEffectHandlers.CreateTokens(s, i.TargetIds[0], 2, "Treasure", 0, 0, e, "Artifact Token — Treasure"); })
        ]);

        map["Flame of Anor"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, AllowTwoModesIfControlsWizard: true, Modes:
        [
            new("Jugador objetivo roba 2 cartas", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0) ResourceEffectHandlers.DrawCards(s, i.TargetIds[0], 2, 0, e); }),
            new("Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo",
                (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new("5 daño a criatura objetivo", TargetKind.Creature, "Elige criatura objetivo",
                (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 5, e))
        ]);

        map["Prismari Charm"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes:
        [
            new("Surveil 2, luego robar 1", TargetKind.None, string.Empty,
                (s, i, e) => { CardChoiceManager.QueueSurveil(s, i.ControllerId, "Prismari Charm", 2, e); ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 0, e); }),
            new("1 daño a objetivo", TargetKind.CreatureOrPlayer, "Elige objetivo para 1 daño",
                (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 1, e)),
            new("Devolver permanente no tierra objetivo a la mano", TargetKind.NonlandPermanent, "Elige permanente no tierra objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var c) && c.CurrentZone == Zone.Battlefield) { s.MoveCardZone(c.InstanceId, Zone.Hand); e.Add(new ZoneChangedEvent(c.InstanceId, Zone.Battlefield, Zone.Hand)); } })
        ]);

        map["Prismari Command"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, AllowMultipleModes: true, Modes:
        [
            new("2 daño a cualquier objetivo", TargetKind.CreatureOrPlayer, "Elige cualquier objetivo",
                (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 2, e)),
            new("Jugador objetivo roba 2 y descarta 2", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) =>
                {
                    if (i.TargetIds.Count == 0) return;
                    var pid = i.TargetIds[0];
                    ResourceEffectHandlers.DrawCards(s, pid, 2, 0, e);
                    var cnt = Math.Min(2, s.GetPlayer(pid).Hand.Count);
                    if (cnt > 0) CardChoiceManager.Queue(s, pid, "Prismari Command", $"Descarta {cnt} carta(s)", Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard, cnt, cnt, e);
                }),
            new("Jugador objetivo crea 1 Treasure", TargetKind.Player, "Elige jugador objetivo",
                (s, i, e) => { if (i.TargetIds.Count > 0) ResourceEffectHandlers.CreateToken(s, i.TargetIds[0], "Treasure", 0, 0, e, "Artifact Token — Treasure"); }),
            new("Destruir artefacto objetivo", TargetKind.Artifact, "Elige artefacto objetivo",
                (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))
        ]);

        map["Blatant Thievery"] = new(TargetKind.None, string.Empty, ResolveBlatantThievery);
        map["Expressive Iteration"] = new(TargetKind.None, string.Empty, RoothaSpellRegistryB.ResolveExpressiveIteration);
        map["Flow State"] = new(TargetKind.None, string.Empty, RoothaSpellRegistryB.ResolveFlowState);
        map["Furygale Flocking"] = new(TargetKind.None, string.Empty, ResolveFurygaleFlocking);
        map["Mana Sculpt"] = new(TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila", ResolveManaSculpt);
        map["Reality Shift"] = new(TargetKind.Creature, "Elige criatura objetivo para exiliar", ResolveRealityShift);
        map["Relentless Assault"] = new(TargetKind.None, string.Empty, ResolveRelentlessAssault);
        map["Rite of Replication"] = new(TargetKind.Creature, "Elige criatura objetivo para copiar", ResolveRiteOfReplication);
        map["Treasure Cruise"] = new(TargetKind.None, string.Empty, (s, i, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 3, 0, e), AdditionalCost: SpellAdditionalCostKind.Delve);

        map["Volcanic Salvo"] = new(TargetKind.None, string.Empty, ResolveVolcanicSalvo, TargetSlots:
        [
            new(TargetKind.CreatureOrPlaneswalker, "Elige primera criatura o planeswalker objetivo"),
            new(TargetKind.CreatureOrPlaneswalker, "Elige segunda criatura o planeswalker objetivo")
        ]);

        map["Volcanic Vision"] = new(TargetKind.CardInGraveyard, "Elige instantáneo o conjuro de tu cementerio",
            ResolveVolcanicVision,
            ExtraTargetCheck: (s, casterId, tid) => s.Cards.TryGetValue(tid, out var c) && c.OwnerId == casterId && CardTypeHelper.IsInstantOrSorcery(c.Definition)
                ? null : "El objetivo debe ser un instantáneo o conjuro en tu cementerio.",
            ExileOnResolve: true);

        RoothaSpellRegistryB.Register(map);
    }

    private static void DamagePlayerCreatures(GameState state, int sourceId, int playerId, int dmg, List<GameEvent> events)
    {
        var source = state.Cards.GetValueOrDefault(sourceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var c = state.GetCard(id);
            if (c.ControllerId != playerId || !CardCharacteristicEvaluator.IsCreature(state, c)) continue;
            var finalDmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, playerId, dmg, false);
            c.DamageMarked += finalDmg;
            events.Add(new DamageDealtEvent(sourceId, id, finalDmg, false, false));
        }
    }

    private static void ResolveBlatantThievery(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            var perms = state.Battlefield.Where(id => state.GetCard(id).ControllerId == opp.PlayerId).ToArray();
            if (perms.Length == 0) continue;
            CardChoiceManager.Queue(state, item.ControllerId, "Blatant Thievery",
                $"Elige un permanente de {opp.Name} para tomar su control",
                Zone.Battlefield, CardChoiceScope.AnyPlayer, new CardChoiceFilter(IncludeCardIds: perms, OnlyIncludedIds: true),
                CardChoiceOperation.SelectOnly, 1, 1, events,
                new CardChoiceContinuation(RoothaSpellRegistryB.BlatantStealKey, item.ControllerId, []));
        }
    }

    private static void ResolveFurygaleFlocking(GameState state, StackItem item, List<GameEvent> events)
    {
        var opponents = state.Players.Count(p => p.PlayerId != item.ControllerId && !p.HasLost);
        var before = state.Battlefield.Count;
        for (var i = 0; i < opponents * 2; i++)
            ResourceEffectHandlers.CreateToken(state, item.ControllerId, "Elemental", 3, 3, events,
                "Creature Token — Elemental", colors: ["U", "R"], keywords: ["Flying"]);
        foreach (var id in state.Battlefield.Skip(before))
        {
            var tok = state.GetCard(id);
            tok.UntilEndOfTurnKeywords.Add("Haste");
            tok.HasSummoningSickness = false;
        }
    }

    private static void ResolveManaSculpt(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0) return;
        var target = state.Stack.FirstOrDefault(x => x.StackItemId == item.TargetIds[0] && x.IsSpell);
        if (target is null) return;
        var spent = target.ManaSpent > 0 ? target.ManaSpent : (int)state.GetCard(target.SourceInstanceId).Definition.ManaValue;
        InteractionEffectHandlers.CounterTargetSpell(state, item, 0, events);
        var controlsWizard = state.Battlefield.Any(id =>
            state.GetCard(id).ControllerId == item.ControllerId
            && CardCharacteristicEvaluator.GetEffectiveSubtypes(state, state.GetCard(id)).Any(st => st.Equals("Wizard", StringComparison.OrdinalIgnoreCase)));
        if (controlsWizard && spent > 0)
            state.GetPlayer(item.ControllerId).PendingManaDrainColorless += spent;
    }

    private static void ResolveRealityShift(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        var victimControllerId = target.ControllerId;
        state.MoveCardZone(target.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Exile));
        var lib = state.GetPlayer(victimControllerId).Library;
        if (lib.Count == 0) return;
        var top = state.GetCard(lib[^1]);
        state.MoveCardZone(top.InstanceId, Zone.Battlefield);
        top.ControllerId = victimControllerId;
        top.IsFaceDownManifest = true;
        top.HasSummoningSickness = true;
        events.Add(new ZoneChangedEvent(top.InstanceId, Zone.Library, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(top.InstanceId, "Manifested Creature", victimControllerId, false));
    }

    private static void ResolveRelentlessAssault(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var id in state.Battlefield)
        {
            var c = state.GetCard(id);
            if (c.ControllerId == item.ControllerId && c.TimesAttackedThisTurn > 0 && c.IsTapped)
            {
                c.IsTapped = false;
                events.Add(new PermanentTappedEvent(id, false));
            }
        }
        state.ExtraCombatPhasesAfterMain++;
    }

    private static void ResolveRiteOfReplication(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        var count = item.CastOption == CastOptionKind.Kicker && item.KickerCount > 0 ? 5 : 1;
        ResourceEffectHandlers.CreateTokenCopies(state, item.ControllerId, target, count, events);
    }

    private static void ResolveVolcanicSalvo(GameState state, StackItem item, List<GameEvent> events)
    {
        foreach (var tid in item.TargetIds)
            InteractionEffectHandlers.DamageTarget(state, item with { TargetIds = [tid] }, 6, events);
    }

    private static void ResolveVolcanicVision(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var gyCard)
            || gyCard.CurrentZone != Zone.Graveyard) return;
        var dmg = (int)gyCard.Definition.ManaValue;
        state.MoveCardZone(gyCard.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(gyCard.InstanceId, Zone.Graveyard, Zone.Hand));
        if (dmg <= 0) return;
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
            DamagePlayerCreatures(state, item.SourceInstanceId, opp.PlayerId, dmg, events);
    }
}
