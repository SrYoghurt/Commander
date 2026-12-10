using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Registro de habilidades de lealtad de Planeswalkers (incluyendo caras transformadas).
/// </summary>
internal static class PlaneswalkerAbilityRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        map["Lord Windgrace"] =
        [
            new ActivatedAbilityDefinition(0, "+2: Descartar 1, robar 1 (2 si tierra)", LoyaltyDelta: 2, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgracePlusTwo),
            new ActivatedAbilityDefinition(1, "-3: Devolver hasta 2 tierras del cementerio", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgraceMinusThree),
            new ActivatedAbilityDefinition(2, "-11: Destruir 6 no-tierras + 6 Cat 2/2", LoyaltyDelta: -11, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWindgraceUltimate)
        ];

        map["Nissa, Vital Force"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Enderezar tierra (5/5 Elemental)", LoyaltyDelta: 1, SorcerySpeedOnly: true, TargetKind: TargetKind.ControlledLand, Resolve: (s, i, _, e) =>
            {
                if (i.TargetIds.Count == 0) return;
                var land = s.GetCard(i.TargetIds[0]);
                land.IsTapped = false;
                land.AnimationEffect = new PermanentAnimationEffect(5, 5, ["Elemental"], ["Haste"], ExpiresAtEndOfTurn: false, ExpiresAtControllerTurnStartPlayerId: i.ControllerId);
                e.Add(new PermanentTappedEvent(land.InstanceId, false));
            }),
            new ActivatedAbilityDefinition(1, "-3: Devolver permanente del cementerio a mano", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveNissaVitalForceMinusThree),
            new ActivatedAbilityDefinition(2, "-6: Emblema (Landfall: robar 1 carta)", LoyaltyDelta: -6, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
                EmblemRules.GrantEmblem(s, i.ControllerId, EmblemKind.NissaLandfallDraw, "Nissa, Vital Force", "Whenever a land you control enters, you may draw a card.", e))
        ];

        map["Chandra, Awakened Inferno"] =
        [
            new ActivatedAbilityDefinition(0, "+2: Cada oponente recibe emblema de 1 daño en upkeep", LoyaltyDelta: 2, SorcerySpeedOnly: true, Resolve: ResolveChandraPlusTwo),
            new ActivatedAbilityDefinition(1, "-3: 3 daño a cada criatura no-Elemental", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: ResolveChandraMinusThree),
            new ActivatedAbilityDefinition(2, "-X: X daño a criatura o planeswalker (exilia si muere)", SorcerySpeedOnly: true, IsVariableLoyaltyX: true, TargetKind: TargetKind.CreatureOrPlaneswalker, Resolve: ResolveChandraMinusX)
        ];

        map["Ob Nixilis Reignited"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Robar 1 carta y perder 1 vida", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.DrawCards(s, i.ControllerId, 1, 1, e)),
            new ActivatedAbilityDefinition(1, "-3: Destruir criatura objetivo", LoyaltyDelta: -3, SorcerySpeedOnly: true, TargetKind: TargetKind.Creature, Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new ActivatedAbilityDefinition(2, "-8: Oponente recibe emblema (cada robo pierde 2 vidas)", LoyaltyDelta: -8, SorcerySpeedOnly: true, TargetKind: TargetKind.Player, Resolve: (s, i, _, e) =>
            {
                if (i.TargetIds.Count == 0 || i.TargetIds[0] == i.ControllerId) return;
                EmblemRules.GrantEmblem(s, i.TargetIds[0], EmblemKind.ObNixilisDrawLoseLife, "Ob Nixilis Reignited", "Whenever a player draws a card, you lose 2 life.", e);
            })
        ];

        map["Wrenn and Seven"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Revelar 4, tierras a mano", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennPlusOne),
            new ActivatedAbilityDefinition(1, "0: Tierras de mano al campo giradas", LoyaltyDelta: 0, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennZero),
            new ActivatedAbilityDefinition(2, "-3: Crear Treefolk */* Reach", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
            {
                var token = s.CreateCardInstance(new CardDefinition
                {
                    OracleId = "token:treefolk", ScryfallId = string.Empty, Name = "Treefolk",
                    TypeLine = "Creature Token — Treefolk", Types = ["Creature"], Subtypes = ["Treefolk"],
                    Keywords = ["Reach"], BasePower = "*", BaseToughness = "*", Colors = ["G"],
                    OracleText = "This token's power and toughness are each equal to the number of lands you control."
                }, i.ControllerId, Zone.Battlefield, isToken: true);
                token.HasSummoningSickness = true;
                e.Add(new PermanentEnteredBattlefieldEvent(token.InstanceId, token.Definition.Name, token.ControllerId, false));
            }),
            new ActivatedAbilityDefinition(3, "-8: Devolver permanentes del cementerio + Emblema sin límite de mano", LoyaltyDelta: -8, SorcerySpeedOnly: true, Resolve: ResolveWrennUltimate)
        ];

        map["Nissa, Sage Animist"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Revelar tope (tierra al campo o mano)", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveNissaSagePlusOne),
            new ActivatedAbilityDefinition(1, "-2: Crear Ashaya 4/4 Elemental", LoyaltyDelta: -2, SorcerySpeedOnly: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Ashaya, the Awoken World", 4, 4, e, "Legendary Creature Token — Elemental", supertypes: ["Legendary"], colors: ["G"])),
            new ActivatedAbilityDefinition(2, "-7: Animar hasta 6 tierras 6/6", LoyaltyDelta: -7, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveNissaSageMinusSeven)
        ];

        // P-21: cubre robo/reordenación, parpadeo de un permanente propio y transferencia direccional multijugador.
        map["Aminatou, the Fateshifter"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Robar una carta y poner una carta de tu mano en la parte superior de tu biblioteca",
                LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: AminatouPlaneswalkerRules.ResolvePlusOne),
            new ActivatedAbilityDefinition(1, "-1: Exiliar y devolver otro permanente que posees", LoyaltyDelta: -1,
                SorcerySpeedOnly: true, CannotTargetSelf: true, TargetKind: TargetKind.OwnedPermanent,
                Resolve: AminatouPlaneswalkerRules.ResolveMinusOne),
            new ActivatedAbilityDefinition(2, "-6: Elegir una dirección para transferir los permanentes no tierra", LoyaltyDelta: -6,
                SorcerySpeedOnly: true, Resolve: AminatouPlaneswalkerRules.ResolveMinusSix)
        ];

        // P-21: +2, 0 y -11 con valores de lealtad y resoluciones declaradas.
        map["Ugin, Eye of the Storms"] =
        [
            new ActivatedAbilityDefinition(0, "+2: Ganar 3 vidas y robar una carta", LoyaltyDelta: 2, SorcerySpeedOnly: true, Resolve: UginPlaneswalkerRules.ResolvePlusTwo),
            new ActivatedAbilityDefinition(1, "0: Agregar {C}{C}{C}", SorcerySpeedOnly: true, Resolve: UginPlaneswalkerRules.ResolveZero),
            new ActivatedAbilityDefinition(2, "-11: Exiliar cartas incoloras y poder lanzarlas gratis", LoyaltyDelta: -11, SorcerySpeedOnly: true, Resolve: UginPlaneswalkerRules.ResolveMinusEleven)
        ];

        MultiversePlaneswalkerRegistry.Register(map);
    }

    private static void ResolveChandraPlusTwo(GameState state, StackItem item, Mana.ManaColor? _, List<GameEvent> events)
    {
        foreach (var opp in state.Players.Where(p => p.PlayerId != item.ControllerId && !p.HasLost))
            EmblemRules.GrantEmblem(state, opp.PlayerId, EmblemKind.ChandraUpkeepDamage, "Chandra, Awakened Inferno", "At the beginning of your upkeep, this emblem deals 1 damage to you.", events);
    }

    private static void ResolveChandraMinusThree(GameState state, StackItem item, Mana.ManaColor? _, List<GameEvent> events)
    {
        var source = state.Cards.GetValueOrDefault(item.SourceInstanceId);
        foreach (var id in state.Battlefield.ToArray())
        {
            var card = state.GetCard(id);
            if (!CardCharacteristicEvaluator.IsCreature(state, card) || card.Definition.Subtypes.Any(st => st.Equals("Elemental", StringComparison.OrdinalIgnoreCase)))
                continue;
            var dmg = DamageReplacementCalculator.ComputeModifiedDamage(state, source, card.ControllerId, 3, isCombatDamage: false);
            card.DamageMarked += dmg;
            events.Add(new DamageDealtEvent(item.SourceInstanceId, id, dmg, false, false));
        }
    }

    private static void ResolveChandraMinusX(GameState state, StackItem item, Mana.ManaColor? _, List<GameEvent> events)
    {
        if (item.XValue <= 0 || item.TargetIds.Count == 0 || !state.Cards.TryGetValue(item.TargetIds[0], out var target)) return;
        InteractionEffectHandlers.DamageTarget(state, item, item.XValue, events);
        target.ExileIfDiesThisTurn = true;
    }

    private static void ResolveWrennUltimate(GameState state, StackItem item, Mana.ManaColor? _, List<GameEvent> events)
    {
        var player = state.GetPlayer(item.ControllerId);
        foreach (var cardId in player.Graveyard.ToArray())
        {
            if (CardTypeHelper.IsInstantOrSorcery(state.GetCard(cardId).Definition)) continue;
            state.MoveCardZone(cardId, Zone.Hand);
            events.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Hand));
        }
        EmblemRules.GrantEmblem(state, item.ControllerId, EmblemKind.WrennNoMaxHandSize, "Wrenn and Seven", "You have no maximum hand size.", events);
    }
}
