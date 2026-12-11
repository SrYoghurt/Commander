using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Lote P-21 de hechizos staples multi-mazo: interacción, contrahechizos, limpiezas y valor.
/// </summary>
internal static class MultiDeckStapleSpellRegistry
{
    private static readonly string[] NonlandPermanentTypes = ["Artifact", "Battle", "Creature", "Enchantment", "Planeswalker"];

    public static void Register(Dictionary<string, SpellEffectDefinition> map)
    {
        // P-21: remoción y exilio directo (neko waifu / Esper).
        map["Anguished Unmaking"] = new(TargetKind.NonlandPermanent, "Elige permanente no tierra objetivo", (s, i, e) =>
        {
            InteractionEffectHandlers.ExileTarget(s, i, false, false, e);
            ResourceEffectHandlers.AdjustLife(s, s.GetPlayer(i.ControllerId), -3, e);
        });
        map["Utter End"] = new(TargetKind.NonlandPermanent, "Elige permanente no tierra objetivo",
            (s, i, e) => InteractionEffectHandlers.ExileTarget(s, i, false, false, e));
        map["Vindicate"] = new(TargetKind.Permanent, "Elige permanente objetivo",
            (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Void Rend"] = new(TargetKind.NonlandPermanent, "Elige permanente no tierra objetivo",
            (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e));
        map["Mortify"] = new(TargetKind.Permanent, "Elige criatura o encantamiento objetivo",
            (s, i, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e),
            ExtraTargetCheck: ValidateCreatureOrEnchantment);
        map["Unsummon"] = new(TargetKind.Creature, "Elige criatura objetivo", ResolveBounceCreature);
        map["Overkill"] = new(TargetKind.Creature, "Elige criatura objetivo", ResolveOverkill);
        map["Supernatural Stamina"] = new(TargetKind.Creature, "Elige criatura objetivo", ResolveSupernaturalStamina);

        // P-21: limpiezas de mesa y prevención de daño de combate.
        map["Final Judgment"] = new(TargetKind.None, string.Empty, ResolveFinalJudgment);
        map["Cleansing Nova"] = new(TargetKind.None, string.Empty, (_, _, _) => { }, Modes:
        [
            new("Destruir todas las criaturas", TargetKind.None, string.Empty,
                (s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s, c => CardCharacteristicEvaluator.IsCreature(s, c), e)),
            new("Destruir todos los artefactos y encantamientos", TargetKind.None, string.Empty,
                (s, _, e) => InteractionEffectHandlers.DestroyAllMatching(s,
                    c => CardCharacteristicEvaluator.HasType(s, c, "Artifact")
                        || CardCharacteristicEvaluator.HasType(s, c, "Enchantment"), e))
        ]);
        map["Fog"] = new(TargetKind.None, string.Empty, (s, _, _) => s.PreventCombatDamageThisTurn = true);

        // P-21: contrahechizos filtrados y con Surveil.
        map["Essence Scatter"] = new(TargetKind.SpellOnStack, "Elige hechizo de criatura objetivo en la pila",
            (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e),
            ExtraTargetCheck: ValidateCreatureSpellOnStack);
        map["Sinister Sabotage"] = new(TargetKind.SpellOnStack, "Elige hechizo objetivo en la pila", (s, i, e) =>
        {
            InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e);
            CardChoiceManager.QueueSurveil(s, i.ControllerId, "Sinister Sabotage", 1, e);
        });
        map["Mental Misstep"] = new(TargetKind.SpellOnStack, "Elige hechizo de MV 1 objetivo en la pila",
            (s, i, e) => InteractionEffectHandlers.CounterTargetSpell(s, i, 0, e),
            ExtraTargetCheck: ValidateManaValueOneSpellOnStack);

        // P-21: robo, tesoros y recursión masiva multi-mazo.
        map["Cut a Deal"] = new(TargetKind.None, string.Empty, ResolveCutADeal);
        map["Brass's Bounty"] = new(TargetKind.None, string.Empty, ResolveBrasssBounty);
        map["Big Score"] = new(TargetKind.None, string.Empty, ResolveBigScore,
            ExtraCastCheck: (s, p, spellId) => SpellCastRules.RequireOtherCardInHand(s, p, spellId),
            AdditionalCost: SpellAdditionalCostKind.DiscardCard);
        map["Return to the Light Realms"] = new(TargetKind.None, string.Empty, ResolveReturnToTheLightRealms);
        map["Wisdom of Ages"] = new(TargetKind.None, string.Empty, ResolveWisdomOfAges, ExileOnResolve: true);
    }

