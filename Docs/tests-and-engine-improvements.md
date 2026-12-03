# Sugerencias para mejorar tests y motor — Commander

## Objetivo

Mejorar la calidad de `MtgEngine.Tests/Engine` y aumentar la robustez y mantenibilidad de `MtgEngine.Core`.

## Estado de avance

Actualizado tras el commit `0fb3d2e` (cierra el issue #1).

### Aplicado

- [x] `ActionExecutionResult` expone `ErrorCode` tipado (`ActionErrorCode`) además de `ErrorReason`; `Fail` acepta código, mensaje o `ActionValidationError`.
- [x] `StackResolver` ya no compara por nombre `Eldritch Evolution`: usa `StackItem.SacrificedManaValue`, `StackItem.DiscardedNonlandCard` y `SpellEffectDefinition.ExileOnResolve`.
- [x] Los costes que mueven cartas al cementerio emiten la zona de origen real (`MoveToGraveyardAsCost`).
- [x] `ActionValidator` dividido en `LandAndManaActionValidator` y `SpellCastValidator`; `LandAndManaActionExecutor` extraído de `GameEngine`.
- [x] Tests divididos (`TurnStructureTests`, `LandPlayTests`, `StackAndCommanderTaxTests`) y reforzados los de combate, mulligan y undo de maná. Según el commit: 144/144 pruebas aprobadas.
- [x] Corrección de la asignación combinada de daño en `CombatDamageResolver` (CR 510.1c), según el commit.

### Pendiente

- [ ] `StackResolver` conserva 4 `InvalidOperationException` (habilidad activada no encontrada, habilidad de mano no encontrada y dos fallos de pago de maná). Si son invariantes, capturarlas en un único punto de `GameEngine` y restaurar el snapshot de undo para no dejar el estado a medias.
- [ ] `PutHandAbilityOnStack` emite `ZoneChangedEvent` con `Zone.Hand` fijo; usar `card.CurrentZone` antes de mover la carta.
- [ ] `ResolveTopOfStack` obtiene la carta fuente con `state.GetCard` en dos ramas; probar el caso en que la fuente cambie de zona antes de resolver.
- [ ] Medir los archivos que más crecieron (`SpellCostCalculator`, `TriggerManager`, `LayerEvaluator`) contra el límite de 250 líneas de `GEMINI.md`.
- [ ] Verificar en `CombatDamageResolver` el caso de varios bloqueadores con Deathtouch y Trample, y simplificar `AnyCombatCreatureHasFirstOrDoubleStrike` con retorno temprano.
- [ ] Confirmar en los tests que los rechazos esperados comprueban `ErrorCode`, que LIFO se valida con `StackItemResolvedEvent` y que el Commander Tax se prueba con 3 y 4 maná.
- [ ] Evaluar la caché de costes parseados solo si el parseo resulta medible.

## Política de cartas hardcodeadas

Algunas cartas raras no se pueden expresar como datos y está bien implementarlas a mano. Para que no vuelvan a filtrarse al motor:

- El motor y los resolvers solo consultan propiedades declarativas (por ejemplo `ExileOnResolve`), nunca nombres de carta.
- Los nombres de carta viven únicamente en los registros (`SpellEffectRegistry`, `TutorSpellRegistry`, etc.).
- Cada carta implementada a mano lleva un comentario breve con el motivo.

## Problemas detectados originalmente en tests

### Aserciones débiles

- Uso frecuente de `Assert.True(result.IsSuccess)` sin validar `ErrorReason`.
- Rechazos esperados validados solo con `Assert.False(result.IsSuccess)`, sin comprobar el motivo.
- Resultados finales validados sin comprobar eventos o estados intermedios.
- Uso de `Assert.Contains` para eventos que deberían aparecer exactamente una vez.

### Tests de combate

- `TrampleDeathtouchLifelink_ShouldAssign1LethalAndTrampleRest` no verificaba que Deathtouch asignó exactamente 1 daño al bloqueador.
- `Blockers_ShouldValidateFlyingMenaceAndFirstStrike` no validaba el orden observable de First Strike.
- `Combat_ShouldAttackMultipleOpponentsAndTriggerLossAt21CommanderDamage` mutaba directamente `CommanderDamageReceived`.

### Tests de pila y maná

- `Stack_ShouldResolveLifoWithInstantResponseFromOpponent` no validaba el orden de resolución mediante eventos.
- `CommanderCastFromCommandZone_ShouldApplyPlusTwoTaxOnSubsequentCasts` no acotaba el impuesto a exactamente `+2`.

## Acciones recomendadas en tests

1. Crear helper `AssertSuccess` que valide éxito y muestre `ErrorReason`.
2. Validar `ErrorCode` o `ErrorReason` en toda acción que deba fallar.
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

- Mover reglas especiales a metadatos de `CardDefinition` o al registro de efectos (hecho para `Eldritch Evolution`).
- Considerar cachear costes parseados si `ManaCostParser` es determinista e inmutable.

### `ActionExecutionResult`

- Opcionalmente usar una lista vacía compartida en `Fail`.

## Prioridad actual

1. Manejar de forma centralizada las excepciones de pago en `StackResolver`.
2. Corregir el origen fijo `Zone.Hand` en `PutHandAbilityOnStack`.
3. Verificar `CombatDamageResolver` con Deathtouch y Trample con varios bloqueadores.
4. Revisar que los tests usen `ErrorCode`, eventos de daño y eventos de resolución.
5. Medir el tamaño de los archivos que más crecieron.
