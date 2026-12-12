# 07 — Plan de Resolución de Pendientes y Sincronía Docs ↔ Código

> Documento operativo. Sincronizado desde la integración `1fd4a3e`, la clasificación y continuación P-21 (incluidos los lotes de Aminatou, Bello, Ygra y las limpiezas de mesa), el lote parcial P-24 de Prosper, el lote P-25 de costes alternativos y P-27 de UX de mesa/Lobby el 2026-12-10; la auditoría global de cartas y código sigue siendo parcial.
> Etiquetas de origen: **[DOC]** declarado en docs · **[DED]** deducido · **[VERIF]** por verificar.
> Estados: `Pendiente` · `En curso` · `Hecho` · `Sin verificar` (no se pudo comprobar en código).
> **Aviso de alcance:** se revisaron íntegramente los 46 archivos de `MtgEngine.Tests/Effects`, además de `CombatTriggersAndTrampleTests` en `Engine` y `ForgeChoicesAndZethiBlockOneTests` en `Scripting`. No se revisaron exhaustivamente las demás carpetas de tests ni todos los textos Oracle: P-21 incluye una auditoría focalizada de Ygra, P-24 clasifica las 88 cartas de Prosper como `86/2/0/0` (específico/genérico/registro sin prueba/sin soporte identificado), y P-25 cubre nueve cartas que requieren costes alternativos en los mazos. Esta clasificación no equivale a una auditoría funcional habilidad por habilidad; las categorías sin prueba no demuestran ausencia de soporte. Lo marcado `Pendiente` o `Sin verificar` puede estar implementado; verifica antes de programar.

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

## 3. Estado verificado (2026-12-10)

Base de pruebas: `MtgEngine.Tests` 527/527, `GodotClient.Tests` 69/69 y `GameLauncher.Tests` 16/16 (`dotnet test MtgCommander.sln`, 2026-12-12; incluye los lotes documentados de P-21 —con cobertura completa de los 85 nombres únicos de Bello (`83/2/0/0`) y configuración UI/AutoTap/pila para `Prototype`, `Impending` y `Offspring`, el lote multi-mazo de 44 cartas y los 19 planeswalkers de Multiverse Reforged—, P-24, P-25, P-26 y P-27). Godot 4.7.2 cargó `CardTileView.tscn` y `TableView.tscn` en modo headless el 2026-12-10, sin errores reportados.

### Paso 0 — Guardas de sincronía

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-00a | `DeckCardCoverageAuditTests` que genera `Docs/reference/cobertura-cartas.md` | Pendiente (parcial) | `YgraDeckCoverageMatrixTests` conserva la línea base de nueve mazos (`242/15/224/190`) y valida Bello (`83/2/0/0`), Ygra (`50/14/9/13`), Aminatou (`39/22/4/32`) y Multiverse (`49/24/6/21`), además de Prosper (`86/2/0/0`). Aún no audita automáticamente contra todos los registros ni compara cada habilidad; ver sección 9. |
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
| P-26 | Launcher de Windows con actualización segura | En curso | `Tools/GameLauncher` consulta por defecto `releases/latest/download/manifest.json`; `Tools/New-WindowsReleaseManifest.ps1` calcula el SHA-256 y genera la URL del ZIP por tag. La Release pública `v0.1.0` incluye manifiesto, ZIP y launcher, con assets verificados; falta probar instalación y actualización en otro Windows. |
| P-27 | Corregir affordances de mesa y causas de bloqueo en UI | En curso (código aplicado; editor pendiente) | `TableShortcutHandler` implementa F6 y bloquea Espacio ante `PendingOptionChoice`; prompts largos usan dos líneas y la mesa muestra feedback de rechazo temporal. El tooltip de las cartas en mano usa una capa propia, se posiciona encima de la carta y ajusta el texto dentro del viewport; permite pasar el cursor al tooltip sin cerrarlo inmediatamente. `CardTileView` aplica el mismo borde plateado tipo acero a los tooltips de carta; los prompts de decisión (acción de carta, general, mulligan y reemplazo de comandante) comparten ese marco metálico. También usa pulsos azul/ámbar/violeta para mareo, habilidades activadas y estáticas, sin rótulos `MS`/`ACT` ni `TAP` textual en tierras giradas. Los prompts de hechizo, habilidad y maná se anclan a la carta y reemplazan la barra inferior; el maná se elige con símbolos. Las cartas jugables desde cementerio/exilio ofrecen las acciones autorizadas existentes. Se corrigió la proyección y selección MDFC; el comandante local mide 144×201 px y «Marcar Listo» destaca. Se retiraron los títulos de las zonas de criaturas, tierras y permanentes de soporte, se aplanó su jerarquía y se centró la fila del comandante. Agrupar mazos por perfiles queda como propuesta; falta prueba visual manual en Godot. |

