# 07 — Plan de Resolución de Pendientes y Sincronía Docs ↔ Código

> Documento operativo. Sincronizado contra la integración `146d3d7` y la clasificación P-21 de los dos mazos nuevos el 2026-12-08; la revisión de pruebas y código sigue siendo parcial.
> Etiquetas de origen: **[DOC]** declarado en docs · **[DED]** deducido · **[VERIF]** por verificar.
> Estados: `Pendiente` · `En curso` · `Hecho` · `Sin verificar` (no se pudo comprobar en código).
> **Aviso de alcance:** la revisión integral sigue parcial: se revisaron 17 de los 37 archivos de `MtgEngine.Tests/Effects`, además de un archivo de `Scripting`. Para P-21 se buscaron los 197 nombres en todos los tests y archivos de `MtgEngine.Core`, y se inspeccionaron las coincidencias que podían probar comportamiento; esto no reemplaza la lectura exhaustiva de los archivos restantes. Lo marcado `Pendiente` o `Sin verificar` puede estar implementado; verifica antes de programar.

---

## 0. Regla obligatoria: verificar antes de implementar

Antes de implementar o dar por faltante cualquier mecánica o carta:

1. Busca el nombre de la carta y de la mecánica en `MtgEngine.Tests/**` y en `MtgEngine.Core/**`. Un test que ejercita la carta cuenta como implementación probada aunque los docs no la mencionen.
2. Consulta la sección 9 de este archivo y la lista de archivos de test revisados. Si el archivo que podría contenerla figura como *no revisado*, ábrelo antes de decidir.
3. Si encuentras algo implementado y no documentado, **documéntalo en la sección 9 en el mismo commit**.
4. No marques una mecánica como "faltante" ni crees código duplicado sin haber cumplido los puntos 1 a 3.

La misma regla está en `AGENTS.md` (raíz) para agentes como Junie.

---

## 1. Reglas de trabajo

1. **Una tarea = un ID** (`P-01`, `P-02`...) presente en este archivo, el commit, el test y el comentario de la carta.
2. **Ciclo:** `Pendiente → En curso → Hecho`. Solo `Hecho` si se cumple la Definición de Hecho.
3. **Un solo lugar de verdad por tema:** `Docs/05` (fases y UI), `Docs/tests-and-engine-improvements.md` (motor y tests), `Docs/04` (roadmap), este archivo (backlog con IDs).
4. **Actualiza el contador `N/N`** en `05` y en `tests-and-engine-improvements.md` con cada tarea.
5. **Un commit por tarea:** código + test + docs.
6. **Verifica antes de afirmar:** toda línea [VERIF] se confirma con `git grep` y se reclasifica.

## 2. Definición de Hecho

- [ ] Código en el módulo correcto (nombres de carta solo en registros).
- [ ] Test que falla sin el cambio, con aserciones de `ErrorCode` y eventos.
- [ ] `dotnet test` al 100% y contador actualizado en docs.
- [ ] Casilla del doc correspondiente en `[x]` con el nombre real de la clase.
- [ ] Carta manual con comentario de motivo e ID de tarea.
- [ ] Ningún archivo de `MtgEngine.Core` supera 250 líneas.

## 3. Estado verificado (2026-12-08)

Base de pruebas: `MtgEngine.Tests` 353/353 y `GodotClient.Tests` 20/20 (`dotnet test MtgCommander.sln`, 2026-12-08).

### Paso 0 — Guardas de sincronía

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-00a | `DeckCardCoverageAuditTests` que genera `Docs/reference/cobertura-cartas.md` | Pendiente (parcial) | `YgraDeckCoverageMatrixTests` conserva la línea base de nueve mazos y comprueba la clasificación manual P-21 de los dos nuevos (97 + 100 entradas únicas; 167 nombres en la unión). Aún no audita automáticamente contra todos los registros; ver sección 9. |
| P-00b | `DocsConsistencyTests` (tipos citados en docs existen; contador `N/N`) | Pendiente | `tests-and-engine-improvements.md` lo declara pendiente. |

