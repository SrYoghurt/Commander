# Sugerencias para mejorar tests y motor — Commander

## Objetivo

Mejorar la calidad de `MtgEngine.Tests/Engine` y aumentar la robustez y mantenibilidad de `MtgEngine.Core`.

## Estado de avance

Estado sincronizado desde la integración `1fd4a3e`, las actualizaciones P-21/P-24/P-25 del 2026-12-08, P-27 del 2026-12-09, el lote completo de Bello P-21 del 2026-12-11, y el cierre del Bloque A (P-01 a P-06), división de archivos >250 líneas en `MtgEngine.Core`, Sandbox MVP, ejecución real de AutoTap al lanzar hechizos, menú de Opciones y cierre total **12/12 del catálogo** (`Bello` `83/2/0/0`, `Prosper` `86/2/0/0`, `Ygra` `84/2/0/0`, `Multiverse Reforged` `96/4/0/0`, `Aminatou` `94/3/0/0`, `Lord Windgrace` `88/3/0/0`, `Kuja` `77/2/0/0`, `Polilla` `86/2/0/0`, `Korvold` `93/4/0/0`, `Neko Waifu` `89/3/0/0`, `Chun-Li` `86/2/0/0` y `Rootha` `85/2/0/0`) del 2026-12-20 (`575/575` en `MtgEngine.Tests`, `80/80` en `GodotClient.Tests`, `16/16` en `GameLauncher.Tests`, **`671/671`** total); las entradas fechadas abajo conservan sus resultados históricos.

### Aplicado

- [x] `ActionExecutionResult` expone `ErrorCode` tipado (`ActionErrorCode`) además de `ErrorReason`; `Fail` acepta código, mensaje o `ActionValidationError`.
- [x] `StackResolver` ya no compara por nombre `Eldritch Evolution`: usa `StackItem.SacrificedManaValue`, `StackItem.DiscardedNonlandCard` y `SpellEffectDefinition.ExileOnResolve`.
- [x] Los costes que mueven cartas al cementerio emiten la zona de origen real (`MoveToGraveyardAsCost`).
- [x] `ActionValidator` dividido en `LandAndManaActionValidator` y `SpellCastValidator`; `LandAndManaActionExecutor` extraído de `GameEngine`.
- [x] Tests divididos (`TurnStructureTests`, `LandPlayTests`, `StackAndCommanderTaxTests`) y reforzados los de combate, mulligan y undo de maná. Según el commit: 144/144 pruebas aprobadas.
- [x] Protección contra duplicados en los registros de hechizos (`SpellEffectRegistryIntegrityTests`): detecta nombres repetidos dentro de una sección, solapes entre secciones y secciones nuevas de `BuildRegistry` sin cubrir. Solo actúa al ejecutar los tests, no al arrancar el juego.
- [x] Prueba de contrato de definiciones: objetivo sin `TargetPrompt`, modales con `TargetKind` en el nivel superior y costes adicionales sin una ruta de validación reconocida (`ExileRedCards` usa la validación genérica de cartas seleccionadas).
- [x] `CombatDamageResolver` revisado por lectura (sin ejecutar): `AssignDamageToBlockers` calcula todas las asignaciones antes de aplicar daño (CR 510.1c), con Deathtouch asigna 1 por bloqueador, el sobrante va al último bloqueador sin Trample o al jugador con Trample, y un atacante bloqueado cuyos bloqueadores desaparecen no hace daño.
- [x] Núcleo genérico de elecciones de cartas por zona (`CardChoiceManager`, `CardChoiceFilterEvaluator`, `CardChoiceContinuations`, `ResolveCardChoiceAction`) con proyección privada (`PendingCardChoiceView`), diálogo reutilizado (`LibrarySearchDialog` + `CardChoiceDialogModel`), soporte de bots/concesión y migración de cartas interactivas (incluyendo `Scapeshift`, `Valakut Awakening`, `Brainstorm`, `Titania`, `Soul of Windgrace`, `Lord Windgrace -3/-11`, `Binding the Old Gods`, `Roiling Canopy`, `Worldsoul's Rage`, `Nissa -7`, `Opt`/`Consider`/`Curate` con Scry/Surveil, `Castle Vantress`, `Rivendell` y `Realms Uncharted`).
- [x] Subsistema de elección de objetivo para disparadores (`PendingTargetChoice`, `TargetChoiceManager`, `ResolveTargetChoiceAction`, `BotDecisionResolver`, `PendingChoiceViewBuilder`) aplicado a `Bojuka Bog`, `Valakut`, `Omnath` y `Mayhem Devil`, más correcciones de `Massacre Wurm`, `Bedevil`, `Scute Swarm`, `High Tide`, `Veil of Summer`, `Deekah`, `Escape Tunnel` y consistencia con capas (`CardCharacteristicEvaluator.IsCreature`).
- [x] Auditoría de tamaños contra `GEMINI.md`: 0 archivos en `MtgEngine.Core` superan 250 líneas y solo los orquestadores permitidos (`LobbyView`, `TableView`) superan 150 líneas en `GodotClient`.
- [x] Lote A — Reglas núcleo y capas (`232/232` pruebas):
  - Capa 7a CDA `*/*` (`CharacteristicStatEvaluator`: *Lumra*, *Cultivator Colossus*, token Treefolk de *Wrenn and Seven*, *Psychosis Crawler*) y animación de tierras en Capa 4 (`PermanentAnimationEffect` en `LayerEvaluator` + expiración en `TurnMachine` para *Nissa, Vital Force*, *Nissa, Sage Animist -7*, *Raging Ravine*, *Restless Ridgeline* y `ScriptVerb.AnimateSelf`).
  - Reglas de turno y SBA: contadores `Stun` (`CR 122.1d`), aniquilación `+1/+1`/`-1/-1` (`CR 704.5q`), derrota por robo con biblioteca vacía (`CR 704.5b` respetando reemplazo de *Abundance*), regla de leyendas interactiva (`CR 704.5j` vía `CardChoiceManager`), descarte en Cleanup a 7 cartas (`CR 514.1` respetando `HasNoMaximumHandSize`) y resolución automática de reemplazo de comandante en bots (`BotDecisionResolver`).
  - Keywords declarativas y prevención de vida: combate (`Defender`, `Shadow`, `<Subtype>walk`, Oracle `"can't be blocked."`), triggers genéricos por keyword (`KeywordTriggerRegistry`: `Prowess`, `Exalted`, `Ward {N}` / `Ward—Pay N life` en pila LIFO con `TriggerKind.Targeted`), prevención de ganancia de vida (`StaticPermissionRules.CanPlayerGainLife` + `PlayerState.CantGainLifeThisTurn` enrutando `AdjustLife` y `Lifelink`), más habilidades activadas de *Roiling Vortex* y *Seer's Lantern*.
