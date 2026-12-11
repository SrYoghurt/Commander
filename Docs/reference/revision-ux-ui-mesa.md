# Revisión UX/UI — Mesa de juego (Godot)

> Fecha: 2026-12-07 · Rama: `dev-limpia` (commit base `8d61237`).
> Método inicial: lectura de código y pruebas automatizadas focalizadas; actualización P-27 revisada en código y cargada en Godot headless. La comprobación visual interactiva sigue pendiente:
> **Confirmado en código** (se ve en el fuente) · **Probar en editor** (depende de cómo se ve o se siente).
> Archivos leídos: `Main.cs`, `UI/Table/TableView.cs` y sus escenas relevantes, `ActionPromptBar.cs`, `CardActionPrompt.cs`, `CardTileView.cs`, `CardRowContainer.cs`, `PlayerBattlefieldPanel.cs`, `ZoneBrowserDialog.cs`, `ActionPromptOptionBuilder.cs`, `TableSidebarPanel.cs`, `PhaseStopBar.cs`, `ManaPoolBar.cs`, `Services/TableShortcutHandler.cs` y pruebas P-27.
> No leídos: `StackPanel`, `OpponentBoardPanel`, constructores de prompts (`PendingTargetPromptBuilder`, `PendingOptionPromptBuilder`). La apariencia final sigue pendiente de validar en el editor.

## 1. Hallazgos

| ID | Severidad | Hallazgo | Estado |
| :-- | :-- | :-- | :-- |
| UX-01 | Alta | Conceder, Reiniciar y Salir piden confirmación mediante `ConfirmationDialog` en `TableSidebarPanel`. | Implementado en código; probar presentación en editor |
| UX-02 | Alta | F6 alterna Auto-Pass en `TableShortcutHandler` y se comprueba que funciona sin prioridad y durante una elección. | Implementado y probado (`TableShortcutHandlerTests`, P-27); validar en editor |
| UX-03 | Media | Las opciones ahora usan 13 px, botones de 50 px y área mínima de 54 px (104 px para más de cuatro opciones); el comportamiento visual y scroll necesitan validar en editor. | Implementado en código; probar en editor |
| UX-04 | Media | Las opciones largas se distribuyen en dos líneas; si exceden el límite se conserva el inicio y el final con el texto completo en el tooltip. | Implementado y probado (`PromptOptionTextFormatterTests`, P-27); validar apariencia |
| UX-05 | Media | El botón de prioridad anuncia Espacio, la reserva de maná anuncia Z y el menú indica F6. | Implementado en código; probar tooltips en editor |
| UX-06 | Media | El handler bloquea Espacio ante `PendingOptionChoice` y los demás prompts; F6 no descarta la selección local. | Implementado y probado (`TableShortcutHandlerTests`, P-27); validar flujo en editor |
| UX-07 | Media | `ActionRejected` aparece seis segundos junto al prompt y también permanece en `MatchLogPanel`. | Implementado en código; probar con el registro minimizado |
| UX-08 | Media | Los estados de espera ("Esperando a X...") no tienen indicador de actividad, tiempo ni salida. Si un jugador remoto se desconecta, el resto no tiene cómo saberlo ni qué hacer. | Confirmado en código |
| UX-09 | Baja | Los prompts de objetivo y opción pendientes se muestran sin botón Cancelar (`allowCancel: false`). Es coherente con el motor, pero si no hay opciones válidas el jugador queda sin salida visible. | Probar en editor con un caso sin objetivos legales |
| UX-10 | Baja | Las paradas de fase (`_stops` en `PhaseStopBar`) viven en memoria y se pierden al cerrar el cliente. | Confirmado en código |
| UX-11 | Baja | `OpponentBoardRenderer` oculta paneles de oponente sobrantes en partidas de menos de cuatro jugadores. | Implementado en código; probar en editor |
| UX-12 | Baja | La etiqueta de estado local junta nombre, vida, tierras, biblioteca y cementerio/exilio en una línea. | Probar en editor |
| UX-13 | Info | Los controles de árbitro (vida ±1/−5, crear token) y Deshacer solo existen para el anfitrión (`ViewerPlayerId == 0`). `SyncTargetPlayers` solo recarga la lista si cambia el número de jugadores, no si cambian los nombres. | Confirmado en código |
| UX-14 | Info | El elemento de menú indica "esperando a otro jugador" cuando Pasar prioridad de bots está deshabilitado. | Implementado en código; probar en editor |
| UX-15 | Alta | Los prompts de lanzamiento/habilidades/maná aparecen anclados a la carta, y las cartas jugables desde cementerio/exilio muestran opciones compatibles con permisos disponibles; el maná se elige con símbolos. | Implementado y probado (P-27); revisar colocación/legibilidad en editor. Las habilidades activadas específicas de esas zonas dependen de que el motor las proyecte. |
| UX-16 | Baja | Las zonas propias de criaturas, tierras y permanentes de soporte muestran solo las cartas, sin rótulos; las filas son más planas y los comandantes están centrados. | Implementado y probado (P-27); comprobar proporciones y centrado en editor. |
| UX-17 | Media | El tooltip de las cartas de la mano se muestra en una capa propia por encima de la carta, con texto ajustable y límites laterales; conserva el tooltip nativo en otras zonas. | Implementado y probado (P-27); falta comprobar ubicación, tamaño y legibilidad en editor. |

