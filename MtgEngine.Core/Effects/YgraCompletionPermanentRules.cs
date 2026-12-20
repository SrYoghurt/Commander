using MtgEngine.Core.Cards;
using MtgEngine.Core.Engine;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: Habilidades activadas, estáticas y disparadores para Altar of Dementia, Gyome,
/// Night of the Sweets' Revenge, Necropotence, Insatiable Frugivore y Legolas's Quick Reflexes.
/// </summary>
internal static class YgraCompletionPermanentRules
{
    private const string NightOfSweetsName = "Night of the Sweets' Revenge";
    private const string NecropotenceName = "Necropotence";

    public static void RegisterActivatedAbilities(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Altar of Dementia"] =
        [
            new ActivatedAbilityDefinition(
                0, "Sacrificar criatura: jugador objetivo muele igual a su fuerza",
                SacrificeControlledType: "Creature", TargetKind: TargetKind.Player,
                Resolve: (s, i, _, e) =>
                {
                    if (i.TargetIds.Count == 0 || i.SacrificedPower <= 0) return;
                    PermanentLifecycleHelper.MillCards(s, i.TargetIds[0], i.SacrificedPower, e);
                })
        ];

        map["Gyome, Master Chef"] =
        [
            new ActivatedAbilityDefinition(
                0, "{1}, Sacrificar Food: criatura gana Indestructible y se gira",
                ManaCost: "{1}", SacrificeControlledType: "Food", TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, e) =>
                {
                    if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var target)
                        || target.CurrentZone != Zone.Battlefield) return;
                    target.UntilEndOfTurnKeywords.Add("Indestructible");
                    if (!target.IsTapped) { target.IsTapped = true; e.Add(new PermanentTappedEvent(target.InstanceId, true)); }
                })
        ];

        map[NightOfSweetsName] =
        [
            new ActivatedAbilityDefinition(
                0, "{5}{G}{G}, Sacrificar: tus criaturas ganan +X/+X (X = Foods propios)",
                ManaCost: "{5}{G}{G}", SacrificeSelf: true, SorcerySpeedOnly: true,
                Resolve: (s, i, _, _) =>
                {
                    var x = s.Battlefield.Count(id =>
                    {
                        var c = s.GetCard(id);
                        return c.ControllerId == i.ControllerId
                            && CardCharacteristicEvaluator.GetEffectiveSubtypes(s, c).Any(st => st.Equals("Food", StringComparison.OrdinalIgnoreCase));
                    });
                    if (x <= 0) return;
                    foreach (var id in s.Battlefield)
                    {
                        var creature = s.GetCard(id);
                        if (creature.ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, creature))
                        {
                            creature.UntilEndOfTurnPowerBonus += x;
                            creature.UntilEndOfTurnToughnessBonus += x;
                        }
                    }
                })
        ];

        map[NecropotenceName] =
        [
            new ActivatedAbilityDefinition(
                0, "Pagar 1 vida: exiliar tope bocabajo (va a mano en tu End Step)",
                LifeCost: 1,
                Resolve: (s, i, _, e) =>
                {
                    var player = s.GetPlayer(i.ControllerId);
                    if (player.Library.Count == 0) return;
                    var topId = player.Library[^1];
                    s.MoveCardZone(topId, Zone.Exile);
                    player.NecropotenceExiledCardIds.Add(topId);
                    e.Add(new ZoneChangedEvent(topId, Zone.Library, Zone.Exile));
                })
        ];

        map["Insatiable Frugivore"] =
        [
            new ActivatedAbilityDefinition(
                0, "{3}{B}, Sacrificar X Foods: tus criaturas ganan +X/+0 y Menace",
                ManaCost: "{3}{B}", SacrificeControlledType: "Food", SacrificeCountEqualsX: true,
                Resolve: (s, i, _, _) =>
                {
                    var x = Math.Max(0, i.XValue);
                    if (x == 0) return;
                    foreach (var id in s.Battlefield)
                    {
                        var creature = s.GetCard(id);
                        if (creature.ControllerId == i.ControllerId && CardCharacteristicEvaluator.IsCreature(s, creature))
                        {
                            creature.UntilEndOfTurnPowerBonus += x;
                            creature.UntilEndOfTurnKeywords.Add("Menace");
                        }
                    }
                })
        ];
    }

    public static void RegisterTriggers(Dictionary<string, IReadOnlyList<TriggerDefinition>> map)
    {
        map["Gyome, Master Chef"] =
        [
            new TriggerDefinition(
                "gyome_track_nontoken_etb", TriggerKind.EntersBattlefield, "Rastrear criaturas no ficha",
                (s, self, ev) => ev is PermanentEnteredBattlefieldEvent pe
                    && pe.ControllerId == self.ControllerId
                    && s.Cards.TryGetValue(pe.PermanentId, out var c)
                    && !c.IsToken && CardCharacteristicEvaluator.IsCreature(s, c),
                (s, i, _) => s.GetPlayer(i.ControllerId).NontokenCreaturesEnteredThisTurn++),
            new TriggerDefinition(
                "gyome_end_step_foods", TriggerKind.EndStep, "End Step: crear Foods por no-fichas",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).NontokenCreaturesEnteredThisTurn > 0,
                (s, i, e) =>
                {
                    var count = s.GetPlayer(i.ControllerId).NontokenCreaturesEnteredThisTurn;
                    if (count > 0) ResourceEffectHandlers.CreateTokens(s, i.ControllerId, count, "Food", 0, 0, e, "Artifact Token — Food");
                })
        ];

        map[NightOfSweetsName] =
        [
            new TriggerDefinition(
                "night_of_sweets_etb", TriggerKind.EntersBattlefield, "ETB: crear Food",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Food", 0, 0, e, "Artifact Token — Food"))
        ];

        map[NecropotenceName] =
        [
            new TriggerDefinition(
                "necropotence_end_step_return", TriggerKind.EndStep, "End Step: mover cartas exiliadas a la mano",
                (s, self, ev) => ev is PhaseChangedEvent { Step: TurnStep.EndStep }
                    && s.Players[s.ActivePlayerIndex].PlayerId == self.ControllerId
                    && s.GetPlayer(self.ControllerId).NecropotenceExiledCardIds.Count > 0,
                (s, i, e) =>
                {
                    var player = s.GetPlayer(i.ControllerId);
                    foreach (var cardId in player.NecropotenceExiledCardIds.ToArray())
                    {
                        player.NecropotenceExiledCardIds.Remove(cardId);
                        if (!s.Cards.TryGetValue(cardId, out var c) || c.CurrentZone != Zone.Exile) continue;
                        s.MoveCardZone(cardId, Zone.Hand);
                        e.Add(new ZoneChangedEvent(cardId, Zone.Exile, Zone.Hand));
                    }
                })
        ];

        map["Insatiable Frugivore"] =
        [
            new TriggerDefinition(
                "insatiable_frugivore_etb", TriggerKind.EntersBattlefield, "ETB: Food (opcional exiliar 3 para repetir)",
                (_, self, ev) => ev is PermanentEnteredBattlefieldEvent pe && pe.PermanentId == self.InstanceId,
                (s, i, e) => YgraCompletionOptionRules.TriggerFrugivoreFoodLoop(s, i.ControllerId, e))
        ];
    }

    public static bool GrantsFoodGreenMana(GameState state, CardInstance card, IReadOnlyList<string> effectiveSubtypes) =>
        card.CurrentZone == Zone.Battlefield
        && effectiveSubtypes.Any(st => st.Equals("Food", StringComparison.OrdinalIgnoreCase))
        && state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == card.ControllerId
                && CardFaceHelper.GetName(c).Equals(NightOfSweetsName, StringComparison.OrdinalIgnoreCase);
        });

    public static bool SkipsDrawStep(GameState state, int playerId) =>
        state.Battlefield.Any(id =>
        {
            var c = state.GetCard(id);
            return c.ControllerId == playerId
                && CardFaceHelper.GetName(c).Equals(NecropotenceName, StringComparison.OrdinalIgnoreCase);
        });

    public static void HandleDynamicTriggers(GameState state, GameEvent ev, List<GameEvent> events)
    {
        if (ev is ZoneChangedEvent { FromZone: Zone.Hand, ToZone: Zone.Graveyard } zc
            && state.Cards.TryGetValue(zc.CardInstanceId, out var discarded)
            && discarded.CurrentZone == Zone.Graveyard
            && SkipsDrawStep(state, discarded.OwnerId))
        {
            state.MoveCardZone(discarded.InstanceId, Zone.Exile);
            events.Add(new ZoneChangedEvent(discarded.InstanceId, Zone.Graveyard, Zone.Exile));
            return;
        }

        if (ev is not PermanentTappedEvent { IsTapped: true } tapped) return;
        if (!state.Cards.TryGetValue(tapped.PermanentId, out var source)
            || source.CurrentZone != Zone.Battlefield
            || !source.HasLegolasReflexesTriggerThisTurn) return;

        var power = Math.Max(0, CardCharacteristicEvaluator.GetEffectivePower(state, source));
        if (power <= 0) return;
        TargetChoiceManager.Queue(
            state, source.ControllerId, source.InstanceId, "Legolas's Quick Reflexes",
            $"Elige hasta 1 criatura para recibir {power} daño",
            TargetKind.Creature, TargetChoiceEffectKind.DealDamage, power, isOptional: true, events);
    }
}