### Bloque A — Estabilidad del motor

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-01 | Centralizar `InvalidOperationException` de `StackResolver` y restaurar snapshot de undo | Pendiente | `StackResolver` lanza en `PutAbilityOnStack`, `PutHandAbilityOnStack` y pago de maná. |
| P-02 | Evento al anular hechizo por objetivo ilegal | Pendiente | `GameEvent.cs` solo tiene `SpellCounteredEvent`. |
| P-03 | `CardNameNormalizer` en registros | Sin verificar | Declarado pendiente en docs; no se abrieron los registros. `DoubleFacedAndTokenTests` prueba el alias `Malakir Rebirth // Malakir Mire` en modo MDFC. |
| P-04 | `PutHandAbilityOnStack` con `card.CurrentZone` | Pendiente | Usa `Zone.Hand` fijo en `ZoneChangedEvent`. |
| P-05 | Test de fuente que cambia de zona antes de resolver | Pendiente | `ResolveTopOfStack` sigue con `state.GetCard` en dos ramas. |
| P-06 | Endurecer tests (`ErrorCode`, LIFO, Commander Tax 3 y 4 de maná) | Sin verificar | Declarado pendiente en docs. Algunos tests ya usan `ErrorCode` (p. ej. `InvalidOptionChoice`, `InvalidAbilityActivation`, `CastRestrictionNotMet`, `InsufficientMana`, `InvalidAttackDeclaration`, `CardNotAvailable`, `InvalidTarget`). |
| P-07 | (Opcional) `Register` que lance al duplicar | Pendiente | Declarado en docs. |
| P-08 | (Opcional) Plantillas de rampa, rituales y keywords | Pendiente | Declarado en docs. |

### Bloque B — UI de mecánicas del motor

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-10 | UI de `CastOptionKind` (Gift, Adventure, Room) | En curso | Implementado y con pruebas automatizadas (`19e364e`). Falta checklist manual en Godot. |
| P-11 | UI de selección para Convoke | En curso | Igual que P-10. |
| P-12 | Mazos favoritos en el Lobby | Pendiente | `[ ]` en `Docs/05`. |
| P-13 | Estadísticas locales de partidas | Pendiente | `[ ]` en `Docs/05`. |

### Bloque C — Contenido de cartas

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-20 | Importar mazos restantes | Hecho | `Data/decks/` tiene 11 mazos (meta 8–12). |
| P-21 | Auditar e implementar cobertura de cartas de los mazos nuevos | En curso | Clasificación: Aminatou (97) = 21 efectos específicos, 22 genéricos, 5 solo definición y 49 sin soporte identificado; Multiverse Reforged (100) = 13, 24, 7 y 56. Se implementaron y probaron `Buried Alive`, `Erode`, `Loyal Tutor` y `Ugin, Eye of the Storms`; `Necromancy` y el resto de la auditoría por mecánicas siguen pendientes. |
| P-22 | Partida real 4P por Tailscale | Pendiente | `[ ]` en `Docs/05`. Bitácora en `Docs/reference/bitacora-partidas.md`. |
| P-23 | Ramas de búsqueda pendientes: lanzar carta exiliada por *Bargain*, *Harmonize*, otras lealtades de *Liliana of the Dark Realms* | Pendiente | Declarado en `Docs/05`. |

### Bloque D — Mecánicas posiblemente ausentes

Regla: no implementar una mecánica si ninguna carta de los 11 mazos la necesita, verificando antes los tests y registros relevantes. El catálogo está clasificado, pero la revisión integral de tests sigue parcial. Cumplir primero las guardas de sincronía de la sección 0.

