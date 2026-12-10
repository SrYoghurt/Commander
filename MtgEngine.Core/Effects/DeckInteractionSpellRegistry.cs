using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro modular de instantáneos y conjuros adicionales de los mazos del grupo.
/// </summary>
internal static class DeckInteractionSpellRegistry
{
    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        map["Heroic Intervention"] = NoTarget((s, i, _) =>
        {
            foreach (var id in s.Battlefield)
            {
                var c = s.GetCard(id);
                if (c.ControllerId != i.ControllerId) continue;
                c.UntilEndOfTurnKeywords.Add("Hexproof");
                c.UntilEndOfTurnKeywords.Add("Indestructible");
            }
        });

        map["Overprotect"] = new(TargetKind.ControlledCreature, "Elige criatura controlada", (s, i, _) =>
        {
            if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var t) || t.CurrentZone != Zone.Battlefield) return;
            t.UntilEndOfTurnPowerBonus += 3;
            t.UntilEndOfTurnToughnessBonus += 3;
            t.UntilEndOfTurnKeywords.Add("Trample");
            t.UntilEndOfTurnKeywords.Add("Hexproof");
            t.UntilEndOfTurnKeywords.Add("Indestructible");
        });

        map["Take Out the Trash"] = new(TargetKind.CreatureOrPlayer, "Elige criatura o jugador", (s, i, e) => InteractionEffectHandlers.DamageTarget(s, i, 3, e));
        // P-21: cubre destrucción de artefacto con objetivo y mediante Overload en Multiverse Reforged.
        map["Vandalblast"] = new(TargetKind.Artifact, "Elige un artefacto que no controles", (s, i, e) =>
        {
            if (i.CastOption != CastOptionKind.Overload)
            {
                InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e);
                return;
            }

            foreach (var permanentId in s.Battlefield.ToArray())
            {
                var permanent = s.GetCard(permanentId);
                if (permanent.ControllerId == i.ControllerId
                    || !LayerEvaluator.Evaluate(s, permanent).Types.Contains("Artifact", StringComparer.OrdinalIgnoreCase))
                    continue;
                InteractionEffectHandlers.DestroyTarget(s, i with { TargetIds = [permanentId] }, false, false, 0, e);
            }
        }, (s, casterId, targetId) => SpellCastRules.RequireOpponentControl(s, casterId, targetId));
        // P-21: modela el coste adicional de pagar X vidas para Multiverse Reforged y Prosper.
        map["Toxic Deluge"] = new(TargetKind.None, string.Empty, (s, i, _) =>
        {
            foreach (var permanentId in s.Battlefield.ToArray())
            {
                var permanent = s.GetCard(permanentId);
                if (!CardCharacteristicEvaluator.IsCreature(s, permanent)) continue;
                permanent.UntilEndOfTurnPowerBonus -= i.XValue;
                permanent.UntilEndOfTurnToughnessBonus -= i.XValue;
            }
        }, LifeCostPerX: 1);
        map["Dismember"] = CreaturePumpSpell(-5, -5);
        map["Scorpion's Sting"] = CreaturePumpSpell(-3, -3);
        map["Tragic Slip"] = new(TargetKind.Creature, "Elige criatura objetivo", (s, i, _) =>
        {
            if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var t) || t.CurrentZone != Zone.Battlefield) return;
            var delta = s.CreaturesDiedThisTurnCount > 0 ? -13 : -1;
            t.UntilEndOfTurnPowerBonus += delta;
            t.UntilEndOfTurnToughnessBonus += delta;
        });

        map["Aetherize"] = NoTarget((s, _, e) =>
        {
            foreach (var atkId in s.Combat.AttackerToDefender.Keys.ToArray())
            {
                if (!s.Cards.TryGetValue(atkId, out var c) || c.CurrentZone != Zone.Battlefield) continue;
                s.MoveCardZone(atkId, Zone.Hand);
                e.Add(new ZoneChangedEvent(atkId, Zone.Battlefield, Zone.Hand));
            }
        });

        map["Through the Forest Gate"] = NoTarget((s, i, e) => LibrarySearchManager.QueueSearch(
            s, i.ControllerId, "Through the Forest Gate",
            "Elige cualquier cantidad de tierras del top 20 (entran giradas; ganas 8 vidas)",
            LibrarySearchFilterKind.LandsInTopN, LibrarySearchDestination.BattlefieldTapped, 20, e,
            maxNumericValue: 20, postResolveLifeDelta: 8));

        var malakir = new SpellEffectDefinition(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) =>
        {
            ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), -2, e);
            if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
                target.ReturnToBattlefieldTappedOnDie = true;
        });
        map["Malakir Rebirth // Malakir Mire"] = malakir;
        map["Malakir Rebirth"] = malakir;

        var valakut = NoTarget((s, i, e) => CardChoiceManager.Queue(
            s, i.ControllerId, "Valakut Awakening", "Elige las cartas de tu mano para poner al fondo de la biblioteca (robarás esa cantidad + 1)",
            Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(),
            CardChoiceOperation.PutOnBottomOfLibrary, 0, int.MaxValue, e,
            CardChoiceContinuations.DrawChosenPlusOneFor(i.ControllerId)));
        map["Valakut Awakening // Valakut Stoneforge"] = valakut;
        map["Valakut Awakening"] = valakut;

        map["Act on Impulse"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 3, ExilePlayExpiry.EndOfCurrentTurn, e));
        map["Wrenn's Resolve"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 2, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));
        map["Light Up the Stage"] = NoTarget((s, i, e) => PermanentLifecycleHelper.ExileTopPlayable(s, i.ControllerId, 2, ExilePlayExpiry.EndOfAllowedPlayerNextTurn, e));

        map["Peel from Reality"] = new(TargetKind.None, string.Empty, (s, i, e) =>
        {
            foreach (var tid in i.TargetIds)
            {
                if (!s.Cards.TryGetValue(tid, out var c) || c.CurrentZone != Zone.Battlefield) continue;
                s.MoveCardZone(tid, Zone.Hand);
                e.Add(new ZoneChangedEvent(tid, Zone.Battlefield, Zone.Hand));
            }
        }, TargetSlots:
        [
            new(TargetKind.ControlledCreature, "Elige una criatura que controles"),
            new(TargetKind.Creature, "Elige una criatura que no controles", SpellCastRules.RequireOpponentControl)
        ]);

        map["Pest Infestation"] = new(TargetKind.None, string.Empty, (s, i, e) =>
        {
            foreach (var tid in i.TargetIds)
                InteractionEffectHandlers.DestroyTarget(s, i with { TargetIds = [tid] }, false, false, 0, e);
            for (var k = 0; k < i.XValue * 2; k++)
                ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Pest", 1, 1, e,
                    "Creature Token — Pest", colors: ["G"]);
        }, TargetSlots: [new(TargetKind.ArtifactOrEnchantment, "Elige hasta X artefactos/encantamientos", UpToX: true)]);

        map["Pile On"] = new(TargetKind.CreatureOrPlaneswalker, "Elige criatura o planeswalker objetivo", (s, i, e) =>
        {
            InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e);
            CardChoiceManager.QueueSurveil(s, i.ControllerId, "Pile On", 2, e);
        });

        map["Lethal Scheme"] = new(TargetKind.CreatureOrPlaneswalker, "Elige criatura o planeswalker objetivo", (s, i, e) =>
        {
            InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e);
            foreach (var creatureId in i.ConvokedCreatureIds)
            {
                if (s.Cards.TryGetValue(creatureId, out var c) && c.CurrentZone == Zone.Battlefield)
                    Mana.ConvokeRules.ResolveConnive(s, i.ControllerId, creatureId, "Lethal Scheme", e);
            }
        });
    }

    private static SpellEffectDefinition NoTarget(Action<GameState, StackItem, List<GameEvent>> resolve) =>
        new(TargetKind.None, string.Empty, resolve);

    private static SpellEffectDefinition CreaturePumpSpell(int powerDelta, int toughnessDelta) =>
        new(TargetKind.Creature, "Elige criatura objetivo", (s, i, _) =>
        {
            if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var t) || t.CurrentZone != Zone.Battlefield) return;
            t.UntilEndOfTurnPowerBonus += powerDelta;
            t.UntilEndOfTurnToughnessBonus += toughnessDelta;
        });
}
