# 07 — Plan de Resolución de Pendientes y Sincronía Docs ↔ Código

> Documento operativo. Se basa en la revisión de `Docs/03`–`06` y `tests-and-engine-improvements.md`.
> Etiquetas: **[DOC]** pendiente declarado en docs · **[DED]** deducido al comparar docs y carpetas · **[VERIF]** hay que verificar en el código antes de trabajarlo.
> Última actualización: 2026-12-07. Actualiza esta fecha en cada commit que toque este archivo.

---

## 1. Reglas de trabajo (para no perder rastro)

1. **Una tarea = un ID** (`P-01`, `P-02`...). El ID aparece en: este archivo, el mensaje de commit, el nombre del test y el comentario de la carta si aplica.
2. **Ciclo por tarea:** `Pendiente → En curso → Hecho`. Solo se marca `[x]` cuando se cumplen los puntos de la *Definición de Hecho* (sección 2).
3. **Un solo lugar de verdad por tema:**
   - Estado de fases y UI → `Docs/05-Pendientes-Pre-Arena.md`.
   - Estado de tests y motor → `Docs/tests-and-engine-improvements.md`.
   - Roadmap general → `Docs/04-Roadmap-y-Milestones.md`.
   - Este archivo → backlog detallado con IDs y criterios. Los otros docs solo enlazan al ID.
4. **Nunca cierres una tarea sin actualizar el contador de tests** (`N/N`) en `05` y en `tests-and-engine-improvements.md`.
5. **Commits pequeños:** `P-07: emite SpellFizzledEvent al anular por objetivo ilegal`. Un commit por tarea, con código + test + docs.
6. **Verifica antes de afirmar:** toda línea [VERIF] se confirma con búsqueda de código (`Select-String` o `git grep`) y se reclasifica a [DED] o se descarta.

## 2. Definición de Hecho (DoD)

Una tarea está hecha solo si:
- [ ] El código vive en el módulo correcto (nombres de carta solo en registros; el motor consulta propiedades declarativas).
- [ ] Hay al menos un test que falla sin el cambio y pasa con él (aserciones con `ErrorCode` y eventos, no solo `IsSuccess`).
- [ ] `dotnet test` pasa al 100% y el nuevo total se anota en los docs.
- [ ] La línea del doc correspondiente pasa de `[ ]` a `[x]` con el nombre real de clase/archivo.
- [ ] Cada carta manual lleva un comentario breve con el motivo y el ID de tarea.
- [ ] Ningún archivo de `MtgEngine.Core` supera 250 líneas (límite de `GEMINI.md`).

## 3. Paso 0 — Guardas automáticas de sincronía (hacer primero)

Estas dos tareas evitan que docs y código se desalineen en el futuro.

### P-00a — Auditoría de cartas de mazos vs registros
Test nuevo `DeckCardCoverageAuditTests` en `MtgEngine.Tests`:
1. Leer cada `Data/decks/*.txt` con `DeckTxtParser`.
2. Para cada carta no básica, buscar en `SpellEffectRegistry`, `TriggerRegistry`, `DeckSpecificTriggerRegistry`, `CreatureAbilityRegistry`, `ActivatedAbilityRegistry`, `PlaneswalkerAbilityRegistry`, `HandAbilityRegistry`, `LandTriggerRegistry`, `UtilityLandAbilityRegistry`, keywords declarativas y `Data/cache/card_scripts.json`.
3. Ignorar cartas sin texto relevante (vanilla, solo keywords ya soportadas).
4. Escribir el resultado en `Docs/reference/cobertura-cartas.md` (tabla: mazo · carta · estado `Implementada` / `Solo Forge` / `Sin soporte`).
5. El test falla si aparece una carta nueva en un mazo sin estado, o si el archivo generado difiere del commiteado.

Criterio: la lista de "cartas que faltan" deja de ser manual y se regenera con `dotnet test`.

### P-00b — Auditoría docs ↔ código
Test `DocsConsistencyTests`:
- Extrae de los `.md` todos los nombres entre backticks que parezcan tipos (`XxxRules`, `XxxManager`, `XxxRegistry`, `XxxAction`, `XxxEvent`) y comprueba que existen en `MtgEngine.Core` o `GodotClient`. Si no existe, falla.
- Comprueba que el contador `N/N` de los docs coincide con el número de tests descubiertos (o al menos que no sea mayor).
- Lista tipos públicos nuevos de `Effects/` sin mención en docs como advertencia (no fallo).