| ID | Mecánica | Estado | Verificación |
| :-- | :-- | :-- | :-- |
| P-30 | Capa 1: copia de permanentes | Parcial | `LayerEvaluator` solo implementa Capas 4, 6 y 7, pero *Vesuva* entra como copia de una tierra (`PlayLandAction.CopyTargetPermanentId`) y revierte al salir del campo (`StaticAndReplacementCardsTests`). Los clones generales de criaturas no están probados en los archivos revisados. |
| P-31 | Capa 2: cambio de control completo | Pendiente | Existe `ReturnControlAtEndOfTurnToPlayerId` en `CardInstance`. |
| P-32 | Capa 3: cambio de texto | Pendiente | No está en `LayerEvaluator`. |
| P-33 | Capa 5: cambio de color | Pendiente | No está en `LayerEvaluator`. |
| P-34 | Capa 7d: intercambio fuerza/resistencia | Pendiente | `EvaluatePowerToughness` solo cubre 7a–7c. |
| P-35 | Reemplazo del comandante (903.9) a mano/biblioteca | Parcial | `DeckCardsBlockTwoTests` prueba la elección de reemplazo hacia la Command Zone al morir (`ChooseCommanderZoneReplacementAction`, `PendingCommanderReplacements`). No se probó mano ni biblioteca. |
| P-40 | Partner / Background jugable | Sin verificar | `CommanderIds` es una lista; legalidad validada en `CommanderLegalityRules`. |
| P-41 | Monarch, Initiative, Day/Night | Sin verificar | No aparece en `PlayerState`; no se revisó `GameState`. |
| P-42 | Experiencia y energía | Pendiente | `PlayerState` solo tiene veneno y contadores de comandante. |
| P-43 | Sagas, Battles | Sin verificar | Depende de P-00a. |
| P-44 | Fases extra | Sin verificar | Hay turnos extra (`ExtraTurnPlayerIds`). |
| P-45 | Mutate, Morph, Foretell, Cascade, Storm | Sin verificar | Depende de P-00a. |

## 4. Plantilla de entrada por tarea

```
### P-XX — Título
- Estado: En curso (YYYY-MM-DD)
- Origen: [DOC|DED|VERIF]
- Archivos de test revisados antes de empezar:
- Archivos tocados:
- Tests añadidos:
- Docs actualizados:
- Contador de tests: antes N/N → después M/M
- Notas:
```

## 5. Rutina de cierre de sesión

1. `dotnet test` y anotar `N/N`.
2. Mover tareas terminadas a *Hecho* con fecha y commit.
3. Actualizar `Docs/05` y `tests-and-engine-improvements.md` con IDs y contador.
4. Documentar en la sección 9 cualquier mecánica probada que hayas encontrado sin documentar.
5. Escribir el *Siguiente paso*.
6. Commit: `docs: sincroniza estado tras P-XX`.

## 6. Registro de avance

### Hecho

El contador de cada fila conserva el resultado del cierre fechado; la base actual está en la sección 3.

| Fecha | ID | Commit | Tests (N/N) |
| :-- | :-- | :-- | :-- |
| 2026-12-07 | P-20 | `19e364e` | 331/331 + 20/20 |

### En curso
- P-10 y P-11: falta el checklist manual en Godot.
- P-21: clasificación de los dos mazos nuevos terminada; el barrido focalizado de suites antiguas redescubrió cobertura y actualizó la línea base a 114 efectos específicos. `Buried Alive` y `Erode` amplían Aminatou; `Loyal Tutor` y `Ugin, Eye of the Storms` amplían Multiverse. `Necromancy` y el resto de la auditoría por mecánicas siguen pendientes.
- Revisión parcial de la sección 9: los 20 archivos de `MtgEngine.Tests/Effects` listados en §9.2 no se revisaron exhaustivamente, y tampoco se completó el barrido de las demás carpetas de tests.

### Siguiente paso
- Prioridad de cobertura: escoger lotes P-21 de las categorías “solo definición” y “sin soporte identificado”, revisando los tests/registros de cada mecánica antes de codificar; después completar P-00a como auditoría reproducible de todos los registros.
- Carril de calidad del motor: cerrar el checklist manual P-10/P-11; después P-00b y las tareas P-02/P-01. No desplazar el inventario P-21 con estas tareas salvo que aparezca un bloqueo.

## 7. Casillas de `Docs/05` por corregir

