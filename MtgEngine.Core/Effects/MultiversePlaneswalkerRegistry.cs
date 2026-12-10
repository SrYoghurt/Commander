using MtgEngine.Core.Mana;

namespace MtgEngine.Core.Effects;

/// <summary>
/// P-21: planeswalkers del mazo Multiverse Reforged. Solo se registran las habilidades de lealtad cuyo efecto
/// el motor ya resuelve; las que faltan figuran en los comentarios de cada carta y en el doc 07.
/// </summary>
internal static class MultiversePlaneswalkerRegistry
{
    public static void Register(Dictionary<string, IReadOnlyList<ActivatedAbilityDefinition>> map)
    {
        // Pendiente: +1 (exiliar la carta superior y poder lanzarla; si no, 2 de daño a cada oponente) y -7 (emblema).
        map["Chandra, Torch of Defiance"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Agregar {R}{R}", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: (s, i, _, e) => ResourceEffectHandlers.AddMana(s, i.ControllerId, ManaColor.Red, 2, e)),
            new ActivatedAbilityDefinition(1, "-3: 4 de daño a criatura objetivo", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Creature,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DamageTarget(s, i, 4, e))
        ];

        // Pendiente: +1 (contador de forma fantasmal) y -7 (emblema que lanza hechizos legendarios gratis).
        map["Kaya the Inexorable"] =
        [
            new ActivatedAbilityDefinition(0, "-3: Exiliar permanente no-tierra objetivo", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.NonlandPermanent,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.ExileTarget(s, i, false, false, e))
        ];

        // La habilidad estática (crear un Cadet al activar una habilidad de lealtad) se emula dentro de cada resolución.
        map["Ajani Unrelenting"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Criaturas +1/+0 y Haste hasta fin de turno", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: AjaniUnrelentingRules.ResolvePlusOne),
            new ActivatedAbilityDefinition(1, "-2: Descartar la mano y robar una carta por criatura", LoyaltyDelta: -2, SorcerySpeedOnly: true,
                Resolve: AjaniUnrelentingRules.ResolveMinusTwo),
            new ActivatedAbilityDefinition(2, "-3: 4 de daño a cada criatura salvo tus fichas", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                Resolve: AjaniUnrelentingRules.ResolveMinusThree)
        ];

        // Pendiente: +2 (mirar la carta superior de la biblioteca de un jugador y poder ponerla al fondo).
        map["Jace, the Mind Sculptor"] =
        [
            new ActivatedAbilityDefinition(0, "0: Robar tres cartas y poner dos en la parte superior de la biblioteca", SorcerySpeedOnly: true,
                Resolve: JaceMindSculptorRules.ResolveZero),
            new ActivatedAbilityDefinition(1, "-1: Devolver criatura objetivo a la mano de su dueño", LoyaltyDelta: -1, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Creature, Resolve: JaceMindSculptorRules.ResolveMinusOne),
            new ActivatedAbilityDefinition(2, "-12: Exiliar la biblioteca de un jugador y barajar su mano en ella", LoyaltyDelta: -12, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Player, Resolve: JaceMindSculptorRules.ResolveMinusTwelve)
        ];

        // Pendiente: habilidad estática (todas las habilidades de lealtad de otros planeswalkers), +1 (robar y exiliar de cada oponente) y -8.
        map["Nicol Bolas, Dragon-God"] =
        [
            new ActivatedAbilityDefinition(0, "-3: Destruir criatura o planeswalker objetivo", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.CreatureOrPlaneswalker,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))
        ];
    }
}
