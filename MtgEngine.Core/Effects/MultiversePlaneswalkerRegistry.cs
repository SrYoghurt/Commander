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

        // Estática de reducción {2} para hechizos incoloros vive en SpellCostCalculator. Pendiente: +1 (exiliar boca abajo + Espíritu 2/2).
        map["Ugin, the Ineffable"] =
        [
            new ActivatedAbilityDefinition(0, "-3: Destruir permanente de uno o más colores", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.ColoredPermanent,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))
        ];

        // Estática de duplicación de fichas vive en TokenReplacementRegistry. Aproximación: vuelo del 0 dura hasta fin de turno.
        map["Elspeth, Storm Slayer"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Crear ficha Soldado 1/1 blanca", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchThreeRules.ResolveElspethPlusOne),
            new ActivatedAbilityDefinition(1, "0: Contador +1/+1 y vuelo a tus criaturas", SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchThreeRules.ResolveElspethZero),
            new ActivatedAbilityDefinition(2, "-3: Destruir criatura de un oponente con valor de maná 3 o más", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.OpponentCreatureWithManaValueThreeOrMore,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e))
        ];

        map["Ugin, the Spirit Dragon"] =
        [
            new ActivatedAbilityDefinition(0, "+2: 3 de daño a cualquier objetivo", LoyaltyDelta: 2, SorcerySpeedOnly: true,
                TargetKind: TargetKind.CreatureOrPlayer,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DamageTarget(s, i, 3, e)),
            new ActivatedAbilityDefinition(1, "-X: Exiliar cada permanente de color con valor de maná X o menos", SorcerySpeedOnly: true,
                IsVariableLoyaltyX: true, Resolve: PlaneswalkerBatchThreeRules.ResolveUginSpiritDragonMinusX),
            new ActivatedAbilityDefinition(2, "-10: Ganar 7 vidas, robar 7 cartas y poner hasta 7 permanentes de tu mano", LoyaltyDelta: -10, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFourRules.ResolveUginSpiritDragonMinusTen)
        ];

        // Pendiente: 0 proliferar y -2 (convertir una criatura en Tesoro).
        map["Vraska, Betrayal's Sting"] =
        [
            new ActivatedAbilityDefinition(0, "0: Robar una carta y perder 1 vida", SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchThreeRules.ResolveVraskaZero),
            new ActivatedAbilityDefinition(1, "-9: El jugador objetivo queda con 9 contadores de veneno", LoyaltyDelta: -9, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Player, Resolve: PlaneswalkerBatchThreeRules.ResolveVraskaMinusNine)
        ];

        // Pendiente: -6 (emblema que da control de permanentes objetivo de tus hechizos).
        map["Dack Fayden"] =
        [
            new ActivatedAbilityDefinition(0, "+1: El jugador objetivo roba dos cartas y descarta dos", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Player, Resolve: PlaneswalkerBatchFourRules.ResolveDackPlusOne),
            new ActivatedAbilityDefinition(1, "-2: Ganar el control de un artefacto objetivo", LoyaltyDelta: -2, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Artifact, Resolve: PlaneswalkerBatchFourRules.ResolveGainControlOfTarget)
        ];

        // Pendiente: -1 (enderezar hasta cuatro permanentes objetivo) y -10 (emblema de lealtad a velocidad de instantáneo).
        map["Teferi, Temporal Archmage"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Mirar las dos primeras cartas; una a la mano y otra al fondo", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFourRules.ResolveTeferiPlusOne)
        ];

        // Pendiente: restricción de ataque estática, +1 (exiliar y devolver en el final de turno) y -4 (sacrificar criaturas no elegidas).
        map["The Eternal Wanderer"] =
        [
            new ActivatedAbilityDefinition(0, "0: Crear un Samurái 2/2 con dañar dos veces", SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFourRules.ResolveEternalWandererZero)
        ];

        // Pendiente: +2 (criaturas 0/3 sin habilidades hasta tu próximo turno), la reducción de coste del -2 y el -8 (emblema).
        map["Will Kenrith"] =
        [
            new ActivatedAbilityDefinition(0, "-2: El jugador objetivo roba dos cartas", LoyaltyDelta: -2, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Player, Resolve: PlaneswalkerBatchFourRules.ResolveWillMinusTwo)
        ];

        // Estática contra artefactos rivales vive en StaticPermissionRules. El -2 solo cubre artefactos propios en el exilio.
        map["Karn, the Great Creator"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Un artefacto objetivo se vuelve criatura con fuerza y resistencia iguales a su valor de maná", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Artifact, Resolve: PlaneswalkerBatchFiveRules.ResolveKarnPlusOne),
            new ActivatedAbilityDefinition(1, "-2: Poner en tu mano un artefacto tuyo del exilio", LoyaltyDelta: -2, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFiveRules.ResolveKarnMinusTwo)
        ];

        // Pendiente: -9 (7 de daño, descartar 7 y sacrificar 7).
        map["Nicol Bolas, Planeswalker"] =
        [
            new ActivatedAbilityDefinition(0, "+3: Destruir permanente no criatura objetivo", LoyaltyDelta: 3, SorcerySpeedOnly: true,
                TargetKind: TargetKind.NoncreaturePermanent,
                Resolve: (s, i, _, e) => InteractionEffectHandlers.DestroyTarget(s, i, false, false, 0, e)),
            new ActivatedAbilityDefinition(1, "-2: Ganar el control de una criatura objetivo", LoyaltyDelta: -2, SorcerySpeedOnly: true,
                TargetKind: TargetKind.Creature, Resolve: PlaneswalkerBatchFourRules.ResolveGainControlOfTarget)
        ];

        // Pendiente: -2 (devolver un artefacto o criatura por cada oponente) y el robo en la fase de robo rival.
        map["The Theorist, Jace Beleren"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Crear una ficha Ilusión 1/1 azul", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFiveRules.ResolveTheoristPlusOne),
            new ActivatedAbilityDefinition(1, "-6: Robar tres cartas y poner contadores +1/+1 según tu mano", LoyaltyDelta: -6, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFiveRules.ResolveTheoristMinusSix)
        ];

        // Pendiente: habilidad estática de combate rival.
        map["Jace, Multiverse Architect"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Robar dos cartas y poner una de tu mano al fondo de la biblioteca", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchFiveRules.ResolveJaceArchitectPlusOne),
            new ActivatedAbilityDefinition(1, "-3: Exiliar otra criatura o planeswalker tuyo y poner en juego la primera criatura o planeswalker de tu biblioteca", LoyaltyDelta: -3,
                SorcerySpeedOnly: true, CannotTargetSelf: true, TargetKind: TargetKind.ControlledCreatureOrPlaneswalker,
                Resolve: PlaneswalkerBatchFiveRules.ResolveJaceArchitectMinusThree)
        ];

        // Pendiente: +1 (Empower) y -3 (-5/-0 a los atacantes hasta tu próximo turno).
        map["Jace, Reality Sculptor"] =
        [
            new ActivatedAbilityDefinition(0, "0: Exiliar todas las cartas de la biblioteca de cada oponente salvo la del fondo (25+ lealtad entre tus Jaces)",
                SorcerySpeedOnly: true, ExtraValidator: PlaneswalkerBatchFiveRules.ValidateJaceRealitySculptorZero,
                Resolve: PlaneswalkerBatchFiveRules.ResolveJaceRealitySculptorZero)
        ];

        // Pendiente: disparador de fin de turno (lealtad a otro planeswalker) y maná restringido de la ficha Mago.
        map["Commodore Guff"] =
        [
            new ActivatedAbilityDefinition(0, "+1: Crear una ficha Mago 1/1 roja", LoyaltyDelta: 1, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchSixRules.ResolveGuffPlusOne),
            new ActivatedAbilityDefinition(1, "-3: Robar X cartas y hacer X de daño a cada oponente (X = tus planeswalkers)", LoyaltyDelta: -3, SorcerySpeedOnly: true,
                Resolve: PlaneswalkerBatchSixRules.ResolveGuffMinusThree)
        ];
    }
}
