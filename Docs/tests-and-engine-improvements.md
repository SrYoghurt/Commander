# Sugerencias para mejorar tests y motor — Commander

## Objetivo

Mejorar la calidad de `MtgEngine.Tests/Engine` y aumentar la robustez y mantenibilidad de `MtgEngine.Core`.

## Estado de avance

Actualizado tras el commit `0fb3d2e` (cierra el issue #1) y los cambios de la rama `perplexity-dev`.

### Aplicado

- [x] `ActionExecutionResult` expone `ErrorCode` tipado (`ActionErrorCode`) además de `ErrorReason`; `Fail` acepta código, mensaje o `ActionValidationError`.
- [x] `StackResolver` ya no compara por nombre `Eldritch Evolution`: usa `StackItem.SacrificedManaValue`, `StackItem.DiscardedNonlandCard` y `SpellEffectDefinition.ExileOnResolve`.
- [x] Los costes que mueven cartas al cementerio emiten la zona de origen real (`MoveToGraveyardAsCost`).
- [x] `ActionValidator` dividido en `LandAndManaActionValidator` y `SpellCastValidator`; `LandAndManaActionExecutor` extraído de `GameEngine`.
- [x] Tests divididos (`TurnStructureTests`, `LandPlayTests`, `StackAndCommanderTaxTests`) y reforzados los de combate, mulligan y undo de maná. Según el commit: 144/144 pruebas aprobadas.
- [x] Protección contra duplicados en los registros de hechizos (`SpellEffectRegistryIntegrityTests`): detecta nombres repetidos dentro de una sección, solapes entre secciones y secciones nuevas de `BuildRegistry` sin cubrir. Solo actúa al ejecutar los tests, no al arrancar el juego.
- [x] Prueba de contrato de definiciones: objetivo sin `TargetPrompt`, modales con `TargetKind` en el nivel superior y costes adicionales sin `ExtraCastCheck`.
- [x] `CombatDamageResolver` revisado por lectura (sin ejecutar): `AssignDamageToBlockers` calcula todas las asignaciones antes de aplicar daño (CR 510.1c), con Deathtouch asigna 1 por bloqueador, el sobrante va al último bloqueador sin Trample o al jugador con Trample, y un atacante bloqueado cuyos bloqueadores desaparecen no hace daño.
- [x] Núcleo genérico de elecciones de cartas por zona (`CardChoiceManager`, `CardChoiceFilterEvaluator`, `CardChoiceContinuations`, `ResolveCardChoiceAction`) con proyección privada (`PendingCardChoiceView`), diálogo reutilizado (`LibrarySearchDialog` + `CardChoiceDialogModel`), soporte de bots/concesión y migración de 15 cartas (*Life from the Loam*, *Faithful Mending*, *Frantic Search*, *Cornered by Black Mages*, *Time Wipe*, *Roiling Regrowth*, *Planar Engineering*, tierras de rebote, *Lord Windgrace +2*, *Nissa -3*, *Korvold*, *Zethi* y *The Gitrog Monster*).

### Pendiente

- [ ] `StackResolver` conserva 4 `InvalidOperationException` (habilidad activada no encontrada, habilidad de mano no encontrada y dos fallos de pago de maná). Si son invariantes, capturarlas en un único punto de `GameEngine` y restaurar el snapshot de undo para no dejar el estado a medias.
- [ ] `PutHandAbilityOnStack` emite `ZoneChangedEvent` con `Zone.Hand` fijo. Prioridad baja mientras las habilidades de mano solo se activen desde la mano; cambiarlo a `card.CurrentZone` si se añaden otras zonas.
- [ ] `ResolveTopOfStack` obtiene la carta fuente con `state.GetCard` en dos ramas; probar el caso en que la fuente cambie de zona antes de resolver.
- [ ] Medir los archivos que más crecieron (`SpellCostCalculator`, `TriggerManager`, `LayerEvaluator`) contra el límite de 250 líneas de `GEMINI.md`.
- [ ] Añadir un test de Deathtouch con Trample y varios bloqueadores (la lectura indica que el código es correcto).
- [ ] Confirmar en los tests que los rechazos esperados comprueban `ErrorCode`, que LIFO se valida con `StackItemResolvedEvent` y que el Commander Tax se prueba con 3 y 4 maná.
- [ ] Verificar contra el texto Oracle `High Tide`, `Veil of Summer`, `Opt` y `Consider`, que parecen simplificados; si es a propósito, anotarlo en el registro.
- [ ] Emitir un evento cuando un hechizo se anula por objetivo ilegal (`SpellEffectRegistry.TryResolve` hoy devuelve `true` sin evento).
- [ ] Buscar las cartas en el registro con `CardNameNormalizer` en lugar de `OrdinalIgnoreCase`, conservando los alias de doble cara (`Malakir Rebirth // Malakir Mire`).
- [ ] Opcional: guard en tiempo de ejecución cambiando la firma de `Register` para recibir un mapa que lance al duplicar (toca `SpellEffectRegistry`, `ModalSpellRegistry`, `TutorSpellRegistry`, `DeckInteractionSpellRegistry` y `StapleTutorRegistry`).
- [ ] Opcional: plantillas de datos para rampa, rituales y palabras clave hasta fin de turno, y un campo o comentario con el motivo en cada carta manual.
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

## Prioridad actual

1. Manejar de forma centralizada las excepciones de pago en `StackResolver`.
2. Verificar contra Oracle las cartas simplificadas y emitir un evento al anular un hechizo por objetivo ilegal.
3. Revisar que los tests usen `ErrorCode`, eventos de daño y eventos de resolución.
4. Medir el tamaño de los archivos que más crecieron.