    private static string? ValidateCreatureOrEnchantment(GameState state, int _, int targetId) =>
        state.Cards.TryGetValue(targetId, out var card) && card.CurrentZone == Zone.Battlefield
        && (CardCharacteristicEvaluator.IsCreature(state, card) || CardCharacteristicEvaluator.HasType(state, card, "Enchantment"))
            ? null
            : "El objetivo debe ser una criatura o un encantamiento en el campo de batalla.";

    private static string? ValidateCreatureSpellOnStack(GameState state, int _, int targetStackId)
    {
        var item = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId && s.IsSpell);
        if (item is null) return "El objetivo debe ser un hechizo en la pila.";
        return CardTypeHelper.IsCreature(state.GetCard(item.SourceInstanceId).Definition)
            ? null
            : "Essence Scatter solo puede hacer objetivo a hechizos de criatura.";
    }

    private static string? ValidateManaValueOneSpellOnStack(GameState state, int _, int targetStackId)
    {
        var item = state.Stack.FirstOrDefault(s => s.StackItemId == targetStackId && s.IsSpell);
        if (item is null) return "El objetivo debe ser un hechizo en la pila.";
        var card = state.GetCard(item.SourceInstanceId);
        var effectiveMv = card.Definition.ManaValue + item.XValue;
        return effectiveMv == 1
            ? null
            : "Mental Misstep solo puede hacer objetivo a un hechizo con valor de maná 1.";
    }

    private static void ResolveBounceCreature(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        state.MoveCardZone(target.InstanceId, Zone.Hand);
        events.Add(new ZoneChangedEvent(target.InstanceId, Zone.Battlefield, Zone.Hand));
    }

    private static void ResolveOverkill(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        target.UntilEndOfTurnToughnessBonus -= 9999;
    }

    private static void ResolveSupernaturalStamina(GameState state, StackItem item, List<GameEvent> events)
    {
        if (item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)
            || target.CurrentZone != Zone.Battlefield) return;
        target.UntilEndOfTurnPowerBonus += 2;
        target.ReturnToBattlefieldTappedOnDie = true;
    }

    private static void ResolveFinalJudgment(GameState state, StackItem _, List<GameEvent> events)
    {
        var creatureIds = state.Battlefield
            .Where(id => CardCharacteristicEvaluator.IsCreature(state, state.GetCard(id)))
            .ToArray();
        foreach (var id in creatureIds)
        {
            state.MoveCardZone(id, Zone.Exile);
            events.Add(new ZoneChangedEvent(id, Zone.Battlefield, Zone.Exile));
        }
    }

    private static void ResolveCutADeal(GameState state, StackItem item, List<GameEvent> events)
    {
        var opponentsWhoDrew = 0;
        foreach (var opponent in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
        {
            var before = opponent.CardsDrawnThisTurn;
            ResourceEffectHandlers.DrawCards(state, opponent.PlayerId, 1, 0, events);
            if (opponent.CardsDrawnThisTurn > before) opponentsWhoDrew++;
        }

        if (opponentsWhoDrew > 0)
            ResourceEffectHandlers.DrawCards(state, item.ControllerId, opponentsWhoDrew, 0, events);
    }

    private static void ResolveBrasssBounty(GameState state, StackItem item, List<GameEvent> events)
    {
        var landCount = state.Battlefield.Count(id =>
        {
            var card = state.GetCard(id);
            return card.ControllerId == item.ControllerId && CardFaceHelper.IsLand(card);
        });
        if (landCount > 0)
            ResourceEffectHandlers.CreateTokens(state, item.ControllerId, landCount, "Treasure", 0, 0, events, "Artifact Token — Treasure");
    }

    private static void ResolveBigScore(GameState state, StackItem item, List<GameEvent> events)
    {
        ResourceEffectHandlers.DrawCards(state, item.ControllerId, 2, 0, events);
        ResourceEffectHandlers.CreateTokens(state, item.ControllerId, 2, "Treasure", 0, 0, events, "Artifact Token — Treasure");
    }

    private static void ResolveReturnToTheLightRealms(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var permanentIds = player.Graveyard
            .Where(id => NonlandPermanentTypes.Any(t => CardTypeHelper.HasType(state.GetCard(id).Definition, t)))
            .ToArray();
        foreach (var id in permanentIds)
            PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, id, item.ControllerId, false, events);
    }

    private static void ResolveWisdomOfAges(GameState state, StackItem item, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        var spellIds = player.Graveyard
            .Where(id => CardTypeHelper.IsInstantOrSorcery(state.GetCard(id).Definition))
            .ToArray();
        foreach (var id in spellIds)
        {
            state.MoveCardZone(id, Zone.Hand);
            events.Add(new ZoneChangedEvent(id, Zone.Graveyard, Zone.Hand));
        }

        player.HasPermanentNoMaxHandSize = true;
    }
}