## 4. Backlog por prioridad

### Bloque A — Estabilidad del motor [DOC]

| ID | Tarea | Dónde | Criterio de aceptación |
| :-- | :-- | :-- | :-- |
| P-01 | Capturar en un único punto de `GameEngine` las 4 `InvalidOperationException` de `StackResolver` y restaurar el snapshot de undo | `StackResolver`, `GameEngine` | Test que fuerza cada fallo y comprueba que el estado queda idéntico al previo y devuelve `ActionErrorCode` tipado |
| P-02 | Emitir `SpellFizzledEvent` (o similar) cuando un hechizo se anula por objetivo ilegal | `SpellEffectRegistry.TryResolve` | Test: objetivo ilegal al resolver → evento emitido exactamente una vez, carta va al cementerio |
| P-03 | Usar `CardNameNormalizer` en la búsqueda de registros, manteniendo alias de doble cara | Todos los registros | Test con `Malakir Rebirth // Malakir Mire` y variantes de mayúsculas/acentos |
| P-04 | `PutHandAbilityOnStack`: usar `card.CurrentZone` en vez de `Zone.Hand` fijo | `StackResolver` | Test con habilidad de mano; revisar si se añaden otras zonas |
| P-05 | Test: la fuente cambia de zona antes de resolver | `ResolveTopOfStack` | Ambas ramas de `state.GetCard` cubiertas |
| P-06 | Endurecer tests: `ErrorCode` en rechazos, LIFO con `StackItemResolvedEvent`, Commander Tax con 3 y 4 de maná | `MtgEngine.Tests` | Ningún rechazo esperado usa solo `Assert.False(IsSuccess)` |
| P-07 | (Opcional) `Register` que lance al duplicar, para tener guard en runtime | `SpellEffectRegistry`, `ModalSpellRegistry`, `TutorSpellRegistry`, `DeckInteractionSpellRegistry`, `StapleTutorRegistry` | Duplicado lanza excepción clara al arrancar |
| P-08 | (Opcional) Plantillas de datos para rampa, rituales y keywords hasta fin de turno | `Effects/` | Al menos 3 cartas migradas de código manual a plantilla |

### Bloque B — UI de mecánicas ya soportadas por el motor [DOC]

| ID | Tarea | Criterio |
| :-- | :-- | :-- |
| P-10 | UI de opciones de lanzamiento `CastOptionKind` (`Gift`, `Adventure`, `Room`), destinatario de Gift y cara de Adventure/Room | Se puede lanzar *Bramble Familiar // Fetch Quest*, *Spiked Corridor // Torture Pit* y una carta Gift desde Godot sin Modo Árbitro |
| P-11 | UI de selección de criaturas para `Convoke` (`CastSpellAction.ConvokeCreatureIds`) | Se juega *City on Fire* eligiendo criaturas; el coste restante usa `AutoTapSolver` |
| P-12 | Guardar mazos favoritos en el Lobby | Persisten tras reiniciar el cliente |
| P-13 | Estadísticas locales (ganador, comandante, duración) | Archivo local actualizado al terminar partida |

Para cada UI: la lógica vive en el motor/`PlayerViewState`; Godot solo consume vistas y envía acciones. Añade test de la acción en el motor y checklist manual en Godot.

### Bloque C — Contenido de cartas [DOC]

| ID | Tarea | Criterio |
| :-- | :-- | :-- |
| P-20 | Importar los 2–6 mazos restantes con `Tools/ScryfallImporter` | Los `.txt` están en `Data/decks/` y pasan `DeckValidator` + `CommanderLegalityRules` |
| P-21 | Para cada mazo nuevo, correr P-00a y programar las cartas `Sin soporte` por niveles (1→5) | Mazo sin cartas `Sin soporte` en `cobertura-cartas.md` |
| P-22 | Partida real 4P por Tailscale | Registro de bugs en `Docs/reference/bitacora-partidas.md` (fecha, mazos, bug, ID de tarea resultante) |

Orden por mazo nuevo: importar → auditoría → agrupar cartas por mecánica compartida → implementar la mecánica una vez → cartas sueltas → test del mazo (self-play headless 4P).