## 2. Cambios sugeridos

### Prioridad 1

- **UX-01:** abrir un `ConfirmationDialog` (texto claro, botón destructivo diferenciado) antes de Conceder, Reiniciar y Salir. Para Reiniciar, indicar que afecta a todos los jugadores si así es.
- **UX-02 y UX-07 (P-27):** F6 y la banda temporal de rechazos ya están implementados; falta validar el flujo visual en el editor.

### Prioridad 2

- **UX-03, UX-04, UX-05, UX-06 y UX-15 (P-27):** fuente/área de opciones ampliadas, texto formateado en dos líneas con tooltip íntegro, ayuda de atajos, bloqueo de Espacio y prompts locales anclados a cartas ya están en código; revisar legibilidad e interacción en editor.
- **UX-08:** añadir indicador de espera (puntos animados) y, para el anfitrión, una acción visible ante un jugador desconectado.

### Prioridad 3

- **UX-09:** mostrar un mensaje cuando un prompt obligatorio no tiene opciones habilitadas.
- **UX-10:** guardar las paradas en la configuración local del usuario.
- **UX-11, UX-12:** revisar con capturas.

## 3. Checklist para el editor

- [ ] En editor, pulsar F6 con y sin prioridad: ¿alterna Auto-Pass? (UX-02, P-27)
- [ ] Pulsar Conceder, Reiniciar y Salir: ¿hay confirmación visible? (UX-01)
- [ ] Lanzar un hechizo con 5 o más opciones y otra con texto largo: ¿se leen y caben? (UX-03, UX-04, P-27)
- [ ] Minimizar el registro y provocar una acción inválida: ¿se ve la banda y el motivo? (UX-07, P-27)
- [ ] Pulsar Espacio con `PendingOptionChoice`: ¿no pasa prioridad ni pierde el prompt? (UX-06, P-27)
- [ ] Sin maná suficiente, clicar hechizo y habilidad: ¿el prompt aparece sobre la carta y no en la barra inferior? (UX-15, P-27)
- [ ] Pasar el cursor por una carta de la mano: ¿el tooltip aparece encima, cabe en pantalla y se mantiene al mover el cursor sobre él? (UX-17, P-27)
- [ ] Clicar una fuente de maná y cartas jugables del cementerio/exilio: ¿el símbolo y las opciones quedan visibles junto a la carta? (UX-15, P-27)
- [ ] Partida de 2 y 3 jugadores: ¿paneles vacíos? (UX-11)
- [ ] Captura de la mesa en 4P con un prompt abierto (UX-12)
- [ ] Revisar que las filas de criaturas/tierras/soporte queden compactas y los comandantes centrados (UX-16, P-27)

## 4. Pendiente de revisar

`.tscn` de la mesa, `StackPanel`, tarjetas y filas, `OpponentBoardPanel`, constructores de prompts y el Lobby (ver `revision-ux-ui-lobby.md` cuando exista).
