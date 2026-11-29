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
                land.UntilEndOfTurnPowerBonus += 5;
                land.UntilEndOfTurnToughnessBonus += 5;
                land.UntilEndOfTurnKeywords.Add("Haste");
                e.Add(new PermanentTappedEvent(land.InstanceId, false));
            }),
            new ActivatedAbilityDefinition(1, "-3: Devolver carta del cementerio a mano", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
            {
                var gy = s.GetPlayer(i.ControllerId).Graveyard;
                if (gy.Count == 0) return;
                var cardId = gy[^1];
                s.MoveCardZone(cardId, Zone.Hand);
                e.Add(new ZoneChangedEvent(cardId, Zone.Graveyard, Zone.Hand));
            })
        ];

        map["Wrenn and Seven"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Revelar 4, tierras a mano", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennPlusOne),
            new ActivatedAbilityDefinition(1, "0: Tierras de mano al campo giradas", LoyaltyDelta: 0, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveWrennZero),
            new ActivatedAbilityDefinition(2, "-3: Crear Treefolk X/X Reach", LoyaltyDelta: -3, SorcerySpeedOnly: true, Resolve: (s, i, _, e) =>
            {
                var lands = s.Battlefield.Count(id => s.GetCard(id).ControllerId == i.ControllerId && CardFaceHelper.IsLand(s.GetCard(id)));
                ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Treefolk", lands, lands, e);
            })
        ];

        map["Nissa, Sage Animist"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Revelar tope (tierra al campo o mano)", LoyaltyDelta: 1, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveNissaSagePlusOne),
            new ActivatedAbilityDefinition(1, "-2: Crear Ashaya 4/4 Elemental", LoyaltyDelta: -2, SorcerySpeedOnly: true, Resolve: (s, i, _, e) => ResourceEffectHandlers.CreateToken(s, i.ControllerId, "Ashaya, the Awoken World", 4, 4, e, "Legendary Creature Token — Elemental", supertypes: ["Legendary"])),
            new ActivatedAbilityDefinition(2, "-7: Animar hasta 6 tierras 6/6", LoyaltyDelta: -7, SorcerySpeedOnly: true, Resolve: PlaneswalkerAndEquipHandlers.ResolveNissaSageMinusSeven)
        ];
    }
}
