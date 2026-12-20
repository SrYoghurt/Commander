using MtgEngine.Core.Cards;

namespace MtgEngine.Core.State;

public sealed partial class GameState
{
    public void MoveCardZone(int instanceId, Zone destination)
    {
        var card = GetCard(instanceId);
        var previousZone = card.CurrentZone;
        if (previousZone == destination) return;
        if (destination == Zone.Graveyard && card.Definition.Name.Equals("Nexus of Fate", StringComparison.OrdinalIgnoreCase))
        {
            RemoveFromZoneCollection(card);
            card.CurrentZone = Zone.Library;
            GetPlayer(card.OwnerId).Library.Add(card.InstanceId);
            Effects.ResourceEffectHandlers.ShuffleList(GetPlayer(card.OwnerId).Library);
            return;
        }
        if (previousZone == Zone.Battlefield) CaptureTriggeredPermanentPowerBeforeLeaving(card);
        RemoveFromZoneCollection(card);
        if (previousZone == Zone.Exile) { card.ExilePlayPermission = null; card.AttachedToId = null; }
        if (previousZone == Zone.Graveyard) card.GrantedFlashbackUntilEndOfTurn = false;
        if (previousZone == Zone.Exile)
            foreach (var perm in _cards.Values)
            {
                perm.HazelBrewmasterExiledCreatureIds.Remove(instanceId);
                perm.ExiledLinkedCardIds.Remove(instanceId);
            }
        if (previousZone == Zone.Battlefield)
        {
            card.LastBattlefieldControllerId = card.ControllerId;
            card.LastBattlefieldAttachmentIds.Clear();
            card.LastBattlefieldAttachmentIds.AddRange(card.Attachments);
            if (destination == Zone.Graveyard && CardFaceHelper.IsCreature(card))
            {
                card.HadMinusOneCounterOnLastDeath = card.Counters.GetValueOrDefault(CounterType.MinusOneMinusOne, 0) > 0;
                CreaturesDiedThisTurnCount++;
                card.DiedFromBattlefieldThisTurn = true;
                if (card.ReturnToBattlefieldTappedOnDie && !card.IsToken && !PendingDieReturnIds.Contains(card.InstanceId))
                    PendingDieReturnIds.Add(card.InstanceId);
            }
            if (Effects.AuraRules.IsGraveyardCreatureAura(card) && card.AttachedToId is int animateHostId)
                PendingForcedSacrificeIds.Add(animateHostId);
            GetPlayer(card.ControllerId).PermanentLeftBattlefieldThisTurn = true;
            ResetOnLeavingBattlefield(card);
        }
        else if (destination == Zone.Battlefield)
        {
            card.LastBattlefieldAttachmentIds.Clear();
        }

        card.CurrentZone = destination;
        if (destination == Zone.Battlefield) card.EnteredBattlefieldTurnNumber = TurnNumber;
        card.CommanderReplacementResolvedInCurrentZone = false;
        AddToZoneCollection(card, destination);
    }

    public void MoveCardToBottomOfLibrary(int instanceId)
    {
        var card = GetCard(instanceId);
        var previousZone = card.CurrentZone;
        if (previousZone == Zone.Battlefield)
        {
            card.LastBattlefieldControllerId = card.ControllerId;
            CaptureTriggeredPermanentPowerBeforeLeaving(card);
            if (Effects.AuraRules.IsGraveyardCreatureAura(card) && card.AttachedToId is int animateHostId)
                PendingForcedSacrificeIds.Add(animateHostId);
            GetPlayer(card.ControllerId).PermanentLeftBattlefieldThisTurn = true;
            ResetOnLeavingBattlefield(card);
        }

        RemoveFromZoneCollection(card);
        card.CurrentZone = Zone.Library;
        card.CommanderReplacementResolvedInCurrentZone = false;
        GetPlayer(card.OwnerId).Library.Insert(0, card.InstanceId);
    }