### Bloque D — Mecánicas posiblemente ausentes [DED]/[VERIF]

Antes de implementar, **verifica**: `git grep -n "<término>" MtgEngine.Core` y registra el resultado en la columna *Verificado*.

| ID | Mecánica | Etiqueta | Verificado | Notas de diseño |
| :-- | :-- | :-- | :-- | :-- |
| P-30 | Capa 1: copia de permanentes (clones, valores copiables) | [DED] | pendiente | Extender `LayerEvaluator`; CR 707 y 613.1a |
| P-31 | Capa 2: cambio de control completo | [DED] | pendiente | Usar `ReturnControlAtEndOfTurnToPlayerId`; efecto continuo con duración; ej. *Zealous Conscripts* |
| P-32 | Capa 3: cambio de texto | [DED] | pendiente | Solo si una carta real lo necesita |
| P-33 | Capa 5: cambio de color | [DED] | pendiente | Afecta identidad de color solo en reglas específicas |
| P-34 | Capa 7d: intercambio fuerza/resistencia | [DED] | pendiente | Añadir tras 7c en `LayerEvaluator` |
| P-35 | Reemplazo del comandante (903.9) a mano/biblioteca inmediato | [DED] | pendiente | Test por cada zona destino |
| P-40 | Partner / Background jugable (2 comandantes) | [VERIF] | pendiente | `CommanderIds` ya admite 2; probar daño de comandante y tax por cada uno |
| P-41 | Monarch, Initiative, Day/Night | [VERIF] | pendiente | Estado de jugador/partida + eventos + vista |
| P-42 | Contadores de experiencia y energía | [VERIF] | pendiente | Extender `PlayerState` y `PlayerViewState` |
| P-43 | Sagas, Battles | [VERIF] | pendiente | Solo si aparecen en los mazos (usa P-00a) |
| P-44 | Fases extra | [VERIF] | pendiente | `TurnMachine`; hay turnos extra, no fases extra |
| P-45 | Mutate, Morph, Foretell, Cascade, Storm | [VERIF] | pendiente | Solo si aparecen en los mazos |

Regla: no implementes una mecánica del Bloque D si P-00a no muestra una carta de los mazos que la necesite. Si no hay carta, deja la fila como `No requerida` y fecha.

## 5. Plantilla de entrada por tarea (copiar al empezar)

```
### P-XX — Título
- Estado: En curso (YYYY-MM-DD)
- Origen: [DOC|DED|VERIF] + enlace al doc
- Archivos tocados: ...
- Tests añadidos: NombreDeTest, ...
- Docs actualizados: 05 / tests-and-engine-improvements / 04 / cobertura-cartas
- Contador de tests: antes N/N → después M/M
- Notas / decisiones:
```

## 6. Rutina de cierre de cada sesión (5 minutos)

1. `dotnet test` y anotar `N/N`.
2. Regenerar `Docs/reference/cobertura-cartas.md` (se hace sola con P-00a).
3. Mover las tareas terminadas a la sección *Hecho* abajo con fecha y commit.
4. Actualizar `Docs/05` y `tests-and-engine-improvements.md` solo con enlaces al ID y el contador.
5. Escribir en *Siguiente paso* qué haces en la próxima sesión.
6. Commit: `docs: sincroniza estado tras P-XX`.

## 7. Registro de avance

### Hecho
| Fecha | ID | Commit | Tests (N/N) |
| :-- | :-- | :-- | :-- |
| — | — | — | 278/278 (línea base) |

### En curso
- P-10/P-11: opciones de lanzamiento y Convoke implementados y cubiertos por pruebas automatizadas en `19e364e`; falta ejecutar y registrar el checklist manual de Godot para cerrarlos.

### Siguiente paso
- Completar el checklist manual de P-10/P-11; después implementar P-00a y P-00b, luego P-02 y P-01.

## 8. Orden recomendado

1. P-00a, P-00b (guardas de sincronía).
2. P-02, P-01, P-03, P-06 (estabilidad y calidad de tests).
3. P-10, P-11 (UI de lo que el motor ya soporta).
4. P-22 (partida real) → alimenta la bitácora y nuevas tareas.
5. P-20, P-21 por mazo nuevo.
6. Bloque D solo según lo que muestre la cobertura.
7. P-12, P-13 y opcionales (P-07, P-08).