- "Hechizos Modales, Valor `{X}` y Costes Alternativos" tiene todos sus subpuntos en `[x]`; revisar y marcar el padre.
- "Efectos Continuos / Layers Básicos (Nivel 5)" tiene todos sus subpuntos en `[x]`; revisar y marcar el padre.

## 8. Orden recomendado

Prioridad inmediata — cobertura de cartas:
1. Inventario P-21 clasificado: 97 nombres en `Aminatou_control_B3.txt` y 100 en `Multiverse_Reforged.txt`; 167 distintos en la unión. Revisar pruebas y registros de cada mecánica candidata antes de decidir que falta soporte.
2. Seleccionar nuevos lotes P-21 por evidencia y mecánicas reutilizables; completar P-00a para hacer automática la clasificación sin extrapolar la línea base de nueve mazos.

Carril de calidad y cierre:
3. Completar el checklist manual de P-10/P-11 y P-00b.
4. P-02, P-01, P-03 y P-06.
5. P-22 (partida real 4P) y bitácora; P-23 según los resultados de cobertura.
6. Bloque D solo si la auditoría demuestra que una mecánica es necesaria en los mazos actuales.
7. P-12, P-13 y opcionales.

## 9. Mecánicas con prueba que no estaban documentadas (revisión parcial, 2026-12-08)

Hallazgos previos: lectura de tests y búsqueda nominal de los dos catálogos nuevos en tests y Core. Esta actualización agrega búsquedas nominales de cartas candidatas de los nueve catálogos históricos e inspección de métodos coincidentes en `Effects`, además de una revisión focalizada de reanimación en `Victimize`, `Reanimate`, `Animate Dead` y `Dance of the Dead`; no equivale a revisar todos los nombres ni todos los archivos/carpetas del proyecto.

### 9.1 Archivos de test revisados

`NewDeckCommanderMechanicsTests` (lectura cortada al final del archivo), `CardAuditAndPhyrexianTests`, `KeywordsAndPreventionBlockThreeTests`, `DeckCardsBlockTwoTests`, `GroupFourRulingTests`, `ActivatedAbilitiesAndTriggersTests`, `RulingComplianceTests`, `StaticAndReplacementCardsTests`, `DoubleFacedAndTokenTests`, `AllSearchersPromptTests`, `AurasAndVehiclesBlockThreeTests`, `PlayFromExileBlockTwoTests`, `SpellEffectRegistryIntegrityTests`, `SpellEffectsAndTargetingTests`, `StationAndGiftTests`, `YgraDeckCoverageMatrixTests`, `NewDeckCardCoverageTests`, `NewDeckMissingEffectsTests` y `ForgeChoicesAndZethiBlockOneTests`.

Consulta puntual para P-21 (no equivale a revisión completa del archivo): `GroupTwoRulingFixesTests` y fragmentos de `TutorsAndLandsRulingTests`.

### 9.2 Archivos de test sin revisión exhaustiva (revisar antes de afirmar que algo falta)

`CardChoiceCommanderTests`, `CardChoiceContinuationTests`, `CardChoiceContractTests`, `CardChoiceSpellsTests`, `CardChoiceTriggerTests`, `DamageReplacementAndPowerDoublerTests`, `DeckLibrarySearchTests`, `DiscardCostAndHandAbilitiesTests`, `EmblemsAndConvokeTests`, `GroupOneCardChoiceTests`, `GroupTwoRulingFixesTests`, `GroupThreeTargetChoiceTests`, `LayerAndDamageReplacementTests`, `ModalAndXSpellTests`, `MultiTargetAndCastOptionsBlockFourTests`, `PreparedAdventureRoomAndMorbidTests`, `StackManipulationAndCopyTests`, `StarStatsAndLandAnimationTests`, `TutorsAndLandsRulingTests` y `ZethiMultikickerTests` (20 archivos de `Effects`). Tampoco se revisaron de forma exhaustiva las carpetas de test `Engine` (salvo nombres), `Scripting` (se consultó `ForgeChoicesAndZethiBlockOneTests`), `Views`, `Lobby`, `Networking`, `Mana`, `State`, `Cards` y `GodotClient.Tests`.

