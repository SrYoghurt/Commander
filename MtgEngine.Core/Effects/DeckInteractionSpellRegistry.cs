using MtgEngine.Core.Cards;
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

        map["Through the Forest Gate"] = NoTarget((s, i, e) =>
        {
            var player = s.GetPlayer(i.ControllerId);
            foreach (var cardId in player.Library.TakeLast(20).Where(id => CardTypeHelper.IsLand(s.GetCard(id).Definition)).ToArray())
            {
                var c = s.GetCard(cardId);
                s.MoveCardZone(cardId, Zone.Battlefield);
                c.ControllerId = player.PlayerId;
                c.IsTapped = true;
                e.Add(new ZoneChangedEvent(cardId, Zone.Library, Zone.Battlefield));
                e.Add(new PermanentEnteredBattlefieldEvent(cardId, c.Definition.Name, c.ControllerId, true));
            }
            ResourceEffectHandlers.ShuffleList(player.Library);
            ResourceEffectHandlers.AdjustLife(player, 8, e);
        });

        var malakir = new SpellEffectDefinition(TargetKind.Creature, "Elige criatura objetivo", (s, i, e) =>
        {
            ResourceEffectHandlers.AdjustLife(s.GetPlayer(i.ControllerId), -2, e);
            if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target) && target.CurrentZone == Zone.Battlefield)
                target.ReturnToBattlefieldTappedOnDie = true;
        });
        map["Malakir Rebirth // Malakir Mire"] = malakir;
        map["Malakir Rebirth"] = malakir;

        var valakut = NoTarget((s, i, e) =>
        {
            var player = s.GetPlayer(i.ControllerId);
            var tucked = 0;
            foreach (var cardId in player.Hand.ToArray())
            {
                s.MoveCardToBottomOfLibrary(cardId);
                e.Add(new ZoneChangedEvent(cardId, Zone.Hand, Zone.Library));
                tucked++;
            }
            ResourceEffectHandlers.DrawCards(s, i.ControllerId, tucked + 1, 0, e);
        });
        map["Valakut Awakening // Valakut Stoneforge"] = valakut;
        map["Valakut Awakening"] = valakut;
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
