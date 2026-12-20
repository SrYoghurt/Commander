using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Habilidades activadas, elecciones de objetivo y reglas estáticas de permanentes de Aminatou_control_B3.txt.
/// </summary>
public static class AminatouPermanentRules
{
    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Eldrazi Displacer"] =
        [
            new ActivatedAbilityDefinition(
                0, "{2}{C}: Exiliar otra criatura objetivo y devolverla girada",
                ManaCost: "{2}{C}", CannotTargetSelf: true, TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, e) => { if (i.TargetIds.Count > 0) FlickerCreature(s, i.TargetIds[0], true, e); })
        ];

        map["Nezahal, Primal Tide"] =
        [
            new ActivatedAbilityDefinition(
                0, "Descartar 3 cartas: Exiliar Nezahal y devolverlo girado en el End Step",
                DiscardFromHandCount: 3,
                Resolve: (s, i, _, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                    s.MoveCardZone(c.InstanceId, Zone.Exile);
                    e.Add(new ZoneChangedEvent(c.InstanceId, Zone.Battlefield, Zone.Exile));
                    s.GetPlayer(i.ControllerId).NezahalReturnTappedCardIds.Add(c.InstanceId);
                })
        ];

        map["Psychic Frog"] =
        [
            new ActivatedAbilityDefinition(
                0, "Descartar 1 carta: +1/+1 a Psychic Frog",
                DiscardFromHandCount: 1,
                Resolve: (s, i, _, e) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield)
                        PermanentLifecycleHelper.AddCounters(c, i.ControllerId, CounterType.PlusOnePlusOne, 1, e);
                }),
            new ActivatedAbilityDefinition(
                1, "Exiliar 3 cartas del cementerio: Flying hasta fin de turno",
                ExileFromOwnGraveyardTypes: ["Any"], ExileFromOwnGraveyardCount: 3,
                Resolve: (s, i, _, _) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var c) && c.CurrentZone == Zone.Battlefield
                        && !c.UntilEndOfTurnKeywords.Contains("Flying", StringComparer.OrdinalIgnoreCase))
                        c.UntilEndOfTurnKeywords.Add("Flying");
                })
        ];
    }

    public static IReadOnlyList<ActivatedAbilityDefinition> AppendManifestFaceUpAbility(
        CardInstance card, IReadOnlyList<ActivatedAbilityDefinition> current)
    {
        if (card.CurrentZone != Zone.Battlefield || !card.IsFaceDownManifest || !CardTypeHelper.IsCreature(card.BaseDefinition))
            return current;

        var nextIndex = current.Select(a => a.Index).DefaultIfEmpty(-1).Max() + 1;
        var turnUp = new ActivatedAbilityDefinition(
            nextIndex, $"Voltear boca arriba ({card.BaseDefinition.ManaCost})",
            ManaCost: card.BaseDefinition.ManaCost,
            Resolve: (s, i, _, _) =>
            {
                if (!s.Cards.TryGetValue(i.SourceInstanceId, out var c) || c.CurrentZone != Zone.Battlefield) return;
                c.IsFaceDownManifest = false;
                c.CopiedDefinition = null;
            });
        return [.. current, turnUp];
    }

    public static int GetEffectiveMaxHandSize(GameState state, int playerId)
    {
        var oppJinCount = state.Battlefield.Count(id =>
        {
            var perm = state.GetCard(id);
            return perm.ControllerId != playerId
                && CardFaceHelper.GetName(perm).Equals("Jin-Gitaxias, Core Augur", StringComparison.OrdinalIgnoreCase);
        });
        return Math.Max(0, PlayerState.DefaultMaxHandSize - 7 * oppJinCount);
    }

    public static bool TryApplyTargetChoice(
        GameState state, PendingTargetChoice choice, int targetId, bool isPlayer, List<GameEvent> events)
    {
        if (isPlayer) return false;
        switch (choice.EffectKind)
        {
            case TargetChoiceEffectKind.NowhereToRunDebuff:
                if (state.Cards.TryGetValue(targetId, out var debuff) && debuff.CurrentZone == Zone.Battlefield)
                { debuff.UntilEndOfTurnPowerBonus -= 3; debuff.UntilEndOfTurnToughnessBonus -= 3; }
                return true;
            case TargetChoiceEffectKind.ArchaeomancerReturn:
                if (state.Cards.TryGetValue(targetId, out var spellCard) && spellCard.CurrentZone == Zone.Graveyard)
                { state.MoveCardZone(targetId, Zone.Hand); events.Add(new ZoneChangedEvent(targetId, Zone.Graveyard, Zone.Hand)); }
                return true;
            case TargetChoiceEffectKind.SisterHospitallerReanimate:
                if (state.Cards.TryGetValue(targetId, out var reanim) && reanim.CurrentZone == Zone.Graveyard)
                {
                    PermanentLifecycleHelper.ReturnCardFromGraveyardToBattlefield(state, targetId, choice.PlayerId, false, events);
                    ResourceEffectHandlers.AdjustLife(state, state.GetPlayer(choice.PlayerId), (int)reanim.Definition.ManaValue, events);
                }
                return true;
            case TargetChoiceEffectKind.VenserBounce:
                ResolveVenserBounce(state, targetId, events);
                return true;
            case TargetChoiceEffectKind.AirbenderExile:
                if (state.Cards.TryGetValue(targetId, out var air) && air.CurrentZone == Zone.Battlefield)
                {
                    state.MoveCardZone(targetId, Zone.Exile);
                    air.ExilePlayPermission = new PlayFromExilePermission(air.OwnerId, ExilePlayExpiry.Indefinite, state.TurnNumber, AlternativeManaCost: "{2}");
                    events.Add(new ZoneChangedEvent(targetId, Zone.Battlefield, Zone.Exile));
                }
                return true;
            case TargetChoiceEffectKind.AirbenderFlicker:
                FlickerCreature(state, targetId, entersTapped: false, events);
                return true;
            case TargetChoiceEffectKind.RaffineConnive:
                ResourceEffectHandlers.DrawCards(state, choice.PlayerId, choice.Amount, 0, events);
                CardChoiceManager.Queue(
                    state, choice.PlayerId, "Raffine, Scheming Seer",
                    $"Connive {choice.Amount}: descarta {choice.Amount} carta(s) de tu mano",
                    Zone.Hand, CardChoiceScope.Own, new CardChoiceFilter(), CardChoiceOperation.Discard,
                    choice.Amount, choice.Amount, events,
                    new CardChoiceContinuation(AminatouChoiceHandlers.RaffineConniveKey, choice.PlayerId, [targetId]));
                return true;
            case TargetChoiceEffectKind.BahamutDestroy:
                InteractionEffectHandlers.DestroyTarget(state, new StackItem
                { StackItemId = 0, SourceInstanceId = choice.SourceInstanceId, ControllerId = choice.PlayerId, TargetIds = [targetId] },
                false, false, 0, events);
                return true;
            default:
                return false;
        }
    }

    private static void FlickerCreature(GameState state, int targetId, bool entersTapped, List<GameEvent> events)
    {
        if (!state.Cards.TryGetValue(targetId, out var c) || c.CurrentZone != Zone.Battlefield) return;
        state.MoveCardZone(c.InstanceId, Zone.Exile);
        events.Add(new ZoneChangedEvent(c.InstanceId, Zone.Battlefield, Zone.Exile));
        if (c.IsToken) return;
        state.MoveCardZone(c.InstanceId, Zone.Battlefield);
        c.ControllerId = c.OwnerId;
        c.IsTapped = entersTapped;
        c.HasSummoningSickness = CardFaceHelper.IsCreature(c) && !CardCharacteristicEvaluator.HasKeyword(state, c, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(c, 0, state);
        events.Add(new ZoneChangedEvent(c.InstanceId, Zone.Exile, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(c.InstanceId, CardFaceHelper.GetName(c), c.ControllerId, c.IsTapped));
    }

    private static void ResolveVenserBounce(GameState state, int targetId, List<GameEvent> events)
    {
        var spellOnStack = state.Stack.FirstOrDefault(s => s.IsSpell && s.SourceInstanceId == targetId);
        if (spellOnStack is not null)
        {
            state.Stack.Remove(spellOnStack);
            if (!spellOnStack.IsCopy)
            {
                state.MoveCardZone(spellOnStack.SourceInstanceId, Zone.Hand);
                events.Add(new ZoneChangedEvent(spellOnStack.SourceInstanceId, Zone.Stack, Zone.Hand));
            }
            return;
        }

        if (state.Cards.TryGetValue(targetId, out var perm) && perm.CurrentZone == Zone.Battlefield)
        {
            state.MoveCardZone(perm.InstanceId, Zone.Hand);
            events.Add(new ZoneChangedEvent(perm.InstanceId, Zone.Battlefield, Zone.Hand));
        }
    }
}