`GroupTwoRulingFixesTests` y `TutorsAndLandsRulingTests` se consultaron solo para las cartas candidatas indicadas abajo; siguen sin revisión exhaustiva y permanecen en esta lista.

### 9.3 Mecánicas y cartas con prueba

| Mecánica | Cartas probadas | Archivo |
| :-- | :-- | :-- |
| Food concedido por efecto continuo | *Ygra, Eater of All* | `NewDeckCommanderMechanicsTests` |
| Disparadores por sacrificar Food o artefactos | *Mirkwood Bats*, *Disciple of the Vault*, *Marionette Master*, *Marionette Apprentice*, *Camellia, the Seedmiser*, *Savvy Hunter*, *Mazirek* | `NewDeckCommanderMechanicsTests` |
| Ward—Sacrifice a Food | *Ygra, Eater of All* | `NewDeckCommanderMechanicsTests` |
| Fabricate (elección de contadores o Servo con `ResolveOptionChoiceAction`) | *Marionette Apprentice*, *Marionette Master* | `NewDeckCommanderMechanicsTests` |
| Maná solo para criaturas (`CreatureSpellManaPool`) | *Hazel of the Rootbloom* | `NewDeckCommanderMechanicsTests` |
| Duplicación de triggers (Magecraft, Storm-Kiln) | *Veyran, Voice of Duality* | `NewDeckCommanderMechanicsTests` |
| Copia solo del primer hechizo del turno | *Double Vision* | `NewDeckCommanderMechanicsTests` |
| Reemplazo de lote de tokens (Clue, Food, Treasure) | *Peregrin Took* + *Academy Manufactor*; dos *Academy Manufactor* apilados | `NewDeckCommanderMechanicsTests`, `StaticAndReplacementCardsTests` |
| Equipo con robo al morir la criatura | *Skullclamp* | `NewDeckCommanderMechanicsTests` |
| Otros efectos con prueba | *Y'shtola, Night's Blessed*, *Rootha, Mastering the Moment*, *Phyrexian Altar*, *Haywire Mite*, *Greta, Sweettooth Scourge* | `NewDeckCommanderMechanicsTests` |
| Maná Phyrexian pagado con vida | *Dismember* | `CardAuditAndPhyrexianTests` |
| Costes de sacrificio antes de entrar en la pila | *Warren Soultrader*, *Sylvan Safekeeper*, *Orcish Lumberjack*, *Zuran Orb*, *Lotus Petal* | `CardAuditAndPhyrexianTests` |
| Reducción de coste y tokens | *Herald of the Pantheon* + *Asceticism*, *Talrand, Sky Summoner*, *Cabaretti Courtyard* | `CardAuditAndPhyrexianTests` |
| Habilidades sin giro con la criatura girada o con mareo | *Beledros Witherbloom*, *Cavalier of Flame* | `ActivatedAbilitiesAndTriggersTests` |
| Habilidad desde la mano que exilia la carta | *Elvish Spirit Guide* | `ActivatedAbilitiesAndTriggersTests` |
| Elección entre opciones con validación (`InvalidOptionChoice`) | *Tireless Provisioner* (Food o Treasure) | `ActivatedAbilitiesAndTriggersTests` |
| Disparo una vez por turno rival | *Valgavoth, Harrower of Souls* | `ActivatedAbilitiesAndTriggersTests` |
| Serialización de red de acciones y eventos | `MatchJsonSerializer` | `ActivatedAbilitiesAndTriggersTests` |
| "No puede ser contrarrestado" | *Abrupt Decay* | `RulingComplianceTests` |
| Restricción de objetivo por valor de maná | *Abrupt Decay*, *Unearth* | `RulingComplianceTests` |
| Restricción por tipo de hechizo objetivo | *Dovin's Veto* | `RulingComplianceTests` |
| Exilio en vez de morir | *Anger of the Gods* | `RulingComplianceTests` |
| Efectos que benefician al controlador del objetivo | *Nature's Claim*, *Assassin's Trophy* | `RulingComplianceTests` |
| Aura de reanimación que retorna una criatura y modifica sus características; sacrificio de la criatura cuando el Aura sale | *Animate Dead* | `AurasAndVehiclesBlockThreeTests` |
| Aura de reanimación: criatura regresa girada, obtiene +1/+1, no se endereza en el paso de enderezar y puede enderezarse pagando `{1}{B}` en el mantenimiento de su controlador; al salir el Aura se sacrifica la criatura | *Dance of the Dead* | `NewDeckCardCoverageTests` (P-21); se prueba pagar o declinar, y que el maná genérico sin `{B}` no permite pagar |
| Buscar hasta tres criaturas propias y ponerlas en el cementerio | *Buried Alive* | `NewDeckMissingEffectsTests` (P-21); comprueba límite, filtro y destino |
| Destruir criatura o planeswalker y permitir a su controlador buscar una básica girada | *Erode* | `NewDeckMissingEffectsTests` (P-21); valida objetivo inválido y búsqueda del controlador correcto |
| Buscar, revelar, barajar y colocar un planeswalker al tope | *Loyal Tutor* | `NewDeckMissingEffectsTests` (P-21); comprueba filtro y evento de revelación |
| Disparadores por lanzar Ugin/hechizo incoloro; habilidades `+2`, `0` y `-11` | *Ugin, Eye of the Storms* | `NewDeckMissingEffectsTests` (P-21); usa colores impresos Oracle/Devoid y colores declarados en fichas; no evalúa efectos continuos que cambien colores |
| Tutor genérico a mano y tutor que coloca la carta en el tope a cambio de vidas | *Demonic Tutor*, *Vampiric Tutor* | `TutorsAndLandsRulingTests` (consulta puntual) |
| Fetchland: pago de vida y sacrificio; buscar por subtipo y pagar vida para que la shockland entre enderezada | *Bloodstained Mire*, *Blood Crypt* | `ActivatedAbilitiesAndTriggersTests` |
| Fetchland de Mountain/Plains resuelta con filtro válido | *Arid Mesa* | `AllSearchersPromptTests` |
| Maná condicionado por identidad de color del comandante y tierras del oponente | *Command Tower*, *Exotic Orchard* | `TutorsAndLandsRulingTests` (consulta puntual) |
| Disparador de contadores puestos en permanentes y elección de objetivo rival | *All Will Be One* | `DeckCardsBlockTwoTests` |
| Robo al convertirse un oponente en el segundo robo de su turno | *Faerie Mastermind* | `DeckCardsBlockTwoTests` |
| Devoción a negro en ETB, pérdida de vida rival y ganancia propia | *Gray Merchant of Asphodel* | `DeckCardsBlockTwoTests` |
| Disminución de fuerza/resistencia y drenaje cuando mueren criaturas de oponentes | *Massacre Wurm* | `GroupTwoRulingFixesTests` (consulta puntual) |
| Ritual que agrega tres manás negros | *Dark Ritual* | `SpellEffectsAndTargetingTests` |
| Exiliar criatura objetivo y ganar vida igual a su fuerza | *Swords to Plowshares* | `SpellEffectsAndTargetingTests` |
| Tierras con efectos propios | *Ancient Tomb*, *Golgari Rot Farm* | `RulingComplianceTests` |
| Token con tamaño ligado al hechizo lanzado | *Deekah, Fractal Theorist* | `RulingComplianceTests` |
| Coste adicional validado | *Harrow* | `RulingComplianceTests` |
| Reemplazo del comandante a la Command Zone (cementerio) | *Planetary Annihilation* con comandante en mesa | `DeckCardsBlockTwoTests` |
| Jugar tierras desde el cementerio y su proyección en la vista (`GraveyardLandPlayPermissionSources`) | *Crucible of Worlds*, *Icetill Explorer*, *Ancient Greenwarden*, *Six* | `StaticAndReplacementCardsTests` |
| Flashback proyectado en la vista (`CanCastWithFlashbackFromGraveyard`, `GraveyardCastPermissions`) | *Faithless Salvaging* | `StaticAndReplacementCardsTests` |
| Tierra que entra como copia de otra tierra y revierte | *Vesuva* (`PlayLandAction.CopyTargetPermanentId`) | `StaticAndReplacementCardsTests` |
| Lanzar desde el tope de la biblioteca con Coven; tope visible solo para el controlador (`ViewerTopLibraryCard`) | *Augur of Autumn* | `StaticAndReplacementCardsTests` |
| Restricción de lanzamiento (`CastRestrictionNotMet`) | *Dosan the Falling Leaf*, *Rakdos, Lord of Riots* | `StaticAndReplacementCardsTests` |
| Reducción de coste ligada a vida perdida por oponentes | *Rakdos, Lord of Riots* | `StaticAndReplacementCardsTests` |
| Impuesto por atacante pagado desde el pool | *Propaganda* | `StaticAndReplacementCardsTests` |
| Daño modificado por tipo de criatura elegido y contadores Fire | *Fated Firepower*, *Collective Inferno* | `StaticAndReplacementCardsTests` |
| Reemplazo de robo por tierra o no tierra | *Abundance* | `StaticAndReplacementCardsTests` |
| MDFC jugado por la cara posterior como tierra (`PlayBackFace`), entra girada y proyecta la imagen trasera | *Malakir Rebirth // Malakir Mire* | `DoubleFacedAndTokenTests` |
| Transformación por Landfall (7.ª tierra) y habilidad de lealtad de la cara trasera con token propio | *Nissa, Vastwood Seer // Nissa, Sage Animist* | `DoubleFacedAndTokenTests` |
| Reducción de coste y contadores de carga que transforman a tierra | *Primal Amulet // Primal Wellspring* | `DoubleFacedAndTokenTests` |
| Persist: objetivo propio no legendario en cementerio y retorno con contador `-1/-1` | *Persist* | `NewDeckCardCoverageTests` (P-21) |
| Coste adicional de sacrificar criatura, dos objetivos distintos en el cementerio propio y retorno girado | *Victimize* | `NewDeckCardCoverageTests` (P-21); se prueba que un objetivo que deja el cementerio no impide devolver el otro legal |
| Threshold de siete cartas en el cementerio al resolver | *Stitch Together* | `NewDeckCardCoverageTests` (P-21); la carta fuente no cuenta para el umbral |
| Retorno de permanente propio de valor de maná 3 o menos | *Sevinne's Reclamation* | `NewDeckCardCoverageTests` (P-21); *Flashback* sigue sin cobertura |
| Limpieza de criaturas y reducción de coste por criatura | *Vanquish the Horde* | `NewDeckCardCoverageTests` (P-21) |
| Exilio de permanente objetivo de valor de maná 4 o más | *Despark* | `NewDeckCardCoverageTests` (P-21) |
| Destrucción de artefacto, encantamiento o planeswalker objetivo | *Fracture* | `NewDeckCardCoverageTests` (P-21) |

El barrido focalizado de pruebas ya existentes amplió la evidencia explícita de la línea base de nueve mazos: la matriz ahora acredita 114 nombres con efectos específicos probados, frente a los 36 previamente documentados. `Docs/DeckCoverageMatrix.md` detalla cada carta, la prueba que aporta evidencia y las ramas aún no verificadas; los archivos de §9.2 y las demás carpetas siguen sin revisión exhaustiva, por lo que este resultado no es un inventario funcional completo.

### 9.4 Consecuencia para las métricas

`DeckCoverageMatrix` conserva por separado la línea base cuantitativa de nueve mazos (671 nombres: 114 efectos específicos, 15 soportes genéricos, 258 referencias sin prueba categorizada y 284 sin soporte identificado) y clasifica los dos nuevos: Aminatou (97: 21/22/5/49) y Multiverse Reforged (100: 13/24/7/56). La sección 9 registra además pruebas de comportamiento que no estaban en el resumen conservador. “Sin soporte identificado” no equivale a una demostración de ausencia funcional; cualquier lote de implementación requiere revisar de nuevo los tests y registros pertinentes.