    private void ResetOnLeavingBattlefield(CardInstance card)
    {
        card.IsTapped = false;
        card.DamageMarked = 0;
        card.HasDeathtouchDamage = false;
        card.HasSummoningSickness = false;
        card.HasActivatedLoyaltyAbilityThisTurn = false;
        card.LoyaltyActivationsThisTurn = 0;
        card.EnteredXValue = 0;
        card.HasActivatedOncePerTurnAbility = false;
        card.IsTransformed = false;
        card.ExileIfDiesThisTurn = false;
        card.ReturnToBattlefieldTappedOnDie = false;
        card.ReturnControlAtEndOfTurnToPlayerId = null;
        card.UntilEndOfTurnPowerBonus = 0;
        card.UntilEndOfTurnToughnessBonus = 0;
        card.UntilEndOfTurnKeywords.Clear();
        card.UntilEndOfTurnAddedTypes.Clear();
        card.AnimationEffect = null;
        card.KickedTimes = 0;
        card.PromisedGiftRecipientPlayerId = null;
        card.CantBlockThisTurn = false;
        card.IsPrepared = false;
        card.HasBecomeAura = false;
        card.SacrificeAtNextCleanup = false;
        card.HazelBrewmasterExiledCreatureIds.Clear();
        card.ExiledLinkedCardIds.Clear();
        card.IsMonstrous = false;
        card.RegenerationShields = 0;
        card.WasCastFromStack = false;
        card.EnteredWithOffspring = false;
        card.IsPrototyped = false;
        card.UntilEndOfTurnTripleGreenMana = false;
        card.IsSupperForSpidersFoodOnly = false;
        card.HasLegolasReflexesTriggerThisTurn = false;
        card.ActivatedAbilitiesBlockedThisTurn = false;
        card.IsFaceDownManifest = false;
        card.SacrificeAtNextEndStep = false;
        card.TimesAttackedThisTurn = 0;
        card.ExileAtNextEndStep = false;
        card.CopiedDefinitionExpiresAtEndOfTurn = false;
        card.PreventAllCombatDamageThisTurn = false;
        card.IsCaseSolved = false;
        card.LeftDoorUnlocked = false;
        card.RightDoorUnlocked = false;
        card.ControllerId = card.OwnerId;
        card.Counters.Clear();
        DetachCardRelations(card);
    }

    private void CaptureTriggeredPermanentPowerBeforeLeaving(CardInstance card)
    {
        var power = CardCharacteristicEvaluator.GetEffectivePower(this, card);
        for (var index = 0; index < Stack.Count; index++)
        {
            if (Stack[index].TriggeredPermanentId == card.InstanceId)
                Stack[index] = Stack[index] with { TriggerValue = power };
        }
    }

    private void DetachCardRelations(CardInstance card)
    {
        if (card.AttachedToId is int hostId && _cards.TryGetValue(hostId, out var host))
            host.Attachments.Remove(card.InstanceId);

        card.AttachedToId = null;
        card.CopiedDefinition = null;
        card.ChosenCreatureType = null;
        foreach (var childId in card.Attachments)
        {
            if (_cards.TryGetValue(childId, out var child)) child.AttachedToId = null;
        }

        card.Attachments.Clear();
    }

    private void RemoveFromZoneCollection(CardInstance card)
    {
        if (card.CurrentZone == Zone.Battlefield) { _battlefield.Remove(card.InstanceId); return; }
        if (card.CurrentZone == Zone.Stack) return;
        GetPlayer(card.OwnerId).GetOwnedZoneList(card.CurrentZone)?.Remove(card.InstanceId);
    }

    private void AddToZoneCollection(CardInstance card, Zone destination)
    {
        if (destination == Zone.Battlefield) { _battlefield.Add(card.InstanceId); return; }
        if (destination == Zone.Stack) return;
        GetPlayer(card.OwnerId).GetOwnedZoneList(destination)?.Add(card.InstanceId);
    }
}