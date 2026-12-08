using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

public enum GiftKind
{
    Card,
    Treasure,
    TappedFish,
    ExtraTurn
}

/// <summary>
/// Soporte declarativo para la mecánica Gift (CR 702.174): validación de destinatario oponente,
/// entrega del regalo antes de los demás efectos y disparadores de permanentes con Gift (Scrapshooter).
/// </summary>
public static class GiftRules
{
    public static bool TryGetGiftKind(CardDefinition definition, out GiftKind kind)
    {
        var oracle = definition.OracleText ?? string.Empty;
        if (oracle.Contains("Gift a card", StringComparison.OrdinalIgnoreCase)) { kind = GiftKind.Card; return true; }
        if (oracle.Contains("Gift a Treasure", StringComparison.OrdinalIgnoreCase)) { kind = GiftKind.Treasure; return true; }
        if (oracle.Contains("Gift a tapped Fish", StringComparison.OrdinalIgnoreCase)) { kind = GiftKind.TappedFish; return true; }
        if (oracle.Contains("Gift an extra turn", StringComparison.OrdinalIgnoreCase)) { kind = GiftKind.ExtraTurn; return true; }
        kind = default;
        return false;
    }

    public static string? ValidateGiftCast(GameState state, int casterId, CardDefinition definition, CastSpellAction action)
    {
        if (!TryGetGiftKind(definition, out _)) return $"{definition.Name} no tiene la mecánica Gift.";
        if (action.GiftRecipientPlayerId is not int recipientId)
            return $"Debes elegir un oponente destinatario para prometer el Gift de {definition.Name}.";
        if (recipientId == casterId)
            return "El destinatario de un Gift debe ser un oponente, no tú mismo.";
        var opponent = state.Players.FirstOrDefault(p => p.PlayerId == recipientId && !p.HasLost);
        return opponent is null ? "El oponente elegido para el Gift no es válido." : null;
    }

    public static bool TryDeliverPromisedGift(GameState state, StackItem item, GiftKind kind, List<GameEvent> events)
    {
        if (item.GiftRecipientPlayerId is not int recipientId) return false;
        DeliverGift(state, recipientId, kind, events);
        return true;
    }

    public static void DeliverGift(GameState state, int recipientId, GiftKind kind, List<GameEvent> events)
    {
        var recipient = state.Players.FirstOrDefault(p => p.PlayerId == recipientId && !p.HasLost);
        if (recipient is null) return;

        switch (kind)
        {
            case GiftKind.Card:
                ResourceEffectHandlers.DrawCards(state, recipientId, 1, 0, events);
                break;
            case GiftKind.Treasure:
                ResourceEffectHandlers.CreateToken(state, recipientId, "Treasure", 0, 0, events, "Artifact Token — Treasure");
                break;
            case GiftKind.TappedFish:
                var fish = state.CreateCardInstance(new CardDefinition
                {
                    OracleId = "token:fish", ScryfallId = string.Empty, Name = "Fish",
                    TypeLine = "Creature Token — Fish", Types = ["Creature"], Subtypes = ["Fish"],
                    BasePower = "1", BaseToughness = "1", Colors = ["U"], ColorIdentity = ["U"]
                }, recipientId, Zone.Battlefield, isToken: true);
                fish.IsTapped = true;
                fish.HasSummoningSickness = true;
                events.Add(new PermanentEnteredBattlefieldEvent(fish.InstanceId, fish.Definition.Name, recipientId, true));
                break;
            case GiftKind.ExtraTurn:
                state.ExtraTurnPlayerIds.Add(recipientId);
                break;
        }
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Scrapshooter"] =
        [
            new TriggerDefinition("scrapshooter_gift_etb", TriggerKind.EntersBattlefield,
                "ETB (Gift prometido): oponente roba 1 y destruyes artefacto/encantamiento rival",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.PermanentId == self.InstanceId
                    && self.PromisedGiftRecipientPlayerId is not null,
                ResolveScrapshooterGiftEtb)
        ];
    }

    private static void ResolveScrapshooterGiftEtb(GameState state, StackItem item, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(item.SourceInstanceId, out var self) || self.PromisedGiftRecipientPlayerId is not int recipientId)
            return;

        DeliverGift(state, recipientId, GiftKind.Card, events);
        CardChoiceManager.Queue(
            state, item.ControllerId, "Scrapshooter",
            "Elige un artefacto o encantamiento que controle un oponente para destruirlo",
            Zone.Battlefield, CardChoiceScope.Opponents,
            new CardChoiceFilter(Types: ["Artifact", "Enchantment"], RequireTargetable: true),
            CardChoiceOperation.Destroy, 1, 1, events);
    }
}
