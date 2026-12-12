using MtgEngine.Core.Cards;
using MtgEngine.Core.Effects;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Engine;

internal sealed record TriggerEventContext(
    IReadOnlyList<TriggerKind> Kinds,
    int TriggerValue,
    int? TriggeredPlayerId,
    IReadOnlyList<int> TargetIds,
    BattlefieldLayerContext? LayerContext);

internal static class TriggerEventClassifier
{
    public static TriggerEventContext Classify(GameState state, GameEvent gameEvent)
    {
        var kinds = GetKinds(state, gameEvent);
        if (kinds.Count == 0) return new TriggerEventContext(kinds, 0, null, [], null);
        return new TriggerEventContext(
            kinds,
            GetTriggerValue(state, gameEvent),
            GetTriggeredPlayerId(state, gameEvent),
            GetTargetIds(gameEvent),
            kinds.Contains(TriggerKind.CombatDamageToPlayer) ? BattlefieldLayerContext.Create(state) : null);
    }

    private static IReadOnlyList<TriggerKind> GetKinds(GameState state, GameEvent gameEvent) => gameEvent switch
    {
        PermanentEnteredBattlefieldEvent entered => CardFaceHelper.IsLand(state.GetCard(entered.PermanentId))
            ? [TriggerKind.EntersBattlefield, TriggerKind.Landfall]
            : [TriggerKind.EntersBattlefield],
        ZoneChangedEvent { FromZone: Zone.Battlefield, ToZone: Zone.Graveyard } changed =>
            CardTypeHelper.IsLand(state.GetCard(changed.CardInstanceId).Definition)
                ? [TriggerKind.Dies, TriggerKind.LandToGraveyard, TriggerKind.LeavesBattlefield]
                : [TriggerKind.Dies, TriggerKind.LeavesBattlefield],
        ZoneChangedEvent { FromZone: Zone.Battlefield } => [TriggerKind.LeavesBattlefield],
        ZoneChangedEvent { FromZone: Zone.Graveyard } => [TriggerKind.CardLeftGraveyard],
        ZoneChangedEvent { ToZone: Zone.Graveyard } changed => GetNonBattlefieldGraveyardKinds(state.GetCard(changed.CardInstanceId).Definition),
        PermanentSacrificedEvent => [TriggerKind.Sacrificed],
        AttackersDeclaredEvent => [TriggerKind.Attacks],
        BlockersDeclaredEvent => [TriggerKind.Blocks],
        SpellPutOnStackEvent { FromZone: Zone.Exile } => [TriggerKind.SpellCast, TriggerKind.Targeted, TriggerKind.CardPlayedFromExile],
        SpellPutOnStackEvent => [TriggerKind.SpellCast, TriggerKind.Targeted],
        LandPlayedFromExileEvent => [TriggerKind.CardPlayedFromExile],
        ManaExpendedEvent => [TriggerKind.ManaExpended],
        AbilityActivatedEvent => [TriggerKind.Targeted],
        SpellCounteredEvent => [TriggerKind.SpellCountered],
        CountersAddedEvent => [TriggerKind.CountersAdded],
        PhaseChangedEvent { Step: TurnStep.Upkeep } => [TriggerKind.Upkeep],
        PhaseChangedEvent { Step: TurnStep.Draw } => [TriggerKind.DrawStep],
        PhaseChangedEvent { Step: TurnStep.Main1 } => [TriggerKind.PrecombatMain],
        PhaseChangedEvent { Step: TurnStep.BeginningOfCombat } => [TriggerKind.BeginningOfCombat],
        PhaseChangedEvent { Step: TurnStep.EndStep } => [TriggerKind.EndStep],
        CardDrawnEvent => [TriggerKind.CardDrawn],
        PermanentTappedEvent { IsTapped: true } tapped when CardFaceHelper.IsLand(state.GetCard(tapped.PermanentId)) => [TriggerKind.LandTappedForMana],
        LifeChangedEvent life when life.NewLife < life.OldLife => [TriggerKind.OpponentLostLife],
        DamageDealtEvent { IsCombatDamage: true, Amount: > 0 } damage when state.Players.Any(player => player.PlayerId == damage.TargetId)
            => [TriggerKind.CombatDamageToPlayer, TriggerKind.DamageDealt],
        DamageDealtEvent { Amount: > 0 } => [TriggerKind.DamageDealt],
        _ => []
    };

    private static int GetTriggerValue(GameState state, GameEvent gameEvent) => gameEvent switch
    {
        SpellPutOnStackEvent spell => GetSpellManaValue(state, spell),
        PermanentEnteredBattlefieldEvent entered => state.GetCard(entered.PermanentId).KickedTimes,
        DamageDealtEvent damage => damage.Amount,
        LifeChangedEvent life => life.OldLife - life.NewLife,
        CountersAddedEvent counters => counters.Amount,
        _ => 0
    };

    private static int? GetTriggeredPlayerId(GameState state, GameEvent gameEvent) => gameEvent switch
    {
        CardDrawnEvent drawn => drawn.PlayerId,
        PermanentEnteredBattlefieldEvent entered => entered.ControllerId,
        SpellPutOnStackEvent spell => spell.ControllerId,
        LandPlayedFromExileEvent land => land.PlayerId,
        AbilityActivatedEvent ability => ability.ControllerId,
        SpellCounteredEvent countered => countered.CounteredByControllerId,
        CountersAddedEvent counters => counters.ControllerId,
        LifeChangedEvent life => life.PlayerId,
        PermanentTappedEvent tapped => state.GetCard(tapped.PermanentId).ControllerId,
        ZoneChangedEvent { FromZone: Zone.Battlefield } changed => state.GetCard(changed.CardInstanceId).LastBattlefieldControllerId,
        DamageDealtEvent damage when state.Players.Any(player => player.PlayerId == damage.TargetId) => damage.TargetId,
        _ => null
    };

    private static IReadOnlyList<int> GetTargetIds(GameEvent gameEvent) => gameEvent switch
    {
        DamageDealtEvent damage => [damage.TargetId],
        PermanentEnteredBattlefieldEvent entered => [entered.PermanentId],
        SpellPutOnStackEvent spell => [spell.StackItemId],
        AbilityActivatedEvent ability => [ability.StackItemId],
        CountersAddedEvent counters => [counters.TargetPermanentId],
        AttackersDeclaredEvent { AttackerToDefenderMap.Count: 1 } attackers => [attackers.AttackerToDefenderMap.Keys.First()],
        PermanentTappedEvent tapped => [tapped.PermanentId],
        _ => []
    };

    private static IReadOnlyList<TriggerKind> GetNonBattlefieldGraveyardKinds(CardDefinition definition)
    {
        var isLand = CardTypeHelper.IsLand(definition);
        var isCreature = CardTypeHelper.IsCreature(definition);
        if (isLand && isCreature) return [TriggerKind.LandToGraveyard, TriggerKind.CreatureToGraveyard];
        if (isLand) return [TriggerKind.LandToGraveyard];
        if (isCreature) return [TriggerKind.CreatureToGraveyard];
        return [];
    }

    private static int GetSpellManaValue(GameState state, SpellPutOnStackEvent spell)
    {
        var xValue = state.Stack.FirstOrDefault(item => item.StackItemId == spell.StackItemId)?.XValue ?? 0;
        return (int)state.GetCard(spell.CardInstanceId).Definition.ManaValue + xValue;
    }
}