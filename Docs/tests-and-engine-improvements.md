# Sugerencias para mejorar tests y motor — Commander

## Objetivo

Mejorar la calidad de `MtgEngine.Tests/Engine` y aumentar la robustez y mantenibilidad de `MtgEngine.Core`.

## Problemas detectados en tests

### Aserciones débiles

- Uso frecuente de `Assert.True(result.IsSuccess)` sin validar `ErrorReason`.
- Rechazos esperados validados solo con `Assert.False(result.IsSuccess)`, sin comprobar el motivo.
- Resultados finales validados sin comprobar eventos o estados intermedios.
- Uso de `Assert.Contains` para eventos que deberían aparecer exactamente una vez.

### Tests de combate

- `TrampleDeathtouchLifelink_ShouldAssign1LethalAndTrampleRest` no verifica que Deathtouch asignó exactamente 1 daño al bloqueador.
- `Blockers_ShouldValidateFlyingMenaceAndFirstStrike` no valida el orden observable de First Strike.
- `Combat_ShouldAttackMultipleOpponentsAndTriggerLossAt21CommanderDamage` muta directamente `CommanderDamageReceived`.

### Tests de pila y maná

- `Stack_ShouldResolveLifoWithInstantResponseFromOpponent` no valida el orden de resolución mediante eventos.
- `CommanderCastFromCommandZone_ShouldApplyPlusTwoTaxOnSubsequentCasts` no acota el impuesto a exactamente `+2`.

## Acciones recomendadas en tests

1. Crear helper `AssertSuccess` que valide éxito y muestre `ErrorReason`.
2. Validar `ErrorReason` en toda acción que deba fallar.
3. Usar `DamageDealtEvent` para comprobar daño a bloqueadores y jugadores.
4. Validar orden de `StackItemResolvedEvent` para LIFO.
5. Probar Commander Tax con 3 y 4 maná.
6. Evitar mutación directa del estado del juego en pruebas de integración.
7. Reemplazar bucles fijos de pases por condiciones explícitas de fase, prioridad o eventos.

## Mejoras propuestas en el motor

### `CombatDamageResolver`

- Simplificar `AnyCombatCreatureHasFirstOrDoubleStrike` con recorrido directo y short-circuit.
- Considerar exponer o documentar mejor el orden de las pasadas de First Strike y daño normal.
- Mantener eventos de daño como fuente principal para pruebas.

### `StackResolver`

- Eliminar comparaciones por nombre de carta, especialmente `Eldritch Evolution`.
- Mover reglas especiales a metadatos de `CardDefinition` o al registro de efectos.
- Validar la zona original antes de emitir `ZoneChangedEvent` en `PaySpellAdditionalCost`.
- Considerar cachear costes parseados si `ManaCostParser` es determinista e inmutable.

### `ActionExecutionResult`

- Considerar añadir un código de error tipado además de `ErrorReason`.
- Opcionalmente usar una lista vacía compartida en `Fail`.

## Prioridad

1. Corregir tests de First Strike y LIFO.
2. Añadir validación de `ErrorReason`.
3. Validar daño asignado mediante eventos.
4. Probar límites exactos del Commander Tax.
5. Eliminar nombres hardcodeados de cartas en `StackResolver`.
6. Mejorar validación de zonas en costes adicionales.
