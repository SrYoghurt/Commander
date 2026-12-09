# Sugerencias para mejorar tests y motor — Commander

## Objetivo

Mejorar la calidad de `MtgEngine.Tests/Engine` y aumentar la robustez y mantenibilidad de `MtgEngine.Core`.

## Estado de avance

Estado sincronizado desde la integración `1fd4a3e` y las actualizaciones P-21/P-24/P-25 del 2026-12-08; las entradas fechadas abajo conservan sus resultados históricos.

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

- [ ] `StackResolver` conserva 4 `InvalidOperationException` (habilidad activada no encontrada, habilidad de mano no encontrada y dos fallos de pago de maná). Si son invariantes, capturarlas en un único punto de `GameEngine` y restaurar el snapshot de undo para no dejar el estado a medias.
- [ ] `PutHandAbilityOnStack` emite `ZoneChangedEvent` con `Zone.Hand` fijo. Prioridad baja mientras las habilidades de mano solo se activen desde la mano; cambiarlo a `card.CurrentZone` si se añaden otras zonas.
- [ ] `ResolveTopOfStack` obtiene la carta fuente con `state.GetCard` en dos ramas; probar el caso en que la fuente cambie de zona antes de resolver.
- [x] Añadir un test de Deathtouch con Trample y varios bloqueadores (cubierto con verificación de `DamageDealtEvent` y *City on Fire* en `CombatTriggersAndTrampleTests`).
- [ ] Confirmar en los tests que los rechazos esperados comprueban `ErrorCode`, que LIFO se valida con `StackItemResolvedEvent` y que el Commander Tax se prueba con 3 y 4 maná.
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
- `Tools/New-WindowsReleaseManifest.ps1` calcula el SHA-256 del ZIP y genera el manifiesto con URL del asset ligada al tag. La Release pública `v0.1.0` incluye `manifest.json`, el ZIP y `GameLauncher.exe`; se verificaron las URLs públicas y la coincidencia del hash. Falta validar instalación/actualización en otro Windows.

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
