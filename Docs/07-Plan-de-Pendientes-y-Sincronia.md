# 07 — Plan de Resolución de Pendientes y Sincronía Docs ↔ Código

> Documento operativo. Verificado contra el código de `master` el 2026-12-07 (commits `19e364e` y `6e67808`).
> Etiquetas de origen: **[DOC]** declarado en docs · **[DED]** deducido · **[VERIF]** por verificar.
> Estados: `Pendiente` · `En curso` · `Hecho` · `Sin verificar` (no se pudo comprobar en código).
> Nota: la rama `perplexity-dev` está detrás de `master`; el estado de este documento describe `master`.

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

## 3. Estado verificado (2026-12-07)

Base de pruebas: `MtgEngine.Tests` 331/331 y `GodotClient.Tests` 20/20.

### Paso 0 — Guardas de sincronía

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-00a | `DeckCardCoverageAuditTests` que genera `Docs/reference/cobertura-cartas.md` | Pendiente (parcial) | Existen `Docs/DeckCoverageMatrix.md` y `YgraDeckCoverageMatrixTests` (671 nombres: 34 probados, 16 genéricos, 330 sin prueba, 291 sin soporte). No audita contra todos los registros. |
| P-00b | `DocsConsistencyTests` (tipos citados en docs existen; contador `N/N`) | Pendiente | `tests-and-engine-improvements.md` lo declara pendiente. |

### Bloque A — Estabilidad del motor

| ID | Tarea | Estado | Evidencia |
| :-- | :-- | :-- | :-- |
| P-01 | Centralizar `InvalidOperationException` de `StackResolver` y restaurar snapshot de undo | Pendiente | `StackResolver` lanza en `PutAbilityOnStack`, `PutHandAbilityOnStack` y pago de maná. |
| P-02 | Evento al anular hechizo por objetivo ilegal | Pendiente | `GameEvent.cs` solo tiene `SpellCounteredEvent`. |
| P-03 | `CardNameNormalizer` en registros | Sin verificar | Declarado pendiente en docs; no se abrieron los registros. |
| P-04 | `PutHandAbilityOnStack` con `card.CurrentZone` | Pendiente | Usa `Zone.Hand` fijo en `ZoneChangedEvent`. |
| P-05 | Test de fuente que cambia de zona antes de resolver | Pendiente | `ResolveTopOfStack` sigue con `state.GetCard` en dos ramas. |
| P-06 | Endurecer tests (`ErrorCode`, LIFO, Commander Tax 3 y 4 de maná) | Sin verificar | Declarado pendiente en docs. |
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
| P-20 | Importar mazos restantes | Hecho | `Data/decks/` tiene 9 mazos (meta 8–12). |
| P-21 | Programar cartas `Sin soporte` por mazo | En curso | 291 sin soporte y 330 sin prueba categorizada según `DeckCoverageMatrix`. |
| P-22 | Partida real 4P por Tailscale | Pendiente | `[ ]` en `Docs/05`. Bitácora en `Docs/reference/bitacora-partidas.md`. |
| P-23 | Ramas de búsqueda pendientes: lanzar carta exiliada por *Bargain*, *Harmonize*, otras lealtades de *Liliana of the Dark Realms* | Pendiente | Declarado en `Docs/05`. |

### Bloque D — Mecánicas posiblemente ausentes

Regla: no implementar si ninguna carta de los 9 mazos la necesita.

| ID | Mecánica | Estado | Verificación |
| :-- | :-- | :-- | :-- |
| P-30 | Capa 1: copia de permanentes | Pendiente | `LayerEvaluator` solo implementa Capas 4, 6 y 7. |
| P-31 | Capa 2: cambio de control completo | Pendiente | Idem. Existe `ReturnControlAtEndOfTurnToPlayerId` en `CardInstance`. |
| P-32 | Capa 3: cambio de texto | Pendiente | No está en `LayerEvaluator`. |
| P-33 | Capa 5: cambio de color | Pendiente | No está en `LayerEvaluator`. |
| P-34 | Capa 7d: intercambio fuerza/resistencia | Pendiente | `EvaluatePowerToughness` solo cubre 7a–7c. |
| P-35 | Reemplazo del comandante (903.9) a mano/biblioteca | Sin verificar | Evento `CommanderReplacementChoiceRequestedEvent` existe; no se probó cada zona destino. |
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
4. Escribir el *Siguiente paso*.
5. Commit: `docs: sincroniza estado tras P-XX`.

## 6. Registro de avance

### Hecho
| Fecha | ID | Commit | Tests (N/N) |
| :-- | :-- | :-- | :-- |
| 2026-12-07 | P-20 | `19e364e` | 331/331 + 20/20 |

### En curso
- P-10 y P-11: falta el checklist manual en Godot.
- P-21: cobertura de cartas de los 9 mazos.

### Siguiente paso
- Cerrar el checklist de P-10/P-11; implementar P-00a y P-00b; luego P-02 y P-01.

## 7. Casillas de `Docs/05` por corregir

- "Hechizos Modales, Valor `{X}` y Costes Alternativos" tiene todos sus subpuntos en `[x]`; revisar y marcar el padre.
- "Efectos Continuos / Layers Básicos (Nivel 5)" tiene todos sus subpuntos en `[x]`; revisar y marcar el padre.
- `Docs/tests-and-engine-improvements.md` dice "Actualizado tras el commit `0fb3d2e`"; actualizar a `6e67808`.

## 8. Orden recomendado

1. Checklist manual de P-10 y P-11.
2. P-00a y P-00b.
3. P-02, P-01, P-03, P-06.
4. P-22 (partida real 4P) y bitácora.
5. P-21 y P-23 según la cobertura.
6. Bloque D solo si P-00a muestra cartas que lo necesiten.
7. P-12, P-13 y opcionales.
