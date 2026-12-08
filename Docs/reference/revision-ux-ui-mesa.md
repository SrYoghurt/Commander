# Revisión UX/UI — Mesa de juego (Godot)

> Fecha: 2026-12-07 · Rama: `dev-limpia` (commit base `8d61237`).
> Método: lectura de código, sin ejecutar el cliente. Cada hallazgo indica su estado:
> **Confirmado en código** (se ve en el fuente) · **Probar en editor** (depende de cómo se ve o se siente).
> Archivos leídos: `Main.cs`, `UI/Table/TableView.cs`, `ActionPromptBar.cs`, `TableSidebarPanel.cs`, `PhaseStopBar.cs`, `Services/TableShortcutHandler.cs`.
> No leídos: `.tscn` (tamaños y márgenes reales), `StackPanel`, `CardTileView`, `CardRowContainer`, `PlayerBattlefieldPanel`, `OpponentBoardPanel`, constructores de prompts (`ActionPromptOptionBuilder`, `PendingTargetPromptBuilder`, `PendingOptionPromptBuilder`).

## 1. Hallazgos

| ID | Severidad | Hallazgo | Estado |
| :-- | :-- | :-- | :-- |
| UX-01 | Alta | Conceder, Reiniciar y Salir no piden confirmación. `TableSidebarPanel` dispara el evento al pulsar el botón; `TableView.OnConcede` envía `ConcedeAction` directo, `OnRestart` llama a `RequestRestartMatch` y `OnExit` llama a `Main.OnExitMatchRequested` → `LeaveMatch()`. No hay diálogo de confirmación en ninguno de los tres archivos. | Confirmado en código |
| UX-02 | Alta | El atajo F6 aparece en el menú ("Auto-Pass turno (F6)") pero `TableShortcutHandler` solo maneja `Z` y `Espacio`. La búsqueda de `Key.F6` en el repo no devolvió resultados (la búsqueda indicó resultados incompletos). | Probar en editor (pulsar F6 en partida) |
| UX-03 | Media | Las opciones del prompt usan fuente de 11 px; el área de opciones mide 28 px de alto (50 px si hay más de 4 opciones). Con muchos modos o costes (Gift, Adventure, Room, Convoke) las opciones pueden quedar recortadas o exigir scroll en un área mínima. | Probar en editor |
| UX-04 | Media | El texto de cada opción se corta a 54 caracteres y el texto completo solo está en el tooltip. Dos opciones que difieren al final se ven iguales. | Confirmado en código (efecto visual: probar) |
| UX-05 | Media | Los atajos `Z` (deshacer maná) y `Espacio` (pasar prioridad) no tienen indicación en la UI. `Z` ejecuta `UndoManaAction` sin ningún texto que lo anuncie. | Confirmado en código |
| UX-06 | Media | `Espacio` pasa prioridad con un solo toque, sin confirmación y sin comprobar `PendingOptionChoice` (el handler bloquea librería, elección de cartas y objetivos, pero no opciones). El motor probablemente lo rechaza, pero el mensaje llega solo al registro. | Confirmado en código (resultado: probar) |
| UX-07 | Media | Las acciones rechazadas (`ActionRejected`) se muestran solo como advertencia en `MatchLogPanel`, que es compacto y minimizable. Si está minimizado, el jugador no ve por qué no pasó nada. | Confirmado en código |
| UX-08 | Media | Los estados de espera ("Esperando a X...") no tienen indicador de actividad, tiempo ni salida. Si un jugador remoto se desconecta, el resto no tiene cómo saberlo ni qué hacer. | Confirmado en código |
| UX-09 | Baja | Los prompts de objetivo y opción pendientes se muestran sin botón Cancelar (`allowCancel: false`). Es coherente con el motor, pero si no hay opciones válidas el jugador queda sin salida visible. | Probar en editor con un caso sin objetivos legales |
| UX-10 | Baja | Las paradas de fase (`_stops` en `PhaseStopBar`) viven en memoria y se pierden al cerrar el cliente. | Confirmado en código |
| UX-11 | Baja | `TableView` crea siempre 3 paneles de oponente (`Range(0, 3)`). En partidas de 2 o 3 jugadores puede haber paneles vacíos. | Probar en editor |
| UX-12 | Baja | La etiqueta de estado local junta nombre, vida, tierras, biblioteca y cementerio/exilio en una línea. | Probar en editor |
| UX-13 | Info | Los controles de árbitro (vida ±1/−5, crear token) y Deshacer solo existen para el anfitrión (`ViewerPlayerId == 0`). `SyncTargetPlayers` solo recarga la lista si cambia el número de jugadores, no si cambian los nombres. | Confirmado en código |
| UX-14 | Info | El botón "Pasar prioridad de bots" se deshabilita cuando tienes prioridad; no queda claro el motivo. | Confirmado en código |

## 2. Cambios sugeridos

### Prioridad 1

- **UX-01:** abrir un `ConfirmationDialog` (texto claro, botón destructivo diferenciado) antes de Conceder, Reiniciar y Salir. Para Reiniciar, indicar que afecta a todos los jugadores si así es.
- **UX-02:** implementar F6 en `TableShortcutHandler` (enviar `ToggleAutoPassTurnAction`) o quitar "(F6)" del texto del menú. Verificar antes en el editor.
- **UX-07:** mostrar los rechazos como mensaje visible cerca del prompt (etiqueta temporal) además del registro.

### Prioridad 2

- **UX-03 y UX-04:** subir la fuente de las opciones a 13–14 px, dar al área de opciones una altura mínima mayor y mostrar el texto completo en dos líneas antes de cortar. Priorizar el final del texto cuando se corte (p. ej. cortar por el medio).
- **UX-05:** añadir una ayuda de atajos (tooltip en el botón de pasar prioridad: "Espacio"; en el pool de maná: "Z deshace").
- **UX-06:** añadir `PendingOptionChoice` a las condiciones de bloqueo del handler.
- **UX-08:** añadir indicador de espera (puntos animados) y, para el anfitrión, una acción visible ante un jugador desconectado.

### Prioridad 3

- **UX-09:** mostrar un mensaje cuando un prompt obligatorio no tiene opciones habilitadas.
- **UX-10:** guardar las paradas en la configuración local del usuario.
- **UX-11, UX-12:** revisar con capturas.

## 3. Checklist para el editor

- [ ] Pulsar F6 en partida: ¿alterna Auto-Pass? (UX-02)
- [ ] Pulsar Conceder, Reiniciar y Salir: ¿hay confirmación? (UX-01)
- [ ] Lanzar un hechizo con 5 o más modos u opciones: ¿se leen y caben? (UX-03, UX-04)
- [ ] Minimizar el registro y provocar una acción inválida: ¿se ve el motivo? (UX-07)
- [ ] Pulsar Espacio con una elección de opción pendiente (UX-06)
- [ ] Partida de 2 y 3 jugadores: ¿paneles vacíos? (UX-11)
- [ ] Captura de la mesa en 4P con un prompt abierto (UX-12)

## 4. Pendiente de revisar

`.tscn` de la mesa, `StackPanel`, tarjetas y filas, `OpponentBoardPanel`, constructores de prompts y el Lobby (ver `revision-ux-ui-lobby.md` cuando exista).