### Bloque C — Contenido de cartas

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-20 | Importar mazos restantes | Hecho | `Data/decks/` tiene 12 mazos (meta 8–12), incluido `prosper.txt`; su archivo sigue sin seguimiento en Git en este checkout. |
| P-21 | Auditar e implementar cobertura de cartas de los mazos | En curso | La matriz clasifica la línea base de nueve mazos en `242/15/224/190` (Bello `83/2/0/0`, Kuja `17/2/47/13`, Windgrace `35/4/38/14`, Y'shtola/`neko waifu` `37/1/15/39`, Valgavoth/`polilla` `20/2/48/18`, Rootha `16/1/7/63`, Ygra `50/14/9/13`), Aminatou `39/22/4/32` y Multiverse `49/24/6/21`. Los lotes recientes de P-21 completan las 85 cartas únicas de `Bello The bard.txt` (`BelloManaAndLandsTests`, `BelloCreaturesAndExpendTests`, `BelloVehiclesEnchantmentsAndSpellsTests`), 44 cartas staples/payoffs multi-mazo y los 19 planeswalkers de Multiverse Reforged (`MultiversePlaneswalkerBatchOneToThreeTests`, `MultiversePlaneswalkerBatchFourToSixTests`, `MultiverseTargetFilterTests`). La auditoría funcional completa de los demás mazos sigue pendiente. |
| P-24 | Auditoría e implementación completa de Prosper | En curso (86/88 específicas + 2 básicas) | Caché local valida las 100 cartas e imágenes; 58 pruebas P-24 (`NewDeckProsperTests`, `ProsperManaAndArtifactsTests`, `ProsperSpellsTests`, `ProsperCreaturesTests`) cubren 86 de las 88 cartas únicas con efecto específico probado y las 2 restantes (`Snow-Covered Mountain`, `Snow-Covered Swamp`) como tierras básicas con soporte genérico (`86/2/0/0`). Incluye `Bolas's Citadel`, `Sensei's Divining Top`, `Birgi // Harnfel`, `Electro`, `Party Thrasher`, `Pyre Rhymer // Molten Tide`, `Zenith Festival` (`Harmonize`), `Improvisation Capstone` (`Paradigm`), `Jeska's Will`, `Past in Flames`, `Bonus Round`, `Tendrils of Agony` y toda la base de maná/criaturas/rituales. `prosper.txt` está sin seguimiento en Git. |
| P-25 | Costes alternativos presentes en los mazos | En curso (lote inicial) | Añade costes alternativos de maná/vida, exilio, sacrificio y devolución de permanentes; cubre nueve cartas con tests de motor y prompts UI. `Mindbreak Trap` requiere que un mismo oponente haya lanzado al menos tres hechizos; solo se implementa un objetivo de los cuatro permitidos. No cubre todas las formas de pago ni todas las combinaciones con costes adicionales; ver sección 9. |
| P-22 | Partida real 4P por Tailscale | Pendiente | `[ ]` en `Docs/05`. Bitácora en `Docs/reference/bitacora-partidas.md`. |
| P-23 | Ramas de búsqueda pendientes: lanzar carta exiliada por *Bargain*, *Harmonize*, otras lealtades de *Liliana of the Dark Realms* | Pendiente | Declarado en `Docs/05`. |

### Bloque D — Mecánicas posiblemente ausentes

Regla: no implementar una mecánica si ninguna carta de los 12 mazos la necesita, verificando antes los tests y registros relevantes. La clasificación y revisión integral siguen parciales. Cumplir primero las guardas de sincronía de la sección 0.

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
| P-45 | Mutate, Morph, Foretell, Cascade, Storm | Parcial | `Galvanic Relay` (P-24) prueba Storm, incluyendo conteo global de hechizos anteriores y copias; las demás mecánicas siguen sin verificar y el inventario P-00a no está completo. |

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
| 2026-12-10 | P-21 | — | 466/466 + 64/64 + 16/16 |

### En curso
- P-10 y P-11: falta el checklist manual en Godot.
- P-21: clasificación nominal de los dos mazos nuevos terminada; la matriz registra Bello `17/2/33/33`, Ygra `40/15/11/20`, Aminatou `34/22/4/37` y Multiverse `19/24/6/51`, incluidos los efectos P-25. El lote actual añade pruebas para `Bag End Banquet`, `Circle of Dreams Druid`, `Elves of Deep Shadow`, `Fyndhorn Elves`, `Birds of Paradise`, `Sol Ring`, `Gilded Goose`, `Heroic Intervention`, `Culling Ritual`, `The Cabbage Merchant` y la entrada de `Campsite Cuisine`; `Arcane Signet` ya contaba con una prueba P-24. `Bag End Banquet` queda cubierto en su ETB y habilidad de maná; `Campsite Cuisine` sigue parcial: su rama de ataque que sacrifica X Foods no está cubierta. La auditoría funcional del resto de los mazos sigue pendiente.
- P-24: ampliación completa del mazo `prosper.txt`; 86/88 nombres únicos tienen evidencia específica probada y 2/88 son tierras básicas (`86/2/0/0`). Se añadieron 36 pruebas en `ProsperManaAndArtifactsTests`, `ProsperSpellsTests` y `ProsperCreaturesTests` (58 pruebas Prosper en total), cubriendo `Bolas's Citadel`, `Sensei's Divining Top`, `Arcane Signet`, `Fellwar Stone`, `Mox Amber`, `Talisman of Indulgence`, `Springleaf Drum`, `Liquimetal Torque`, `Ruby Medallion`, `Helm of Awakening`, `Command Beacon`, `Emergence Zone`, `Lindblum // Mage Siege`, `Bloodsoaked Insight`, `Jeska's Will`, `You Find Some Prisoners`, `Bonus Round`, `Past in Flames`, `Tendrils of Agony`, `Zenith Festival` (`Harmonize`), `Improvisation Capstone` (`Paradigm`), `Birgi // Harnfel`, `Electro`, `Party Thrasher`, `Pyre Rhymer // Molten Tide`, `Goldspan Dragon`, `Professional Face-Breaker`, `Dragon's Rage Channeler`, `Reckless Fireweaver`, `Nadier's Nightblade`, `Winter, Team Player`, `The Scarlet Witch`, `Treasonous Ogre`, `Grinning Ignus` y rituales/tierras condicionales.
- P-25: nueve cartas con costes alternativos probados, incluyendo la condición de *Mindbreak Trap*; su resolución solo admite un objetivo, aunque la carta permite hasta cuatro. Otras formas de pago y combinaciones quedan pendientes.
- P-26: launcher Windows, núcleo y configuración para GitHub Releases implementados; `GameLauncher.Tests` pasa 16/16. La Release pública `v0.1.0` incluye `manifest.json`, el ZIP y `GameLauncher.exe`; los tres assets responden correctamente. Falta validar instalación y actualización desde otro Windows.
- P-27: extensión de prompts contextuales, pulsos de habilidades y compactación/centrado de zonas implementada y probada; el cierre previo queda actualizado por el contador actual de §3. Falta probar visualmente en Godot la colocación del popup en cartas de mesa, mano, cementerio y exilio y revisar las nuevas proporciones de las zonas.
- Revisión de `MtgEngine.Tests/Effects` terminada: 46/46 archivos leídos íntegramente y hallazgos incorporados en §9. También se abrió `CombatTriggersAndTrampleTests`; el resto de `Engine`, `Views`, `Lobby`, `Networking`, `Mana`, `State`, `Cards`, `GodotClient.Tests` y `Scripting` no se revisó exhaustivamente.

### Siguiente paso
- Prioridad de cobertura: continuar P-21 con la rama pendiente de `Campsite Cuisine` y otras cartas de Ygra tras verificar tests y Core; `Bag End Banquet` ya quedó probado en su ETB y maná dinámico. Completar P-25 solo después de comprobar otras formas de coste alternativo en tests y registros, y P-00a como auditoría reproducible sin extrapolar.
- Carril de calidad del motor: cerrar el checklist manual P-10/P-11; después P-00b y las tareas P-02/P-01. No desplazar la auditoría de cartas con estas tareas salvo que aparezca un bloqueo.
- Distribución: completar P-26 probando descarga, instalación y actualización desde un Windows distinto; la Release `v0.1.0` y sus tres assets ya están publicados.

## 7. Casillas de `Docs/05` por corregir

- "Hechizos Modales, Valor `{X}` y Costes Alternativos" mantiene el padre en `[ ]`: el lote P-25 está probado, pero no se ha auditado ni cubierto todo patrón de coste alternativo.
- "Efectos Continuos / Layers Básicos (Nivel 5)" tiene todos sus subpuntos en `[x]`; revisar y marcar el padre.

## 8. Orden recomendado

Prioridad inmediata — cobertura de cartas:
1. Continuar P-21 con Ygra, empezando por la rama pendiente de `Campsite Cuisine` y las siguientes cartas priorizadas tras comprobar tests y Core. El lote actual incluye once implementaciones nuevas y la reclasificación de `Arcane Signet`; la clasificación no equivale a cobertura completa.
2. Continuar P-25 con otros patrones alternativos solo tras revisar texto y pruebas; completar P-00a para automatizar la clasificación sin extrapolar la línea base de nueve mazos.

Carril de calidad y cierre:
3. Completar el checklist manual de P-10/P-11 y P-00b.
4. P-02, P-01, P-03 y P-06.
5. P-22 (partida real 4P) y bitácora; P-23 según los resultados de cobertura.
6. Bloque D solo si la auditoría demuestra que una mecánica es necesaria en los mazos actuales.
7. P-12, P-13 y opcionales.

## 9. Mecánicas con prueba que no estaban documentadas (46/46 archivos `Effects` revisados; auditoría global parcial, 2026-12-10)

Hallazgos previos: lectura de tests y búsqueda nominal de los catálogos nuevos en tests y Core. Se revisaron integralmente los 44 archivos anteriores y, en esta actualización P-21, `YgraAdditionalCoverageTests` y `YgraFoodEngineTests`; para P-25 se comprobaron textos Oracle y registros de costes alternativos. *Mindbreak Trap* solo cubre un objetivo, no el máximo de cuatro de su texto Oracle. P-21 añade pruebas focalizadas para `Necromancy`, `Prosperous Innkeeper`, `Warstorm Surge`, `Farewell`, `Vandalblast`, `Toxic Deluge` y el lote Ygra detallado abajo; esto no representa una auditoría completa de los mazos. Para P-24 se clasificaron nominalmente las cartas Prosper y se abrieron coincidencias relevantes; esto no fue una auditoría exhaustiva de reglas ni textos Oracle.

### 9.1 Archivos de test revisados

`ActivatedAbilitiesAndTriggersTests`, `AllSearchersPromptTests`, `AlternativeConditionalCostTests`, `AlternativeSpellCostTests`, `AminatouDeckCoverageTests`, `AurasAndVehiclesBlockThreeTests`, `BelloDeckCoverageTests`, `CardAuditAndPhyrexianTests`, `CardChoiceCommanderTests`, `CardChoiceContinuationTests`, `CardChoiceContractTests`, `CardChoiceSpellsTests`, `CardChoiceTriggerTests`, `DamageReplacementAndPowerDoublerTests`, `DeckCardsBlockTwoTests`, `DeckLibrarySearchTests`, `DiscardCostAndHandAbilitiesTests`, `DoubleFacedAndTokenTests`, `EmblemsAndConvokeTests`, `GroupFourRulingTests`, `GroupOneCardChoiceTests`, `GroupThreeTargetChoiceTests`, `GroupTwoRulingFixesTests`, `KeywordsAndPreventionBlockThreeTests`, `LayerAndDamageReplacementTests`, `ModalAndXSpellTests`, `MultiTargetAndCastOptionsBlockFourTests`, `NewDeckCardCoverageTests`, `NewDeckCommanderMechanicsTests`, `NewDeckMissingEffectsTests`, `NewDeckProsperTests`, `NewDeckSweepSpellTests`, `PlayFromExileBlockTwoTests`, `PreparedAdventureRoomAndMorbidTests`, `RulingComplianceTests`, `SpellEffectRegistryIntegrityTests`, `SpellEffectsAndTargetingTests`, `StackManipulationAndCopyTests`, `StarStatsAndLandAnimationTests`, `StaticAndReplacementCardsTests`, `StationAndGiftTests`, `TutorsAndLandsRulingTests`, `YgraAdditionalCoverageTests`, `YgraDeckCoverageMatrixTests`, `YgraFoodEngineTests` y `ZethiMultikickerTests` (46 archivos de `Effects`, lectura íntegra).

También se revisaron `ForgeChoicesAndZethiBlockOneTests` en `MtgEngine.Tests/Scripting` y `CombatTriggersAndTrampleTests` en `MtgEngine.Tests/Engine` (búsqueda focalizada P-24; no implica lectura exhaustiva de esas carpetas).

### 9.2 Alcance todavía no revisado exhaustivamente

No quedan archivos de `MtgEngine.Tests/Effects` pendientes de lectura integral: se revisaron los 46 existentes. Sí quedan sin revisión exhaustiva los demás archivos de `Engine` (además de `CombatTriggersAndTrampleTests`), `Views`, `Lobby`, `Networking`, `Mana`, `State`, `Cards`, `GodotClient.Tests` y el resto de `Scripting` (solo se leyó `ForgeChoicesAndZethiBlockOneTests`). Una búsqueda nominal negativa en estas carpetas no demuestra que una mecánica carezca de soporte.

### 9.3 Mecánicas y cartas con prueba

| Mecánica | Cartas probadas | Archivo |
| :-- | :-- | :-- |
| Food concedido por efecto continuo | *Ygra, Eater of All* | `NewDeckCommanderMechanicsTests` |
| Disparadores por sacrificar Food o artefactos | *Mirkwood Bats*, *Disciple of the Vault*, *Marionette Master*, *Marionette Apprentice*, *Camellia, the Seedmiser*, *Savvy Hunter*, *Mazirek* | `NewDeckCommanderMechanicsTests` |
| Ward—Sacrifice a Food | *Ygra, Eater of All* | `NewDeckCommanderMechanicsTests` |
| Fabricate (elección de contadores o Servo con `ResolveOptionChoiceAction`) | *Marionette Apprentice*, *Marionette Master* | `NewDeckCommanderMechanicsTests` |
| Maná solo para criaturas (`CreatureSpellManaPool`) | *Hazel of the Rootbloom* | `NewDeckCommanderMechanicsTests` |
| Duplicación de triggers (Magecraft, Storm-Kiln) | *Veyran, Voice of Duality* + *Storm-Kiln Artist* (un hechizo produce dos Treasure al duplicar el disparador) | `NewDeckCommanderMechanicsTests` |
| Copia solo del primer hechizo del turno | *Double Vision* | `NewDeckCommanderMechanicsTests` |
| Reemplazo de lote de tokens (Clue, Food, Treasure) | *Peregrin Took* + *Academy Manufactor*; dos *Academy Manufactor* apilados | `NewDeckCommanderMechanicsTests`, `StaticAndReplacementCardsTests` |
| Reemplazo de creación de Treasure según los Xorn controlados, incluyendo copias y tandas de varias fichas | *Xorn* | `NewDeckProsperTests` (P-24); se prueba el límite del controlador, la no afectación de Food y una tanda real de `Inspired Tinkering` |
| Ganancia de vida según cantidad acumulada de hechizos; habilidad girada que paga 50 vidas y hace 50 daños | *Aetherflux Reservoir* | `NewDeckProsperTests` (P-24); se valida objetivo jugador/criatura/planeswalker, rechazo de tierra y protección del jugador; no se resuelve daño a permanentes |
| Maná dinámico por criaturas o Foods controlados, elección de cualquier color y daño propio al girar para maná | *Circle of Dreams Druid*, *Bag End Banquet*, *Birds of Paradise*, *Fyndhorn Elves*, *Elves of Deep Shadow*, *Sol Ring* | `YgraAdditionalCoverageTests` (P-21); *Bag End Banquet* cuenta Foods propios y no los de oponentes; en *Birds of Paradise* se verifican cinco colores disponibles y se resuelve una elección; *Circle* cuenta criaturas propias, no rivales |
| ETB de *Bag End Banquet* crea tres Foods | *Bag End Banquet* | `YgraAdditionalCoverageTests` (P-21); se confirma la cantidad de fichas de su disparador |
| Habilidades de Food: ETB, creación por coste, sacrificio para maná, triggers de hechizos/daño y coste de girar Food | *Gilded Goose*, *The Cabbage Merchant* | `YgraAdditionalCoverageTests` y `YgraFoodEngineTests` (P-21); el test de daño de combate inyecta el evento al gestor de triggers |
| ETB de encantamiento y entrada de criatura legendaria crean Food | *Campsite Cuisine* | `YgraFoodEngineTests` (P-21); parcial: el trigger de ataque y sacrificio de X Foods no está cubierto |
| Protección temporal de todos los permanentes propios | *Heroic Intervention* | `YgraAdditionalCoverageTests` (P-21); incluye tierras y excluye permanentes rivales |
| Destrucción global por valor de maná y elección independiente de maná negro/verde por cada permanente destruido | *Culling Ritual* | `YgraAdditionalCoverageTests` (P-21); prueba el resultado de destruir permanentes propios y rivales, preserva tierras y MV 3, y selecciona una distribución 2/1 |
| Maná limitado por identidad de color de comandante | *Arcane Signet* | `ProsperManaAndArtifactsTests` (P-24); la prueba verifica colores permitidos y rechaza uno fuera de identidad |
| Coste alternativo `{1}`, 1 vida y exiliar una carta azul de la mano | *Force of Will* | `AlternativeSpellCostTests` (P-25); comprueba selección obligatoria, pago y carta exiliada antes de resolver |
| Coste alternativo gratis durante turno rival, exiliar carta azul y exiliar el hechizo contrarrestado | *Force of Negation* | `AlternativeSpellCostTests` (P-25); rechaza usar el coste gratis en el propio turno |
| Coste alternativo de sacrificar criatura azul y contrarrestar hechizo no criatura | *Flare of Denial* | `AlternativeSpellCostTests` (P-25); comprueba sacrificio antes de resolver y objetivo de pila |
| Coste alternativo gratis al controlar comandante y exiliar criatura rival | *Deadly Rollick* | `AlternativeSpellCostTests` (P-25); rechaza el coste sin comandante |
| Coste alternativo de cuatro vidas al controlar Swamp; objetivo no negro de oponente | *Snuff Out* | `AlternativeSpellCostTests` (P-25); prueba falta de Swamp y restricción de pago de vida |
| Coste alternativo de dos vidas para hacer un daño | *Gut Shot* | `AlternativeSpellCostTests` (P-25); rechaza el pago con vida insuficiente |
| Coste alternativo gratis en turno rival y exilio de carta negra; destruye criaturas que entraron ese turno | *Force of Despair* | `AlternativeSpellCostTests` (P-25); distingue una criatura que ya estaba en el campo antes del turno |
| Coste alternativo de devolver dos Islas propias a la mano | *Gush* | `AlternativeSpellCostTests` (P-25); valida cantidad/subtipo, paga antes de resolver y roba dos cartas |
| Coste alternativo gratis cuando un mismo oponente lanzó al menos tres hechizos; exilia el hechizo objetivo | *Mindbreak Trap* | `AlternativeConditionalCostTests` (P-25); distingue el conteo individual por oponente y comprueba exilio. Parcial: el texto permite hasta cuatro objetivos; motor/UI solo admiten uno |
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
| Reanimación masiva: exiliar las criaturas de cementerios, sacrificar las criaturas del campo y devolver las exiliadas bajo el jugador correspondiente | *Living Death* | `AminatouDeckCoverageTests` (P-21); verifica dos jugadores con criaturas, controladores y que una carta no criatura permanece en el cementerio |
| Contrarrestar encantamiento/instantáneo/conjuro y dar un Bird 2/2 volador al controlador del hechizo objetivo | *Swan Song* | `AminatouDeckCoverageTests` (P-21); prueba objetivo de encantamiento, rechazo de hechizo de criatura y controlador correcto del token |
| ETB opcional para enderezar hasta cinco tierras, sin restricción de controlador o estado | *Peregrine Drake* | `AminatouDeckCoverageTests` (P-21); incluye una tierra rival y otra ya enderezada entre las opciones |
| Exiliar criatura objetivo y permitir que su controlador busque una tierra básica que entra girada | *Path to Exile* | `AminatouDeckCoverageTests` (P-21); valida zona de exilio, controlador que busca y entrada girada |
| Habilidades de lealtad: robar y devolver una carta al tope, parpadear un permanente propio y transferir permanentes no tierra entre jugadores vecinos | *Aminatou, the Fateshifter* | `AminatouDeckCoverageTests` (P-21); prueba el objetivo propiedad del jugador, el retorno bajo su control y las dos direcciones en cuatro jugadores |
| Aura de reanimación: criatura regresa girada, obtiene +1/+1, no se endereza en el paso de enderezar y puede enderezarse pagando `{1}{B}` en el mantenimiento de su controlador; al salir el Aura se sacrifica la criatura | *Dance of the Dead* | `NewDeckCardCoverageTests` (P-21); se prueba pagar o declinar, y que el maná genérico sin `{B}` no permite pagar |
| Aura de reanimación con objetivo en disparador ETB, permiso de lanzamiento con flash y sacrificio al siguiente cleanup si se lanzó fuera de ventana de conjuro; la criatura se sacrifica cuando el Aura sale | *Necromancy* | `NewDeckCardCoverageTests` (P-21); incluye elección entre cartas de distintos cementerios; no cubre todas las interacciones de objetivo/control |
| Buscar hasta tres criaturas propias y ponerlas en el cementerio | *Buried Alive* | `NewDeckMissingEffectsTests` (P-21); comprueba límite, filtro y destino |
| Destruir criatura o planeswalker y permitir a su controlador buscar una básica girada | *Erode* | `NewDeckMissingEffectsTests` (P-21); valida objetivo inválido y búsqueda del controlador correcto |
| Buscar, revelar, barajar y colocar un planeswalker al tope | *Loyal Tutor* | `NewDeckMissingEffectsTests` (P-21); comprueba filtro y evento de revelación |
| Disparadores por lanzar Ugin/hechizo incoloro; habilidades `+2`, `0` y `-11` | *Ugin, Eye of the Storms* | `NewDeckMissingEffectsTests` (P-21); usa colores impresos Oracle/Devoid y colores declarados en fichas; no evalúa efectos continuos que cambien colores |
| Tutores filtrados y genéricos, elección opcional cuando se permite no encontrar, carta a la mano o al tope y Spell Mastery | *Rampant Growth*, *Merchant Scroll*, *Enlightened Tutor*, *Demonic Tutor*, *Vampiric Tutor*, *Dark Petition* | `TutorsAndLandsRulingTests`; se comprueban filtros, información oculta, barajar/tope y la rama con Spell Mastery |
| Fetchland: pago de vida y sacrificio; buscar por subtipo y pagar vida para que la shockland entre enderezada | *Bloodstained Mire*, *Blood Crypt* | `ActivatedAbilitiesAndTriggersTests` |
| Fetchland de Mountain/Plains resuelta con filtro válido | *Arid Mesa* | `AllSearchersPromptTests` |
| Maná condicionado por identidad de color del comandante y tierras del oponente | *Command Tower*, *Exotic Orchard* | `TutorsAndLandsRulingTests`; incluye disponibilidad de colores y evita recursión entre `Exotic Orchard` |
| ETB para elegir jugador y exiliar su cementerio | *Bojuka Bog* | `GroupThreeTargetChoiceTests` |
| Tutor de cualquier carta desde biblioteca al cementerio | *Entomb* | `AllSearchersPromptTests` |
| Hechizo `{X}` que drena a los oponentes y gana vida | *Exsanguinate* | `ActivatedAbilitiesAndTriggersTests`; se prueba con `{X}=3`, con aserciones de un oponente y la vida ganada por el lanzador |
| Coste adicional de pagar X vidas y reducción de fuerza/resistencia de todas las criaturas | *Toxic Deluge* | `NewDeckSweepSpellTests` (P-21); comprueba vida insuficiente, lanzamiento gratis desde exilio que conserva el pago de X, múltiples controladores, una criatura que sobrevive y el prompt de X en Godot |
| *Spectacle* que exilia dos cartas con permiso jugable | *Light Up the Stage* | `MultiTargetAndCastOptionsBlockFourTests`; no comprueba expiración ni jugar cada carta exiliada |
| Disparo al sacrificarse un permanente y elección de objetivo para hacer 1 daño | *Mayhem Devil* | `GroupThreeTargetChoiceTests`; Treasure sacrificado mata a una criatura 1/1 |
| Tres modos modales: exiliar cementerio, destruir artefacto y daño de criaturas | *Rakdos Charm* | `ModalAndXSpellTests`; el modo de daño con modificadores también se cubre en `DamageReplacementAndPowerDoublerTests` |
| Reanimar criatura de cementerio rival bajo control propio | *Reanimate* | `ActivatedAbilitiesAndTriggersTests`, `DeckCardsBlockTwoTests`; el coste de vida sigue sin comprobarse |
| Escape desde cementerio y exilio posterior del hechizo | *Underworld Breach* | `MultiTargetAndCastOptionsBlockFourTests`; la prueba lanza un hechizo genérico con Escape mientras controla Breach |
| Disparador de contadores puestos en permanentes y elección de objetivo rival | *All Will Be One* | `DeckCardsBlockTwoTests` |
| Robo al convertirse un oponente en el segundo robo de su turno | *Faerie Mastermind* | `DeckCardsBlockTwoTests` |
| Devoción a negro en ETB, pérdida de vida rival y ganancia propia | *Gray Merchant of Asphodel* | `DeckCardsBlockTwoTests` |
| Disminución de fuerza/resistencia de criaturas rivales y drenaje solo al oponente cuya criatura murió | *Massacre Wurm* | `GroupTwoRulingFixesTests`; también interactúa con una criatura animada por Bello |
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
| Animar artefactos y encantamientos por valor de maná, aplicar capas y dar indestructible/haste/trample; robar al hacer daño de combate | *Bello, Bard of the Brambles* + *Gilded Lotus*, *Street Riot* | `LayerAndDamageReplacementTests`; se comprueba que deja de animar en el turno rival |
| ETB crea Treasure; otra criatura propia que entra da 1 vida | *Prosperous Innkeeper* | `NewDeckCommanderMechanicsTests` (P-21); se excluyen la propia entrada, criaturas rivales y permanentes no criatura |
| ETB de criatura propia permite elegir objetivo y hace daño igual a su fuerza; atribución del daño y fuerza al resolver, modificadores y último estado conocido | *Warstorm Surge* | `BelloDeckCoverageTests` (P-21); prueba jugador, criatura/planeswalker como elegibles, `Gratuitous Violence`, aumento de fuerza antes de resolver, captura antes de salir y objetivo que deja de ser legal. No incluye Battles ni toda la auditoría funcional de Bello |
| Orden y alcance de reemplazos de daño, incluyendo daño no de combate, combate y autodaño | *Tomik, Izzet Sparkmage*, *Solphim, Mayhem Dominus*, *Torbran, Thane of Red Fell*, *City on Fire*, *Gratuitous Violence*, *Ancient Tomb* | `DamageReplacementAndPowerDoublerTests`, `LayerAndDamageReplacementTests`; no todos los posibles órdenes de reemplazo |
| Destruir objetivos por tipo y criaturas animadas; Landfall que genera Insects y duplica al llegar a seis tierras | *Bedevil*, *Scute Swarm*, *Bello, Bard of the Brambles* | `GroupTwoRulingFixesTests`; se filtran objetivos y se prueba crecimiento exponencial de tokens |
| Elección y continuación tras costes/efectos de sacrificio o descarte | *Korvold, Fae-Cursed King*, *The Gitrog Monster*, *Lord Windgrace*, *Time Wipe*, *Roiling Regrowth*, *Planar Engineering* | `CardChoiceCommanderTests`, `CardChoiceContinuationTests`, `CardChoiceTriggerTests`; incluye casos de elección opcional, única opción y sin opciones |
| Elección de cartas de mano y descarte; devuelve y roba según si se descartó una tierra | *Life from the Loam*, *Frantic Search*, *Faithful Mending*, *Cornered by Black Mages*, *Golgari Rot Farm*, *Lord Windgrace* | `CardChoiceSpellsTests`, `CardChoiceTriggerTests`; no todas las aserciones cubren cada resultado de robo impreso |
| Selección de tierras para sacrificar/buscar o devolver; tierras propias y de cementerios rivales | *Scapeshift*, *Valakut Awakening*, *Brainstorm*, *Titania*, *Soul of Windgrace*, *Binding the Old Gods*, *Worldsoul's Rage* | `GroupOneCardChoiceTests`; incluye el número elegido, filtros y continuaciones de búsqueda |
| Coste adicional de descarte/sacrificio, Cycling y Channel desde la mano | *Thrill of Possibility*, *Grab the Prize*, *Harrow*, *Culling the Weak*, *Infernal Plunge*, *Canyon Slough*, *Boseiju, Who Endures*, *Soul of Windgrace* | `DiscardCostAndHandAbilitiesTests`; costes se pagan antes de la pila y permanecen pagados si contrarrestan el hechizo |
| Daño directo de 3 a criatura o jugador y su interacción con reemplazos | *Lightning Bolt* | `DamageReplacementAndPowerDoublerTests`, `GroupTwoRulingFixesTests`; se comprueba daño a criatura/jugador y escenarios con daño modificado |
| Emblemas de planeswalker y sus disparadores; Convoke paga símbolos de color y habilita elecciones posteriores | *Chandra, Awakened Inferno*, *Nissa, Vital Force*, *Ob Nixilis Reignited*, *Wrenn and Seven*, *City on Fire*, *Lethal Scheme*, *Pile On* | `EmblemsAndConvokeTests`; incluye Connive y Surveil tras resolver hechizos |
| Modos de planeswalker, emblemas y tierras animadas con duraciones distintas | *Nissa, Vital Force*, *Nissa, Sage Animist*, *Raging Ravine*, *Restless Ridgeline*, *Lumra, Bellow of the Woods*, *Cultivator Colossus*, *Psychosis Crawler* | `StarStatsAndLandAnimationTests`, `GroupOneCardChoiceTests`; se cubren estadísticas dinámicas, fin de turno y transformación permanente |
| Costes alternativos y multikicker, selección de objetivos múltiples, Flashback, Spectacle, Spree, Escape y Retrace | *Cyclonic Rift*, *Tear Asunder*, *Zethi, Arcane Blademaster*, *Faithful Mending*, *Light Up the Stage*, *Insatiable Avarice*, *Underworld Breach*, *Six* | `MultiTargetAndCastOptionsBlockFourTests`, `ZethiMultikickerTests`; Escape/Flashback también se exilian al ser contrarrestados |
| Adventure con permiso de lanzamiento desde exilio; habitación, puertas, Morbid y copia del siguiente hechizo | *Bramble Familiar // Fetch Quest*, *Spiked Corridor // Torture Pit*, *Séance Board*, *Primal Amulet // Primal Wellspring* | `PreparedAdventureRoomAndMorbidTests`; se ejercitan las dos caras/puertas y el permiso específico de Adventure |
| Redirección de hechizos y objetivos, copia de hechizos y restricciones de bloqueo | *Bolt Bend*, *Imp's Mischief*, *Chef's Kiss*, *Repeated Reverberation*, *Zada, Hedron Grinder*, *Dual Casting*, *Untimely Malfunction* | `StackManipulationAndCopyTests`; se verifican nuevos objetivos y conteos de copias de esos casos |
| Multikicker con objetivo de cementerio y valores recordados tras salir la fuente | *Zethi, Arcane Blademaster* | `CardChoiceCommanderTests`, `ZethiMultikickerTests`; la prueba de último dato conocido cubre a Zethi retirada antes de resolver su ETB |
| Disparadores por hechizos de oponentes, límite de robo y moler por entrada de permanente | *Kambal, Consul of Allocation*, *Lotho, Corrupt Shirriff*, *Narset, Parter of Veils*, *Altar of the Brood* | `NewDeckCommanderMechanicsTests`; se prueban condiciones de oponente/turno y el primer evento de mill |
| Reemplazo de robo por tierra o no tierra | *Abundance* | `StaticAndReplacementCardsTests` |
| MDFC con tipos/texto combinados: conserva tipo y reglas de la cara frontal; jugar cara posterior tierra muestra nombre/arte y usa solo su habilidad; las dos caras tierra permiten elegir la posterior | *Malakir Rebirth // Malakir Mire*, *Blightstep Pathway // Searstep Pathway* | `DoubleFacedAndTokenTests` (P-27), `ModalDoubleFacedLandPromptTests` (P-27); incluye proyección `Searstep Pathway` y producción exclusiva de `{R}` |
| Transformación por Landfall (7.ª tierra) y habilidad de lealtad de la cara trasera con token propio | *Nissa, Vastwood Seer // Nissa, Sage Animist* | `DoubleFacedAndTokenTests` |
| Reducción de coste y contadores de carga que transforman a tierra | *Primal Amulet // Primal Wellspring* | `DoubleFacedAndTokenTests` |
| Persist: objetivo propio no legendario en cementerio y retorno con contador `-1/-1` | *Persist* | `NewDeckCardCoverageTests` (P-21) |
| Coste adicional de sacrificar criatura, dos objetivos distintos en el cementerio propio y retorno girado | *Victimize* | `NewDeckCardCoverageTests` (P-21); se prueba que un objetivo que deja el cementerio no impide devolver el otro legal |
| Threshold de siete cartas en el cementerio al resolver | *Stitch Together* | `NewDeckCardCoverageTests` (P-21); la carta fuente no cuenta para el umbral |
| Retorno de permanente propio de valor de maná 3 o menos | *Sevinne's Reclamation* | `NewDeckCardCoverageTests` (P-21); *Flashback* sigue sin cobertura |
| Limpieza de criaturas y reducción de coste por criatura | *Vanquish the Horde* | `NewDeckCardCoverageTests` (P-21) |
| Exilio de permanente objetivo de valor de maná 4 o más | *Despark* | `NewDeckCardCoverageTests` (P-21) |
| Destrucción de artefacto, encantamiento o planeswalker objetivo | *Fracture* | `NewDeckCardCoverageTests` (P-21) |
| Selección de uno o más modos para exiliar tipos de permanentes y/o todos los cementerios | *Farewell* | `NewDeckSweepSpellTests` (P-21); se comprueban modos combinados, una modalidad individual, los cementerios de varios jugadores y las categorías no elegidas |
| Destrucción de artefacto objetivo y modo Overload que afecta solo artefactos de oponentes | *Vandalblast* | `NewDeckSweepSpellTests` (P-21); se validan objetivo propio/no artefacto, permanentes no artefacto y artefactos controlados por quien lanza |
| Disparo de fin de turno, permiso de juego desde exilio y Treasure al jugar tierra/hechizo desde exilio | *Prosper, Tome-Bound* | `NewDeckProsperTests` (P-24); no se dispara por hechizos lanzados desde la mano |
| Coste de maná, giro y contador de deseo; búsqueda a la mano y transferencia de control elegida después | *Wishclaw Talisman* | `NewDeckProsperTests` (P-24); otros buscadores de biblioteca tienen pruebas genéricas aparte |
| Impulse draw, permisos de exilio y coste alternativo por cartas rojas | *Apex of Power*, *Commune with Lava*, *Ignite the Future*, *Inspired Tinkering*, *March of Reckless Joy*, *Reckless Impulse* | `NewDeckProsperTests` (P-24); ramas indicadas y permisos se prueban por carta |
| Storm global solo por hechizos anteriores y resolución de copias | *Galvanic Relay* | `NewDeckProsperTests` (P-24); no demuestra soporte para todo hechizo con Storm |
| Disparador diferido: poner en cementerio solo cartas aún en exilio y crear Spawn por carta | *Glimpse the Impossible* | `NewDeckProsperTests` (P-24); se prueba el sacrificio del token para agregar `{C}` |
| Daño de combate a jugador: disparador y creación de Treasure | *Ragavan, Nimble Pilferer* | `CombatTriggersAndTrampleTests`; no se prueban las otras habilidades/keywords de la carta |
| Capa continua que hace Swamp a todas las tierras | *Urborg, Tomb of Yawgmoth* | `SpellEffectsAndTargetingTests`; se comprueba maná negro, subtipo y reversión al salir |
| Color de maná disponible para un artefacto | *Sol Ring* | `SpellEffectsAndTargetingTests`; solo comprueba el color incoloro disponible, no activación ni cantidad de maná |
| Piedras de maná contextuales, daño propio de artefacto y reductores de coste globales/propios | *Arcane Signet*, *Fellwar Stone*, *Mox Amber*, *Talisman of Indulgence*, *Ruby Medallion*, *Helm of Awakening*, *The Scarlet Witch* | `ProsperManaAndArtifactsTests`, `ProsperCreaturesTests` (P-24) |
| Artefactos y tierras utilitarias activadas: girar criatura, tipo Artifact EOT, reordenar top 3, jugar del tope pagando vidas, devolver comandante y dar Flash | *Springleaf Drum*, *Liquimetal Torque*, *Sensei's Divining Top*, *Bolas's Citadel*, *Command Beacon*, *Emergence Zone*, *Cabal Coffers*, *Shadowblood Ridge* | `ProsperManaAndArtifactsTests` (P-24) |
| Tierras condicionales y Adventure en carta con cara frontal tierra | *Dragonskull Summit*, *Foreboding Ruins*, *Haunted Ridge*, *Luxury Suite*, *Smoldering Marsh*, *Lindblum, Industrial Regency // Mage Siege* | `ProsperManaAndArtifactsTests` (P-24) |
| Rituales, maná por Swamps/tierras giradas, modales con comandante, copias globales, Flashback temporal, Storm, Harmonize y Paradigm | *Seething Song*, *Cabal Ritual*, *Rite of Flame*, *Mana Geyser*, *Bubbling Muck*, *Faithless Looting*, *Peer into the Abyss*, *Abrade*, *Jeska's Will*, *You Find Some Prisoners*, *Bloodsoaked Insight // Sanguine Morass*, *Bonus Round*, *Past in Flames*, *Tendrils of Agony*, *Zenith Festival*, *Improvisation Capstone* | `ProsperSpellsTests` (P-24) |
| Triggers de artefactos/tokens/hechizos/combate/salida, retención de maná rojo, cara trasera MDFC no-tierra, Convoke desde exilio, Delirium y Prepared | *Reckless Fireweaver*, *Nadier's Nightblade*, *Winter, Team Player*, *Treasonous Ogre*, *Grinning Ignus*, *Dragon's Rage Channeler*, *Goldspan Dragon*, *Professional Face-Breaker*, *Birgi, God of Storytelling // Harnfel, Horn of Bounty*, *Electro, Assaulting Battery*, *Party Thrasher*, *Pyre Rhymer // Molten Tide*, *Storm-Kiln Artist* (+1/+0 por artefacto) | `ProsperCreaturesTests` (P-24) |
| Remoción, exilio, contrahechizos filtrados, limpiezas, Fog, tesoros y recursión masiva multi-mazo (19 hechizos) | *Anguished Unmaking*, *Utter End*, *Vindicate*, *Void Rend*, *Mortify*, *Unsummon*, *Overkill*, *Supernatural Stamina*, *Final Judgment*, *Cleansing Nova*, *Fog*, *Essence Scatter*, *Sinister Sabotage*, *Mental Misstep*, *Cut a Deal*, *Brass's Bounty*, *Big Score*, *Return to the Light Realms*, *Wisdom of Ages* | `MultiDeckStapleSpellsTests` (P-21); incluye `ErrorCode.InvalidTarget`, `can't be countered`, Phyrexian `{U/P}`, Surveil 1 y prevención de daño de combate |
| Disparadores multi-mazo de ETB, robo rival, muertes (1/turno), tierras jugadas, enderezado, lealtad extra, hechizos y daño por tierra (16 permanentes) | *Authority of the Consuls*, *Baleful Strix*, *Blood Seeker*, *Underworld Dreams*, *Razorkin Needlehead*, *Kederekt Parasite*, *Nightshade Harvester*, *Morbid Opportunist*, *Horn of Greed*, *Amulet of Vigor*, *Oath of Gideon*, *Prismari Pianist*, *Hermes, Overseer of Elpis*, *Guardian Project*, *Consecrated Sphinx*, *Manabarbs* | `MultiDeckStapleTriggersTests` (P-21); `Horn of Greed` distingue jugar tierra vs ramp; `Consecrated Sphinx` usa `OptionChoiceManager` |
| Estáticos, multiplicadores/reemplazos de fichas, bloqueadores de artefactos/turno, maná y los 6 Talismans (15 permanentes) | *Parallel Lives*, *Bilbo, Fellow Conspirator*, *Chromatic Lantern*, *Decanter of Endless Water*, *Stormcatch Mentor*, *Collector Ouphe*, *Grand Abolisher*, *Blind Obedience*, *Worn Powerstone*, *Talisman of Creativity*, *Talisman of Dominance*, *Talisman of Hierarchy*, *Talisman of Progress*, *Talisman of Conviction*, *Talisman of Impulse* | `MultiDeckStaticAndManaStaplesTests` (P-21); verifica `ErrorCode.InvalidAbilityActivation`, `ErrorCode.CastRestrictionNotMet` y 1 daño en maná de color de los Talismans |
| Planeswalkers de Multiverse Reforged (19 cartas): habilidades de lealtad, 4 `TargetKind` nuevos + proyección `CardView.ManaValue` / `TableTargetFilter`, duplicación global de fichas (*Elspeth*), reducción `{2}` a hechizos incoloros (*Ugin Ineffable*), bloqueo de artefactos rivales (*Karn*) e inicialización ETB desde mano (*Ugin Spirit Dragon* `-10`) | *Ajani Unrelenting*, *Chandra, Torch of Defiance*, *Kaya the Inexorable*, *Jace, the Mind Sculptor*, *Nicol Bolas, Dragon-God*, *Ugin, the Ineffable*, *Elspeth, Storm Slayer*, *Ugin, the Spirit Dragon*, *Vraska, Betrayal's Sting*, *Dack Fayden*, *Teferi, Temporal Archmage*, *The Eternal Wanderer*, *Will Kenrith*, *Karn, the Great Creator*, *Nicol Bolas, Planeswalker*, *The Theorist, Jace Beleren*, *Jace, Multiverse Architect*, *Jace, Reality Sculptor*, *Commodore Guff* | `MultiversePlaneswalkerBatchOneToThreeTests`, `MultiversePlaneswalkerBatchFourToSixTests`, `MultiverseTargetFilterTests` (P-21); varias habilidades secundarias, emblemas y proliferar siguen marcados como pendientes en `MultiversePlaneswalkerRegistry` |
| Cobertura completa de Bello (85/85 únicas: `83/2/0/0`): Expend 4/8 (`ManaExpendedEvent`), Offspring, Prototype, Impending + contadores `Time` (animables por Bello), Regenerar (`Asceticism`), maná solo artefactos (`Vibranium`), Scry de `Path of Ancestry`, exilio vinculado (`Keen-Eyed Curator`, `Nautiloid Ship`), Monstrosity 5, Descend 4, paso de robo (`Sylvan Library`), modos de `Glorious Sunrise`, copias temporales (`Kindred Charge`), `Tibalt's Trickery` completo, `Take Out the Trash` (objetivo criatura/planeswalker + rummage con Raccoon), `Gilded Lotus` (3 manás de un color) y toda la base de tierras/vehículos/ramp | *Muerra, Trash Tactician*, *Teapot Slinger*, *Trailtracker Scout*, *Wandertale Mentor*, *Coati Scavenger*, *Keen-Eyed Curator*, *Giggling Skitterspike*, *Skitterbeam Battalion*, *Prosperous Bandit*, *Earthrumbler*, *Esika's Chariot*, *Nautiloid Ship*, *Skysovereign, Consul Flagship*, *The Regalia*, *Vibranium Mining Mech*, *Hoard Hauler*, *N'Yami-Class Mother Ship*, *Overlord of the Boilerbilges*, *Sight of the Scalelords*, *Thickest in the Thicket*, *Glorious Sunrise*, *Sylvan Library*, *Kindred Charge*, *Berserkers' Onslaught*, *Lightning Greaves*, *Asceticism*, *Chaos Warp*, *Take Out the Trash*, *Tibalt's Trickery*, *Cinder Glade*, *Copperline Gorge*, *Game Trail*, *Karplusan Forest*, *Rockfall Vale*, *Sheltered Thicket*, *Tranquil Thicket*, *Gilded Lotus*, *Thran Dynamo*, *Path of Ancestry*, *Terramorphic Expanse*, *Farseek*, *Nature's Lore*, *Foundry Inspector*, *Jhoira's Familiar*, *Konstrari Improviser // Soul Tether*, *Bramble Familiar // Fetch Quest* | `BelloManaAndLandsTests`, `BelloCreaturesAndExpendTests`, `BelloVehiclesEnchantmentsAndSpellsTests` (P-21); 26 pruebas nuevas cubren las 83 cartas no básicas de Bello y dejan las 2 básicas (`Forest`, `Mountain`) en soporte genérico (`83/2/0/0`) |

El barrido focalizado de pruebas ya existentes y P-21 amplió la evidencia explícita de la línea base de nueve mazos: la matriz acredita 132 nombres con efectos específicos probados, frente a los 36 previamente documentados. P-21 añade además cobertura focalizada para `Prosperous Innkeeper` en Ygra, `Warstorm Surge` en Bello, `Farewell`, `Vandalblast` y `Toxic Deluge` en Multiverse/Prosper, y las once filas P-21/P-24 detalladas en la sección de Ygra. La lectura integral de 46/46 archivos de `Effects` reduce el riesgo de pasar por alto pruebas en esa carpeta, pero no clasifica todos sus casos por cada carta ni cubre las demás carpetas de tests; `Docs/DeckCoverageMatrix.md` conserva los límites de las ramas documentadas y no representa un inventario funcional completo.

### 9.4 Clasificación de Prosper (P-24/P-25/P-21/P-27)

Tras completar los tres lotes nuevos de Prosper (`ProsperManaAndArtifactsTests`, `ProsperSpellsTests` y `ProsperCreaturesTests`), la matriz clasifica las 88 cartas únicas de `prosper.txt` en **`86/2/0/0`**: 86 con efecto específico probado y 2 tierras básicas de nieve (`Snow-Covered Mountain`, `Snow-Covered Swamp`) en soporte genérico probado. Ninguna carta del mazo queda sin soporte identificado ni solo como definición sin prueba.

### 9.5 Consecuencia para las métricas

`DeckCoverageMatrix` conserva por separado la línea base cuantitativa de nueve mazos (671 nombres: 242 efectos específicos, 15 soportes genéricos, 224 referencias sin prueba categorizada y 190 sin soporte identificado), clasifica Bello (85: 83/2/0/0), Ygra (86: 50/14/9/13), Aminatou (97: 39/22/4/32), Multiverse Reforged (100: 49/24/6/21) y `prosper.txt` (88: 86/2/0/0). La auditoría funcional completa de los demás mazos sigue pendiente; “Sin soporte identificado” no equivale a una demostración de ausencia.