- [x] Lote B — Intérprete Forge interactivo, copias con objetivo y cartas clave de los 6 mazos (`241/241` pruebas):
  - Copias de hechizos en pila (`StackItem.IsCopy`), `TargetChoiceManager` generalizado a jugadores/mesa/cementerio/pila (`PendingTargetPromptBuilder` en Godot), intérprete Forge sin elecciones automáticas (`Surveil`, `DiscardCards`, `PutLandFromHand` → `CardChoiceManager`; triggers con objetivo → `TargetChoiceManager`; `DestroyAllCreatures` vía capas) y copias con objetivo en *Zethi, Arcane Blademaster*.
  - Eventos/reglas compartidas (`SpellCounteredEvent`, `CountersAddedEvent`, `FromZone`/`NoManaSpent` en `SpellPutOnStackEvent`, `CardsDrawnThisTurn`, `HasDelirium`, `CountDevotion`, reemplazo de daño de *Trance Kuja* y *The Rollercrusher Ride*, reemplazo de tokens de *Chatterfang*) y cobertura Oracle en `DeckSpecificTriggerRegistry` (*Blood Artist*, *Falkenrath Noble*, *Gray Merchant of Asphodel*, *Syr Konrad*, *Brash Taunter*, *Fear of Burning Alive*, *Roiling Vortex*, *All Will Be One*, *Garruk's Uprising*, *Vega*, *Baral*, *Faerie Mastermind*, *Baloth Prime*) más *Planetary Annihilation* interactivo.
- [x] Lote C — Sistemas estructurales (Planeswalkers, Exilio jugable, Auras, Vehículos, Multi-objetivo y Costes alternativos, `254/254` pruebas):
  - **C1 (Planeswalkers en combate y daño directo):** `AttackerToPlaneswalkerMap` en `DeclareAttackersAction`/`CombatState`, bloqueo por su controlador sin impuesto *Propaganda* (`CR 508.1d`), remoción de lealtad por combate/*Trample*/*Lifelink*/daño directo (`SpellTargetValidator`, `InteractionEffectHandlers`, `TargetChoiceManager`) y soporte de clic en `GodotClient`.
  - **C2 (Jugar desde el exilio con caducidad):** `PlayFromExilePermission` (`EndOfCurrentTurn`, `EndOfAllowedPlayerNextTurn`, `Indefinite`, `FreeCast`, `SpendManaAsAnyColor`), caducidad en `TurnMachine`, `ViewerPlayableExile` en `PlayerViewState`, conectado a *Act on Impulse*, *Wrenn's Resolve*, *Light Up the Stage*, *Ob Nixilis, Captive Kingpin*, *Evendo Brushrazer*, *Opposition Agent* y *Hideaway 4* (*Mosswort Bridge*, *Spinerock Knoll*).
  - **C3 (Auras y Vehículos):** `AuraRules` (`CR 303.4` / `CR 704.5m` / modificadores en Capas 6 y 7c, *Animate Dead*, *Utopia Sprawl*) y `VehicleCrewRules` (`Crew N` declarativo vía `CardChoiceManager` + Capa 4 hasta fin de turno para los 9 Vehículos de los mazos).
  - **C4 (Multi-objetivo y Costes alternativos unificados):** `TargetSlotDefinition` (`Peel from Reality`, `Pest Infestation` con `UpToX` + tokens Pest) y `CastOptionKind`/`SpellCastOptionResolver` (*Kicker*/*Multikicker* en *Tear Asunder* y *Zethi*, *Overload* en *Cyclonic Rift*, *Flashback* en *Faithful Mending*, *Spectacle* en *Light Up the Stage*, *Spree* multimodo en *Insatiable Avarice* y *Final Showdown*).
- [x] Auditoría de modificadores/duplicadores de daño y combate (`260/260` pruebas):
  - Agregado *Tomik, Izzet Sparkmage* (`+1` daño no-combate a oponente o sus permanentes) en `DamageReplacementCalculator`.
  - Enrutadas por `DamageReplacementCalculator` las 3 rutas de daño que lo omitían: `ScriptStepExecutor.ExecuteFight`, *Rakdos Charm* modo 3 (`ModalSpellRegistry.EachCreatureDamagesController`) y autodaño de tierras de maná (`LandAndManaActionExecutor.ExecuteTapForMana`).
  - Implementados duplicadores de poder/estadísticas (*Mightform Harmonizer* vía `TargetChoiceEffectKind.DoubleCreaturePower`, *Unnatural Growth* en `CombatDamageTriggerRegistry` y `ScriptDynamicAmount.DoubleCurrentPower` en el intérprete/mapper Forge).
  - Añadido test de `Deathtouch` + `Trample` con múltiples bloqueadores + *City on Fire* validando `DamageDealtEvent` y daño de comandante (`CombatTriggersAndTrampleTests`).
- [x] Top 4 de mecánicas faltantes (`267/267` pruebas):
  - **Emblemas (`CR 114`):** `EmblemState`, `EmblemRules`, `EmblemCreatedEvent`, triggers APNAP de emblemas, lealtad `-X` (`ActivateAbilityAction.XValue`) y cobertura de *Chandra, Awakened Inferno*, *Nissa, Vital Force*, *Ob Nixilis Reignited* y *Wrenn and Seven*.
  - **Convoke (`CR 702.51`):** `ConvokeRules`, `CastSpellAction.ConvokeCreatureIds`, *City on Fire*, *Collective Inferno*, *Pile On* y *Lethal Scheme* (con *Connive* vía `CardChoiceContinuations.ConniveCounter`).
  - **Station (`Spacecraft` / `Planet`):** `StationRules` en Capas 4/6, `ActivatedAbilityRegistry`, `LandEntryRules` y `TriggerRegistry` cubriendo *Exploration Broodship* (incluido lanzar un permanente del cementerio sacrificando una tierra una vez en el turno propio), *Hearthhull, the Worldseed*, *Evendo, Waking Haven*, *The Eternity Elevator*, *U.S.S. Discovery* (*Discover 5*) y *U.S.S. Prometheus*.
  - **Gift (`CR 702.174`):** `CastOptionKind.Gift`, `GiftRules`, `GiftSpellRegistry` y `SpellEffectDefinition.GiftTargetSlots` cubriendo *Bilbo's Gambit*, *Peerless Recycling*, *Perch Protection*, *Sazacap's Brew*, *Scrapshooter*, *Starfall Invocation* y *Wear Down*.
- [x] Puntos restantes repetidos en los 6 mazos (`278/278` pruebas):
  - **Redirección en pila y Copy Spell avanzada:** `StackManipulationRules`, `StackManipulationSpellRegistry`, `TargetChoiceEffectKind.RedirectStackTarget` y `PendingNextSpellCopiesThisTurn` cubriendo *Bolt Bend* (con descuento `-3`), *Imp's Mischief*, *Untimely Malfunction* (incluyendo `CantBlockThisTurn`), *Chef's Kiss*, *Reverberate*, *Repeated Reverberation*, *Fury Storm*, *Dualcaster Mage*, *Zada, Hedron Grinder*, *Dual Casting*, *Mercurial Spelldancer* y *Primal Wellspring*.
  - **Prepared (`// Soul Tether`), Adventure, Room y Morbid:** `SplitAndSpecialMechanicsRules` + `StackCostPayer` cubriendo *Heartwood Crafter*, *Konstrari Improviser*, *Woodwork Prodigy* (token *Heartwood*), *Bramble Familiar // Fetch Quest* (`CastOptionKind.Adventure`), *Spiked Corridor // Torture Pit* (`CastOptionKind.RoomBackHalf`, tokens *Devil* y `+2` no-combate a oponente en `DamageReplacementCalculator`) y *Séance Board* (`CounterType.Soul`).

### Pendiente

- [x] `GameEngine.ExecuteAction` centraliza `InvalidOperationException` (incluidas las de `StackResolver`, `StackCostPayer` y `CardChoiceContinuations`), restaura el snapshot de undo y retorna `ActionErrorCode.InternalInvariantViolation` (`EngineStabilityTests`, P-01).
- [x] `PutHandAbilityOnStack` emite `ZoneChangedEvent` con `card.CurrentZone` real (`EngineStabilityTests`, P-04).
- [x] Prueba de habilidad activada cuya fuente cambia de zona antes de resolver (`EngineStabilityTests`, P-05).
- [x] Añadir un test de Deathtouch con Trample y varios bloqueadores (cubierto con verificación de `DamageDealtEvent` y *City on Fire* en `CombatTriggersAndTrampleTests`).
- [x] Confirmar en los tests que los rechazos esperados comprueban `ErrorCode`, que LIFO se valida con `StackItemResolvedEvent` y que el Commander Tax se prueba con 3 y 4 maná (`StackAndCommanderTaxTests`, `CombatAndSbaTests`, `PlaneswalkerCombatAndDamageTests`, P-06).
- [x] Emitir `SpellFizzledEvent` cuando un hechizo se anula por objetivo ilegal sin disparar `SpellCounteredEvent` (`SpellEffectRegistry.TryResolve` y `ResolveModalSpell`, formateado en `GameEventBurstLimiter`, `EngineStabilityTests`, P-02).
- [x] Buscar las cartas en `SpellEffectRegistry`, `TriggerRegistry` y `ActivatedAbilityRegistry` con `CardNameNormalizer` mediante `RegistryNameIndex`, conservando alias de doble cara sin filtrar habilidades a caras traseras transformadas (`EngineStabilityTests`, P-03).
- [x] Refactorización de límite de 250 líneas (`GEMINI.md`) en `MtgEngine.Core`: divididos `CreatureAbilityRegistry` (286 → `CreatureAbilityRegistry.cs` + `.Sacrifice.cs`), `ManaPaymentSolver` (260 → `ManaPaymentSolver.cs` + `.Spending.cs`), `SpellEffectRegistry` (`SpellEffectRegistry.cs` + `.Definitions.cs`) y `ActivatedAbilityRegistry` (`ActivatedAbilityRegistry.cs` + `.Artifacts.cs`). Máximo actual en `MtgEngine.Core`: 248 líneas.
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
2. Emitir un evento al anular un hechizo por objetivo ilegal (`SpellEffectRegistry.TryResolve`).
3. Revisar que los tests usen `ErrorCode`, eventos de daño y eventos de resolución.

## Actualización 2026-12-07 — Cobertura y estado

- Suite completa: `MtgEngine.Tests` 331/331 y `GodotClient.Tests` 20/20 (`MtgCommander.sln`).
- El lote local `19e364e` incorpora resoluciones de búsqueda para *Archaeomancer's Map*, *Beseech the Mirror* sin *Bargain*, *Demolition Field*, el `+1` de *Liliana of the Dark Realms* y *Nature's Rhythm* con `{X}`; la auditoría registra las ramas todavía pendientes en `Docs/07-Plan-de-Pendientes-y-Sincronia.md`.
- `Docs/DeckCoverageMatrix.md` clasifica 671 nombres únicos: 34 efectos específicos probados, 16 soportes genéricos, 330 referencias sin prueba categorizada y 291 sin soporte identificado; no representa un porcentaje total funcional.
- `CardsPoolImageIntegrityTests` verifica las imágenes del catálogo local si existe la caché, ignorada por Git. En este equipo se comprobaron 677 imágenes de cartas y 30 imágenes de tokens.
- P-00a/P-00b permanecen pendientes; P-10/P-11 tienen pruebas automatizadas, pero falta completar el checklist manual de Godot.

## Actualización 2026-12-08 — P-21 y catálogo de 11 mazos

- Suite completa: `MtgEngine.Tests` 344/344 y `GodotClient.Tests` 20/20 (`dotnet test MtgCommander.sln`).
- P-21 añade pruebas de resolución para `Persist`, `Stitch Together`, `Sevinne's Reclamation`, `Vanquish the Horde`, `Despark`, `Fracture`, `Victimize` y `Dance of the Dead`; esta última cubre retorno girado, bono +1/+1, restricción de enderezado, mantenimiento con pago/declinación y sacrificio al salir el Aura. `Sevinne's Reclamation` no cubre todavía *Flashback*.
- La búsqueda de soporte previo confirmó `Animate Dead`, `Reanimate`, `Entomb` y `Swords to Plowshares` en tests ya existentes; se reutilizó esa cobertura en lugar de duplicar efectos.
- La clasificación P-21 ya cubre los 97 nombres de `Aminatou_control_B3.txt` (19 efectos específicos, 22 soportes genéricos, 5 solo definición y 51 sin soporte identificado) y los 100 de `Multiverse_Reforged.txt` (11, 24, 7 y 58); los catálogos comparten 30 nombres y suman 167 en su unión. El test `P21_NewDeckInventory_ShouldClassifyEveryUniqueCard` valida nombres, categorías y conteos.
- El barrido focalizado de pruebas existentes actualiza la matriz de los nueve decks auditados: 671 nombres distintos, 117 efectos específicos probados, 15 soportes genéricos, 255 referencias sin prueba categorizada y 284 sin soporte identificado. Los efectos y sus límites se detallan por carta en `Docs/DeckCoverageMatrix.md`; la revisión general de suites sigue parcial. No representa porcentaje funcional global.

## Actualización 2026-12-08 — P-21 (cuatro efectos adicionales)

- Suite completa: `MtgEngine.Tests` 353/353 y `GodotClient.Tests` 20/20 (`dotnet test MtgCommander.sln`).
- Se añadieron nueve pruebas para `Buried Alive`, `Erode`, `Loyal Tutor` y `Ugin, Eye of the Storms`, incluyendo el límite y destino de búsqueda, objetivo/controlador correctos, revelación, triggers, habilidades de lealtad, filtro de colores reales/*Devoid* y permiso de lanzamiento gratis temporal.
- La matriz P-21 queda en Aminatou: 21 efectos específicos, 22 genéricos, 5 solo definición y 49 sin soporte identificado; Multiverse Reforged: 13, 24, 7 y 56. La línea base de nueve mazos no cambia (114/15/258/284). P-21 y la auditoría funcional global siguen en curso.

## Actualización 2026-12-08 — P-24 Prosper (lote parcial)

- Suite completa: `MtgEngine.Tests` 372/372 y `GodotClient.Tests` 20/20 (`dotnet test MtgCommander.sln`). El lote incluye 18 casos de prueba para doce cartas y valida localmente las 100 cartas del mazo contra definiciones e imágenes disponibles.
- `Prosper, Tome-Bound` distingue cartas jugadas desde exilio (hechizos y tierras) y no dispara por hechizos desde la mano. `Wishclaw Talisman` comprueba tres contadores iniciales, pago de `{1}`, búsqueda y transferencia de control elegida después.
- Se incorporaron permisos de exilio para `Apex of Power`, `Commune with Lava`, `Galvanic Relay`, `Ignite the Future`, `Inspired Tinkering`, `March of Reckless Joy` y `Reckless Impulse`; `Glimpse the Impossible` tiene limpieza diferida de cartas que continúan exiliadas y Spawn por carta.
- `Galvanic Relay` implementa Storm contando los hechizos previos de todos los jugadores. `March of Reckless Joy` añade validación y pago opcional de cartas rojas, con reducción genérica de coste y elección de hasta dos cartas jugables.
- `prosper.txt` contiene 88 nombres únicos y la matriz P-24 clasifica las 60 cartas que antes estaban pendientes: 5 con evidencia específica nueva (`Aetherflux Reservoir`, `Ragavan, Nimble Pilferer`, `Sol Ring` parcialmente, `Urborg, Tomb of Yawgmoth` y `Xorn`), 12 con soporte genérico limitado a tierras/MDFC, 3 con registro sin prueba directa y 40 sin soporte identificado. El total queda en `33/12/3/40` (específico/genérico/registro/sin soporte); doce evidencias específicas corresponden al lote implementado P-24 y 21 a pruebas previas. `Aetherflux Reservoir` cubre ganancia por cantidad de hechizos, pago de 50 vidas y daño a jugador; también se comprueban restricciones de objetivos y de pago, pero no daño resuelto a permanentes. Las pruebas nuevas de `Xorn` comprueban lotes, copias, controladores y la tanda de `Inspired Tinkering`. Se completó la lectura integral de 39/39 archivos de `MtgEngine.Tests/Effects`; la búsqueda nominal en el resto del proyecto no constituye auditoría funcional exhaustiva. El archivo de mazo y la caché permanecen fuera del control de versiones; no declarar cobertura completa.

## Actualización 2026-12-08 — P-25 Costes alternativos (lote inicial)

- Se añade `CastOptionKind.Alternative` con una definición declarativa que reemplaza el coste impreso y conserva impuestos, pago de vida y costes de cartas; el validador comprueba turno, comandante, Swamp, cantidad, color, zona y control antes de mover recursos.
- Las pruebas P-25 cubren ocho cartas: `Force of Will`, `Force of Negation`, `Flare of Denial`, `Deadly Rollick`, `Snuff Out`, `Gut Shot`, `Force of Despair` y `Gush`. Se comprueban pagos inválidos, pago previo a la pila, descarte/exilio/sacrificio/devolución, costes de vida y resolución representativa de cada efecto.
- Godot ofrece la opción y filtra candidatos; una prueba recorre el prompt de carta única y otra la selección de dos Islas distintas. Los costes se envían en campos separados de `AdditionalCostCardId` y el motor valida el contrato autoritativamente.
- Suite completa después de P-25: `MtgEngine.Tests` 382/382 y `GodotClient.Tests` 22/22 (`dotnet test MtgCommander.sln`). P-25 sigue parcial: no pretende cubrir todas las clases de coste alternativo ni toda combinación con Kicker u otros costes adicionales. La matriz incorpora evidencia de Gush, Snuff Out y Gut Shot en mazos antiguos, y de siete cartas en Aminatou/Multiverse.
- P-25 continúa con `Mindbreak Trap`: el coste gratis requiere que un mismo oponente haya lanzado al menos tres hechizos ese turno, y el hechizo objetivo se exilia. La prueba cubre un objetivo; la carta permite hasta cuatro, por lo que queda pendiente el soporte multiobjetivo completo (`AlternativeConditionalCostTests`).

## Actualización 2026-12-08 — P-26 Launcher de Windows

- Suite completa: `MtgEngine.Tests` 382/382, `GodotClient.Tests` 22/22 y `GameLauncher.Tests` 15/15 (`dotnet test MtgCommander.sln`). El build Release del launcher y el publish self-contained `win-x64` compilan sin errores.
- `Tools/GameLauncher` ofrece configuración de URL, comprobación de versión, descarga HTTPS, verificación SHA-256, modo sin conexión y arranque del juego. `Tools/GameLauncher.Core` valida manifiestos, limita tamaños, rechaza rutas peligrosas/enlaces simbólicos en ZIP y reemplaza la carpeta con restauración ante fallo.
- P-26 sigue parcialmente pendiente: falta publicar un manifiesto y probar una instalación desde otro equipo. No se incorporan tokens para acceder a GitHub.

## Actualización 2026-12-08 — P-26 integración con GitHub Releases

- Suite completa tras la integración: `MtgEngine.Tests` 382/382, `GodotClient.Tests` 22/22 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- El launcher usa por defecto `https://github.com/SrYoghurt/Commander/releases/latest/download/manifest.json`; una prueba P-26 fija esta URL en la configuración inicial. El asset `latest` solo existe para una Release publicada, no para borradores.
- `Tools/New-WindowsReleaseManifest.ps1` calcula el SHA-256 del ZIP y genera el manifiesto con URL del asset ligada al tag. La Release pública más reciente, `v0.2.0` (2026-12-20), incluye `manifest.json`, el ZIP y `GameLauncher.exe`; se verificaron las URLs públicas y la coincidencia del hash. Falta validar instalación/actualización en otro Windows.

## Actualización 2026-12-08 — P-21 Aminatou (reanimación, interacción y ETB)

- Suite completa: `MtgEngine.Tests` 392/392, `GodotClient.Tests` 23/23 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Se añadieron diez casos P-21 al motor y un test del filtro de objetivos en el cliente.
- Se implementaron `Living Death` (exilio por jugador, sacrificio global y retorno bajo el jugador correspondiente), `Swan Song` (filtro de hechizos y Bird 2/2 volador para el controlador del hechizo objetivo), el disparador opcional de `Peregrine Drake` (hasta cinco tierras de cualquier jugador, estén giradas o no) y las tres habilidades de `Aminatou, the Fateshifter`; `Path to Exile` ya estaba registrado y ahora tiene prueba de exilio/búsqueda básica girada.
- La matriz registra Aminatou `33/22/4/38` y Multiverse Reforged `16/24/6/54`; `Path to Exile` pasa de solo registro a evidencia específica en ambos mazos, y Aminatou recibe la misma clasificación en los dos. `AminatouDeckCoverageTests` verifica ambas direcciones para el ultimate en cuatro jugadores y límites de objetivo; esto no acredita cobertura de todas las interacciones del mazo.
- En ese corte P-21 seguía parcial y `Necromancy` aún estaba pendiente; la actualización siguiente de este documento registra su implementación focalizada. Aminatou y el resto de las cartas del mazo siguen sin auditoría funcional completa.

## Actualización 2026-12-08 — P-21 Necromancy

- Suite completa: `MtgEngine.Tests` 395/395, `GodotClient.Tests` 23/23 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- `Necromancy` elige su criatura como objetivo del disparador ETB, la devuelve desde cualquier cementerio bajo el control del jugador y la anexa; se permite lanzarla como si tuviera flash y, si se lanza fuera de una ventana de conjuro, se sacrifica al siguiente cleanup junto a la criatura. Se comprueba también el sacrificio de la criatura cuando el Aura sale; los casos no cubren todas las interacciones con objetivos o cambios de control.
- La matriz P-21 pasa a Aminatou `34/22/4/37`; los otros mazos y la línea base histórica de nueve mazos no cambian. P-21 y la auditoría funcional de Aminatou siguen en curso.

## Actualización 2026-12-08 — P-21 Ygra (Prosperous Innkeeper)

- Suite completa: `MtgEngine.Tests` 397/397, `GodotClient.Tests` 23/23 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- Se implementan y prueban los dos disparadores de `Prosperous Innkeeper`: crear Treasure al entrar y ganar 1 vida cuando otra criatura bajo el mismo control entra. Los tests excluyen su propia entrada, criaturas rivales y permanentes no criatura.
- Ygra pasa a `28/15/13/30`; la línea base de nueve mazos pasa a `120/15/255/281`. La prueba es focalizada y no completa la auditoría funcional del mazo.

## Actualización 2026-12-08 — P-21 Bello (`Warstorm Surge`)

- Suite completa: `MtgEngine.Tests` 401/401, `GodotClient.Tests` 23/23 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- Se implementa el disparador de `Warstorm Surge` al entrar una criatura bajo tu control; se elige jugador, criatura o planeswalker y la criatura es la fuente del daño. Se comprueba fuerza actual al resolver, interacción con `Gratuitous Violence`, captura de fuerza antes de que el movimiento de zona limpie bonificadores y que no se dañe un objetivo que deja el campo. Battles y otras interacciones no están cubiertos.
- Se añadió `TriggeredPermanentId` a `StackItem`; `TriggerManager` lo conserva, `GameState.CardMovement` captura fuerza de disparadores pendientes antes de limpiar la criatura y `TargetChoiceManager` persiste también objetivos jugador al completar `SetStackTarget`.
- En ese corte, la matriz clasificaba Bello en `14/2/34/35` y la línea base de nueve mazos en `121/15/255/280`; se habían revisado íntegramente los 43 archivos de `MtgEngine.Tests/Effects`. La auditoría funcional de Bello y del resto del catálogo seguía parcial.

## Actualización 2026-12-08 — P-21 Barrido de cartas en los mazos

- Suite completa: `MtgEngine.Tests` 405/405, `GodotClient.Tests` 24/24 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). `NewDeckSweepSpellTests`: 4/4.
- `Farewell` permite elegir uno o más modos y exilia las categorías seleccionadas y/o todos los cementerios; `Vandalblast` cubre el objetivo normal y Overload solo contra artefactos de oponentes.
- `Toxic Deluge` añade soporte declarativo para pagar X vidas como coste adicional, proyecta X en `CardView`/Godot y da `-X/-X` a todas las criaturas. Se prueba el rechazo por vida insuficiente, resolución, reducción en varios controladores, selección interactiva de X y el pago incluso al lanzarlo gratis desde el exilio.
- `Multiverse_Reforged.txt` pasa a `19/24/6/51`; `prosper.txt`, a `36/12/3/37`. La auditoría por habilidad del catálogo sigue parcial; no se infiere ausencia a partir de las categorías restantes.

## Actualización 2026-12-09 — P-27 UX de mesa y Lobby

- Suite completa: `MtgEngine.Tests` 406/406, `GodotClient.Tests` 36/36 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Doce pruebas P-27 del cliente cubren F6, bloqueo de Espacio durante `PendingOptionChoice`, formato de prompts, motivos de inicio del Lobby, tamaño de la miniatura, estilo de «Marcar Listo», indicadores de carta y selección de caras MDFC; una prueba P-27 del motor cubre la ruta de tierra posterior de un Pathway.
- `TableView` conserva elecciones al alternar Auto-Pass; la mesa muestra atajos, motivos para pasar prioridad de bots y rechazos temporales junto al prompt. El Lobby explica por qué Iniciar está deshabilitado y muestra tooltips en controles bloqueados.
- Las opciones largas se ajustan a dos líneas y conservan el texto completo en tooltip; se amplió la altura/tamaño de fuente. La miniatura local del comandante mide 144×201 px; «Marcar Listo» destaca con estilo dorado, estados hover/listo diferenciados y contraste para el estado deshabilitado. En `CardTileView`, el mareo de invocación se representa con un pulso azul y distintivo `MS`, las habilidades activadas con `ACT` y se quitó el rótulo textual `TAP` (la carta conserva rotación y tinte al girarse).
- La revisión de `Malakir Rebirth // Malakir Mire` y `Blightstep Pathway // Searstep Pathway` encontró que el tipo/texto combinado del registro hacía tratar un Pathway como si solo pudiera entrar por la cara frontal y exponía ambas habilidades de maná a la vez. Ahora se usa el tipo estructurado de la cara frontal, se separan tipo/texto frontal y posterior, y se permite `PlayBackFace` cuando la otra cara también es tierra; la vista muestra nombre, arte y habilidad de la cara elegida. Pruebas focalizadas y carga headless de `CardTileView.tscn`/`TableView.tscn` pasan; la revisión visual en editor sigue pendiente. La agrupación futura por perfil requiere definir perfiles y asignaciones, ya que el catálogo actual solo contiene archivos planos.

## Actualización 2026-12-09 — P-24 Prosper (cobertura completa del mazo)

- Suite completa: `MtgEngine.Tests` 448/448, `GodotClient.Tests` 42/42 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Se añadieron 36 nuevas pruebas P-24 distribuidas en `ProsperManaAndArtifactsTests`, `ProsperSpellsTests` y `ProsperCreaturesTests`.
- Maná, tierras y artefactos: `Arcane Signet`, `Fellwar Stone`, `Mox Amber`, `Talisman of Indulgence` (daño propio por artefacto), `Ruby Medallion`, `Helm of Awakening` (reducción global), `Springleaf Drum` (coste `TapControlledCreatureCost`), `Liquimetal Torque` (`UntilEndOfTurnAddedTypes` en Capa 4), `Sensei's Divining Top` (`CardChoiceOperation.ReorderTopOfLibrary` + robo y retorno al tope), `Bolas's Citadel` (ver tope, jugar tierra, lanzar hechizo del tope pagando vidas iguales al MV y sacrificar 10 no-tierras), `Command Beacon`, `Emergence Zone` (`CanCastSpellsAsThoughTheyHadFlashThisTurn`), `Cabal Coffers`, `Shadowblood Ridge`, tierras condicionales (`Dragonskull Summit`, `Foreboding Ruins`, `Haunted Ridge`, `Luxury Suite`, `Smoldering Marsh`) y `Lindblum, Industrial Regency // Mage Siege` (Adventure en carta con cara frontal tierra).
- Instantáneos y conjuros: `Seething Song`, `Cabal Ritual` (Threshold), `Rite of Flame`, `Mana Geyser`, `Bubbling Muck`, `Faithless Looting` (con Flashback), `Peer into the Abyss`, `Abrade`, `Jeska's Will` (ambos modos si controlas comandante), `You Find Some Prisoners`, `Bloodsoaked Insight // Sanguine Morass`, `Bonus Round`, `Past in Flames` (`GrantedFlashbackUntilEndOfTurn`), `Tendrils of Agony` (Storm con redirección), `Zenith Festival` (`CastOptionKind.Harmonize` con giro opcional de criatura para descuento) e `Improvisation Capstone` (`Paradigm` en Main 1 posterior vía `OptionChoiceManager`).
- Criaturas y disparadores: `TriggerKind.LeavesBattlefield`, `LastBattlefieldControllerId` y `CastOptionKind.BackFace` (MDFC no-tierra) cubriendo `Reckless Fireweaver`, `Nadier's Nightblade`, `Winter, Team Player`, `The Scarlet Witch`, `Treasonous Ogre`, `Grinning Ignus` (`ReturnSelfToHand`), `Dragon's Rage Channeler` (Surveil 1 + Delirium en Capa 6/7c), `Goldspan Dragon` (ataque/objetivo + doble maná en Treasures), `Professional Face-Breaker`, `Birgi, God of Storytelling // Harnfel, Horn of Bounty`, `Electro, Assaulting Battery` (retención permanente de maná rojo + descarga al salir), `Party Thrasher` (Convoke desde exilio + Main 1 impulse), `Pyre Rhymer // Molten Tide` (Prepared + bonus de Mountains) y el bono estático de poder de `Storm-Kiln Artist`.
- `prosper.txt` pasa de `36/12/3/37` a `86/2/0/0` en `Docs/DeckCoverageMatrix.md` y `YgraDeckCoverageMatrixTests` (86 cartas con efecto específico probado + 2 tierras básicas de nieve). Ningún archivo nuevo o editado en `MtgEngine.Core` supera 250 líneas.

## Ampliación 2026-12-09 — P-27 prompts sobre cartas e indicadores visuales

- Suite completa: `MtgEngine.Tests` 412/412, `GodotClient.Tests` 40/40 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Se añaden seis casos P-27 del clasificador estático y cuatro pruebas P-27 de prompts contextuales; las pruebas cubren también el menú de lanzamiento desde exilio.
- `CardTileView` reemplaza `MS`/`ACT` por pulsos de color: azul para mareo, ámbar para habilidades activadas y violeta para habilidades estáticas; las tierras giradas mantienen rotación/tinte sin `TAP` textual.
- `CardActionPrompt` ancla las elecciones a la carta y oculta la barra inferior de prompts locales. Los botones de maná muestran símbolos, las acciones sin maná aparecen deshabilitadas, y mano/cementerio/exilio reutilizan los permisos de juego que el motor ya expone, incluidos los costes alternativos disponibles desde exilio.
- La carga headless de `TableView.tscn` y `CardTileView.tscn` no sustituye la revisión de ubicación/legibilidad en el editor. El motor aún no proyecta habilidades activadas específicas de cementerio/exilio; no se ofrecen acciones que no pueda validar.

## Ampliación 2026-12-09 — P-27 zonas compactas y comandante centrado

- Suite completa: `MtgEngine.Tests` 448/448, `GodotClient.Tests` 42/42 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Se añadieron dos pruebas P-27 para verificar la retirada de encabezados, la jerarquía compacta y el centrado exclusivo de la fila de comandantes.
- `PlayerBattlefieldPanel.tscn` ya no muestra los rótulos de criaturas, tierras ni artefactos/encantamientos; se aplanó la jerarquía de filas y redujeron márgenes/separaciones. `CardRowContainer` permite centrar contenido y solo se activa para la zona de comandante.
- Se sincronizó `Docs/DeckCoverageMatrix.md`: el test reproducible indicó `121/15/259/276` en la línea base de nueve mazos. Godot 4.7.2 aún debe revisarse visualmente en el editor para confirmar la proporción de las zonas.

## Ampliación 2026-12-10 — P-21 cobertura adicional de Ygra

- Suite completa: `MtgEngine.Tests` 466/466, `GodotClient.Tests` 64/64 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Las pruebas focalizadas P-21 pasan 18/18 en el motor y 2/2 en cliente.
- Se añadieron resoluciones/pruebas de `Bag End Banquet` (tres Foods al entrar y maná colorless por cada Food propio), `Circle of Dreams Druid` (maná por criatura propia), `Elves of Deep Shadow` (daño propio al producir `{B}`), `Fyndhorn Elves`, `Birds of Paradise` (cinco colores disponibles), `Sol Ring`, `Gilded Goose` (ETB y las dos habilidades), `Heroic Intervention` (todos los permanentes propios), y `Culling Ritual` (destrucción y elección negro/verde por permanente). `Arcane Signet` se reclasifica con su prueba P-24 existente.
- Se implementaron los disparadores y habilidad de maná de `The Cabbage Merchant`, el trigger ETB parcial de `Campsite Cuisine`, costes para girar varios permanentes del tipo indicado, y el flujo de Godot que selecciona cartas de coste antes del color. La rama de ataque de `Campsite Cuisine` sigue pendiente; el test de daño de `The Cabbage Merchant` introduce el evento de combate al gestor de triggers, no simula toda la fase de combate.
- `YgraDeckCoverageMatrixTests` valida la nueva clasificación: Ygra `40/15/11/20`; línea base de nueve mazos `133/15/257/266`. Se revisaron íntegramente los 46 archivos de `MtgEngine.Tests/Effects`, sin afirmar una auditoría funcional completa del resto de carpetas ni del mazo.

## Ampliación 2026-12-10 — P-27 tooltip encima de la mano

- La regresión P-27 comprueba el ajuste de línea, el ancho de 300 px y el anclaje por encima de la carta en mano; las cartas de otras zonas conservan el tooltip nativo.
- `HandCardHoverTooltip` es una capa propia de `TableView`, posicionada sobre la carta y limitada horizontalmente al viewport. El cierre diferido permite mover el cursor desde la carta al tooltip; falta confirmar visualmente ubicación, tamaño y legibilidad en el editor.

## Ampliación 2026-12-10 — P-27 borde metálico para tooltips y prompts

- Suite completa: `MtgEngine.Tests` 484/484, `GodotClient.Tests` 65/65 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`). Pruebas focalizadas de tooltips/prompts: 5/5.
- Los tooltips de cartas —incluido el tooltip flotante sobre la mano— y los cuatro prompts de decisión usan un borde plateado tipo acero (`Color(0.72, 0.75, 0.79)`), conservando el fondo oscuro y las dimensiones existentes.
- Godot 4.7.2 inició el proyecto en modo headless sin errores; queda pendiente revisar visualmente el acabado metálico en el editor.

## Ampliación 2026-12-11 — P-21 planeswalkers de Multiverse Reforged (integración desde `dev-perplexity-planeswalkers`)

- Suite completa: `MtgEngine.Tests` 500/500, `GodotClient.Tests` 67/67 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- Se integraron y adaptaron los 19 planeswalkers de `Multiverse_Reforged.txt` (`MultiversePlaneswalkerRegistry` + 6 archivos de reglas) con 4 nuevos `TargetKind` (`ColoredPermanent`, `OpponentCreatureWithManaValueThreeOrMore`, `NoncreaturePermanent`, `ControlledCreatureOrPlaneswalker`), proyección de `CardView.ManaValue` y soporte completo en `GodotClient/Services/TableTargetFilter`.
- Correcciones sobre la rama de origen: import faltante en `AjaniUnrelentingRules`, `CardTypeHelper.IsColored` seguro ante `Colors` nulo, deduplicación de robo de control (`ResolveGainControlOfTarget`), duplicación global de fichas de *Elspeth, Storm Slayer* en `TokenReplacementRegistry`, estática de *Karn, the Great Creator* en `StaticPermissionRules` y de *Ugin, the Ineffable* en `SpellCostCalculator`, creación de ficha de *The Eternal Wanderer* vía `ResourceEffectHandlers.CreateToken`, inicialización ETB con `state` en *Jace, Multiverse Architect* `-3` y en `CardChoiceManager.MoveToBattlefield` para *Ugin, the Spirit Dragon* `-10`.
- `YgraDeckCoverageMatrixTests` valida los nuevos totales: línea base `177/15/257/222`, Ygra `47/15/11/13` (por *Karn*) y Multiverse Reforged `49/24/6/21`.


## Ampliación 2026-12-11 — P-21 cobertura completa del mazo Bello (`Bello The bard.txt`)

- Suite completa: `MtgEngine.Tests` 527/527, `GodotClient.Tests` 69/69 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`).
- Cobertura de `Data/decks/Bello The bard.txt`: **`83/2/0/0`** sobre sus 85 cartas únicas (83 con efecto específico probado y 2 tierras básicas `Forest`/`Mountain` en soporte genérico; 0 cartas en "Solo definición o script" y 0 en "Sin soporte identificado").
- Proyección y UI de costes especiales (`Prototype`, `Impending`, `Offspring`): `AutoTapSolver.SolveForSpell` y `SpellCostCalculator.GetModifiers` aceptan `CastOptionKind`, `CardView` y `PlayerViewStateBuilder` proyectan coste/estadísticas/pagabilidad AutoTap, `StackItemViewBuilder` muestra coste y etiqueta en pila, `SpellCastValidator` bloquea combinar `FreeCast` con `Prototype`/`Impending` (CR 702.160c), y `GodotClient` ofrece las opciones desde mano y exilio jugable además de activar `PlayableGlow` al poder pagar Prototype/Impending.
- Prompts interactivos de lanzamiento gratis inmediato (`FreeCastPromptRules` + `TargetChoiceEffectKind.CastFreeExiledSpell`): `Discover` (`U.S.S. Discovery`), `Tibalt's Trickery`, `Hideaway` (`Mosswort Bridge` / `Spinerock Knoll`) y `N'Yami-Class Mother Ship` ahora muestran un `PendingOptionChoice` (y `PendingTargetChoice` si el hechizo requiere objetivo) preguntando al jugador si lanzar gratis / poner en mesa o aplicar el destino alternativo (mano, fondo de biblioteca o permanecer en exilio).
- Mecánicas nuevas en `MtgEngine.Core` (todos los archivos nuevos/editados ≤ 250 líneas):
  - **Expend 4/8** (`ManaExpendedEvent`, `TriggerKind.ManaExpended`, `PlayerState.ManaSpentOnSpellsThisTurn`): `Muerra, Trash Tactician`, `Teapot Slinger`, `Trailtracker Scout`, `Wandertale Mentor`.
  - **CastOptionKind**: `Offspring` (`Prosperous Bandit` + Treasures girados), `Prototype` (`Skitterbeam Battalion` 2/2 rojo MV 5 con copias de prototipo) e `Impending` (`Overlord of the Boilerbilges` con `CounterType.Time`, no criatura salvo animación de Bello y retirada en End Step).
  - **Regeneración** (`CardInstance.RegenerationShields`, consumida en destrucción y daño letal SBA): `Asceticism`.
  - **Maná y tierras**: `Gilded Lotus` (`three mana of any one color`), `Path of Ancestry` (Scry 1 al compartir subtipo con comandante), `Vibranium` (`ArtifactSpellManaPool` exclusivo para artefactos), y pruebas completas para `Cinder Glade`, `Copperline Gorge`, `Game Trail`, `Karplusan Forest`, `Rockfall Vale`, `Sheltered Thicket`, `Tranquil Thicket`, `Thran Dynamo` y `Terramorphic Expanse`.
  - **Vehículos, criaturas, encantamientos y hechizos**: `Coati Scavenger` (Descend 4), `Keen-Eyed Curator` (exilio vinculado y `+4/+4` + Trample con 4+ tipos), `Giggling Skitterspike` (Monstrosity 5 y daño en ataque/bloqueo/objetivo), `Earthrumbler` (`ExileFromOwnGraveyardTypes`), `Esika's Chariot`, `Nautiloid Ship`, `Skysovereign, Consul Flagship`, `The Regalia`, `Vibranium Mining Mech`, `Sight of the Scalelords`, `Thickest in the Thicket`, `Glorious Sunrise` (4 modos + `{G}{G}{G}` EOT), `Sylvan Library` (`TriggerKind.DrawStep` + seguimiento de cartas robadas en turno), `Kindred Charge` (copias con Haste y exilio diferido en End Step), `Take Out the Trash` (corregido a `CreatureOrPlaneswalker` + rummage con Raccoon) y `Tibalt's Trickery` completo.
- Nuevas suites: `BelloManaAndLandsTests`, `BelloCreaturesAndExpendTests`, `BelloVehiclesEnchantmentsAndSpellsTests` (26 pruebas nuevas P-21).

## Actualización 2026-12-20 — P-12 favoritos y P-13 estadísticas locales

- Suite completa tras P-12/P-13: `MtgEngine.Tests` 575/575, `GodotClient.Tests` 80/80 y `GameLauncher.Tests` 16/16 (`671/671` total) con `dotnet test MtgCommander.sln`.
- P-12 persiste los mazos favoritos, los ordena primero y conserva la selección del Lobby (`FavoriteDecksService`, `LobbyDeckSelectionController`); P-13 registra una sola vez el final de una partida y muestra/resume historial local (`MatchSessionTracker`, `MatchCommanderCache`, `MatchStatisticsService`, `MatchStatsDialog`).
- Las pruebas P-12/P-13 cubren serialización, deduplicación, orden y cambio de favoritos; historial, resumen, empates, comandantes cacheados, reinicio de partida e ignorar Debug Rigs. La lectura de `GodotClient.Tests` fue focalizada en estos tests y en `LobbyPreviewLayoutTests`, no exhaustiva.
