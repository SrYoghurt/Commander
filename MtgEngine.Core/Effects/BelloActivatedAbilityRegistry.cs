using MtgEngine.Core.Cards;
using MtgEngine.Core.Events;
using MtgEngine.Core.Mana;
using MtgEngine.Core.State;

namespace MtgEngine.Core.Effects;

/// <summary>
/// Habilidades activadas de cartas del mazo Bello (P-21):
/// Keen-Eyed Curator, Giggling Skitterspike (Monstrosity 5), Earthrumbler,
/// Vibranium Mining Mech, ficha Vibranium y Asceticism (Regenerar).
/// </summary>
internal static class BelloActivatedAbilityRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        // P-21: Keen-Eyed Curator — {1}: Exiliar carta objetivo de un cementerio y vincularla.
        map["Keen-Eyed Curator"] =
        [
            new ActivatedAbilityDefinition(0, "{1}: Exiliar carta objetivo de un cementerio",
                ManaCost: "{1}", TargetKind: TargetKind.CardInGraveyard,
                Resolve: (s, i, _, e) =>
                {
                    if (i.TargetIds.Count == 0 || !s.Cards.TryGetValue(i.TargetIds[0], out var target)
                        || target.CurrentZone != Zone.Graveyard) return;
                    s.MoveCardZone(target.InstanceId, Zone.Exile);
                    e.Add(new ZoneChangedEvent(target.InstanceId, Zone.Graveyard, Zone.Exile));
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var curator)
                        && curator.CurrentZone == Zone.Battlefield
                        && !curator.ExiledLinkedCardIds.Contains(target.InstanceId))
                        curator.ExiledLinkedCardIds.Add(target.InstanceId);
                })
        ];

        // P-21: Giggling Skitterspike — {5}: Monstrosity 5.
        map["Giggling Skitterspike"] =
        [
            new ActivatedAbilityDefinition(0, "{5}: Monstrosity 5", ManaCost: "{5}",
                Resolve: (s, i, _, e) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var spike)
                        || spike.CurrentZone != Zone.Battlefield || spike.IsMonstrous) return;
                    spike.IsMonstrous = true;
                    PermanentLifecycleHelper.AddCounters(spike, i.ControllerId, CounterType.PlusOnePlusOne, 5, e);
                })
        ];

        // P-21: Earthrumbler — Exiliar artefacto o criatura de tu cementerio: animar como 7/6 hasta fin de turno.
        map["Earthrumbler"] =
        [
            new ActivatedAbilityDefinition(0, "Exiliar artefacto o criatura del cementerio: Animar hasta fin de turno",
                ExileFromOwnGraveyardTypes: ["Artifact", "Creature"],
                Resolve: (s, i, _, _) =>
                {
                    if (!s.Cards.TryGetValue(i.SourceInstanceId, out var vehicle) || vehicle.CurrentZone != Zone.Battlefield) return;
                    var pow = int.TryParse(CardFaceHelper.GetBasePower(vehicle), out var p) ? p : 7;
                    var tgh = int.TryParse(CardFaceHelper.GetBaseToughness(vehicle), out var t) ? t : 6;
                    vehicle.AnimationEffect = new PermanentAnimationEffect(pow, tgh, [], [], ExpiresAtEndOfTurn: true);
                })
        ];

        // P-21: Vibranium Mining Mech — {2}: +1/+0 hasta fin de turno.
        map["Vibranium Mining Mech"] =
        [
            new ActivatedAbilityDefinition(0, "{2}: Obtiene +1/+0 hasta fin de turno", ManaCost: "{2}",
                Resolve: (s, i, _, _) =>
                {
                    if (s.Cards.TryGetValue(i.SourceInstanceId, out var mech) && mech.CurrentZone == Zone.Battlefield)
                        mech.UntilEndOfTurnPowerBonus++;
                })
        ];

        // P-21: Ficha Vibranium — {T}: Añadir {C} solo para lanzar hechizos de artefacto.
        map["Vibranium"] =
        [
            new ActivatedAbilityDefinition(0, "{T}: Añadir {C} (solo para hechizos de artefacto)",
                RequiresTap: true, IsManaAbility: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddArtifactSpellMana(s, i.ControllerId, ManaColor.Colorless, 1, e))
        ];

        // P-21: Asceticism — {1}{G}: Regenerar criatura objetivo.
        map["Asceticism"] =
        [
            new ActivatedAbilityDefinition(0, "{1}{G}: Regenerar criatura objetivo",
                ManaCost: "{1}{G}", TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, _) =>
                {
                    if (i.TargetIds.Count > 0 && s.Cards.TryGetValue(i.TargetIds[0], out var target)
                        && target.CurrentZone == Zone.Battlefield)
                        target.RegenerationShields++;
                })
        ];
    }
}
