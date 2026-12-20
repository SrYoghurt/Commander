using MtgEngine.Core.Actions;
using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

/// <summary>
/// Ejecuta las acciones validadas de jugar tierras (incluyendo copia tipo Vesuva y zonas alternativas)
/// y girar permanentes por maná.
/// </summary>
internal static class LandAndManaActionExecutor
{
    public static void ExecutePlayLand(GameState state, PlayLandAction action, List<GameEvent> events)
    {
        var player = state.GetPlayer(action.PlayerId);
        var card = state.GetCard(action.CardInstanceId);
        var sourceZone = card.CurrentZone;
        player.LandsPlayedThisTurn++;
        if (action.PayLifeToEnterUntapped)
        {
            ResourceEffectHandlers.AdjustLife(player, -LandEntryRules.ShocklandLifeCost, events);
        }

        var enteredAsCopy = action.CopyTargetPermanentId is int copyId
            && card.BaseDefinition.Name.Equals("Vesuva", StringComparison.OrdinalIgnoreCase);
        if (enteredAsCopy) card.CopiedDefinition = state.GetCard(action.CopyTargetPermanentId!.Value).Definition;

        state.MoveCardZone(card.InstanceId, Zone.Battlefield);
        card.ControllerId = player.PlayerId;
        card.IsTransformed = !enteredAsCopy && action.PlayBackFace && CardFaceHelper.CanPlayBackFaceAsLand(card.Definition);
        card.IsTapped = enteredAsCopy
            ? !LandEntryRules.HasUntapOverrideOnBattlefield(state, player.PlayerId)
            : LandEntryRules.ShouldEnterTapped(state, player, card, action.PayLifeToEnterUntapped);
        card.HasSummoningSickness = CardCharacteristicEvaluator.IsCreature(state, card)
            && !CardCharacteristicEvaluator.HasKeyword(state, card, "Haste");
        PermanentLifecycleHelper.InitializeEntersBattlefieldCounters(card, state: state);
        state.ConsecutivePasses = 0;

        events.Add(new ZoneChangedEvent(card.InstanceId, sourceZone, Zone.Battlefield));
        events.Add(new PermanentEnteredBattlefieldEvent(card.InstanceId, CardFaceHelper.GetName(card), card.ControllerId, card.IsTapped, PlayedAsLand: true));
        if (sourceZone == Zone.Exile)
            events.Add(new LandPlayedFromExileEvent(player.PlayerId, card.InstanceId));
    }

    public static void ExecuteTapForMana(GameState state, TapPermanentForManaAction action, List<GameEvent> events)
    {
        var card = state.GetCard(action.PermanentId);
        var player = state.GetPlayer(action.PlayerId);
        var bundle = ManaProductionRules.GetTapManaBundle(state, card, action.ManaChoice);
        var lifeCost = ManaProductionRules.GetTapLifeCost(card.Definition, action.ManaChoice);
        var selfDamage = ManaProductionRules.GetTapSelfDamage(card.Definition, action.ManaChoice);

        card.IsTapped = true;
        state.ConsecutivePasses = 0;
        events.Add(new PermanentTappedEvent(card.InstanceId, true));
        if (lifeCost > 0) ResourceEffectHandlers.AdjustLife(player, -lifeCost, events);

        foreach (var (color, amount) in bundle)
        {
            player.ManaPool.Add(color, amount);
            events.Add(new ManaAddedEvent(player.PlayerId, color, amount));
        }

        if (CardFaceHelper.GetName(card).Equals("Path of Ancestry", StringComparison.OrdinalIgnoreCase))
            player.PathOfAncestryManaActive = true;

        var subtypes = CardCharacteristicEvaluator.GetEffectiveSubtypes(state, card);
        if (state.HighTideCountThisTurn > 0 && subtypes.Any(st => st.Equals("Island", StringComparison.OrdinalIgnoreCase)))
        {
            player.ManaPool.Add(ManaColor.Blue, state.HighTideCountThisTurn);
            events.Add(new ManaAddedEvent(player.PlayerId, ManaColor.Blue, state.HighTideCountThisTurn));
        }

        if (state.BubblingMuckCountThisTurn > 0 && subtypes.Any(st => st.Equals("Swamp", StringComparison.OrdinalIgnoreCase)))
        {
            player.ManaPool.Add(ManaColor.Black, state.BubblingMuckCountThisTurn);
            events.Add(new ManaAddedEvent(player.PlayerId, ManaColor.Black, state.BubblingMuckCountThisTurn));
        }

        if (player.MoltenTideCountThisTurn > 0 && subtypes.Any(st => st.Equals("Mountain", StringComparison.OrdinalIgnoreCase)))
        {
            player.ManaPool.Add(ManaColor.Red, player.MoltenTideCountThisTurn);
            events.Add(new ManaAddedEvent(player.PlayerId, ManaColor.Red, player.MoltenTideCountThisTurn));
        }

        foreach (var attId in card.Attachments)
        {
            if (state.Cards.TryGetValue(attId, out var att) && att.CurrentZone == Zone.Battlefield
                && att.Definition.Name.Equals("Utopia Sprawl", StringComparison.OrdinalIgnoreCase))
                ResourceEffectHandlers.AddMana(state, player.PlayerId, ManaColor.Green, 1, events);
        }

        if (selfDamage <= 0) return;
        var finalDamage = Effects.DamageReplacementCalculator.ComputeModifiedDamage(state, card, player.PlayerId, selfDamage, isCombatDamage: false, targetIsPlayer: true);
        if (finalDamage <= 0) return;
        ResourceEffectHandlers.ApplyDamageLifeLoss(player, finalDamage, events);
        events.Add(new DamageDealtEvent(card.InstanceId, player.PlayerId, finalDamage, false, false));
    }

    public static void TryAutoTapForSpell(
        GameState state, PlayerState player, ManaCost cost, int additionalTax, CastSpellAction action,
        int genericReduction, ManaPool? restrictedPool, int availableLife, List<GameEvent> events)
    {
        var startPool = restrictedPool is not null
            ? ManaPaymentSolver.CombinePools(player.ManaPool, restrictedPool)
            : player.ManaPool;
        if (ManaPaymentSolver.CanPay(startPool, cost, additionalTax, action.XValue, genericReduction, availableLife))
            return;

        var plan = AutoTapSolver.SolveWithPool(state, player, cost, additionalTax, action.XValue,
            genericReduction, startPool, availableLife, SpellCastValidator.CollectAutoTapExclusions(action));
        if (!plan.CanAfford) return;

        foreach (var step in plan.Taps)
            ExecuteTapForMana(state, new TapPermanentForManaAction(player.PlayerId, step.PermanentId, step.ChosenColor), events);
    }
}
