# 02 — Arquitectura: Motor y Cliente

La regla de diseño más importante de este proyecto es **desacoplar completamente las reglas de Magic de la interfaz visual**. Esto permite empezar con una interfaz 2D funcional tipo *MTG Online* y luego migrar a una mesa 3D tipo *MTG Arena* sin reescribir el motor.

---

## 1. Principio de Separación Estricta

```text
+---------------------------------------------------------------+
|                        GodotClient (UI / Red)                 |
|                                                               |
|  [Escena 2D MTGO]  o  [Tablero 3D Arena]  +  [ENet Multiplayer]|
+---------------------------------------------------------------+
          |                                         ^
          | Envia PlayerAction                      | Emite List<GameEvent>
          v                                         | + PlayerViewState
+---------------------------------------------------------------+
|                     MtgEngine.Core (C# Puro)                  |
|                                                               |
|  GameState | TurnMachine | Priority | Stack | Effects | Undo  |
+---------------------------------------------------------------+
```

### Reglas de dependencia
- **`MtgEngine.Core` NO puede importar `Godot.*`.** No conoce nodos, sprites, posiciones X/Y, cámaras ni audios.
- **`GodotClient` NO decide reglas.** No calcula si un hechizo es legal ni resta vidas por su cuenta; solo envía intenciones (`PlayerAction`) y dibuja lo que el motor le informa mediante eventos (`GameEvent`) y vistas de estado (`PlayerViewState`).

---

## 2. Flujo de Comandos y Eventos

### 2.1 Comandos (`PlayerAction`)
Todo lo que un jugador intenta hacer se modela como un objeto inmutable enviado al motor:
- `TakeMulliganAction(playerId)` y `KeepOpeningHandAction(playerId, bottomCardInstanceIds)`
- `PassPriorityAction(playerId)` y `EndTurnAction(playerId)`
- `UndoManaAction(playerId)` *(revierte la última acción consecutiva de agregar maná del jugador con prioridad)*
- `ToggleAutoPassTurnAction(playerId, enabled)` (atajo tipo F6)
- `PlayLandAction(playerId, cardInstanceId, payLifeToEnterUntapped, playBackFace, copyTargetPermanentId)`
- `TapPermanentForManaAction(playerId, permanentId, manaChoice)`
- `CastSpellAction(playerId, cardInstanceId, targets, modes, xValue, additionalCosts, castOption, kickerCount, convokeCreatureIds, giftRecipientPlayerId)` *(el cliente recoge decisiones de lanzamiento sin decidir su legalidad)*
- `ActivateAbilityAction(playerId, permanentId, abilityIndex, targets, manaChoice, costCardIds)` y `ActivateHandAbilityAction(playerId, cardInstanceId, abilityIndex, targets)`
- `ConcedeAction(playerId)` *(el jugador pierde la partida de inmediato y pasa prioridad/turno si corresponde)*
- `DeclareAttackersAction(playerId, attackerToDefenderMap)`
- `DeclareBlockersAction(playerId, blockerToAttackerMap)`
- `ChooseCommanderZoneReplacementAction(playerId, cardInstanceId, moveToCommandZone)`
- `ResolveLibrarySearchAction(playerId, searchId, selectedCardIds, payLifeForShocklands)` *(resuelve tutores y búsquedas en biblioteca con opciones filtradas)*
- `ResolveCardChoiceAction(playerId, choiceId, selectedCardIds)` *(resuelve elecciones de cartas de una zona pública —cementerio, mano, exilio o campo de batalla—: recuperar a mano/campo, descartar, exiliar, sacrificar, destruir, poner en tope/fondo de biblioteca o seleccionar para continuaciones; si hay que elegir todas las elegibles se aplica de inmediato, sin prompt)*
- `ResolveOptionChoiceAction(playerId, choiceId, selectedOptionIndex)` *(resuelve opciones diferidas del motor, por ejemplo Fabricate)*
- `ResolveTargetChoiceAction(playerId, choiceId, targetId, targetIsPlayer)` *(resuelve elecciones de objetivo —jugador o criatura— en disparadores como Bojuka Bog, Valakut, Omnath o Mayhem Devil, con soporte opcional para efectos "you may")*
- Comandos de Modo Árbitro (`RefereeAdjustLifeAction`, `RefereeAdjustPermanentCounterAction`, `RefereeAdjustPoisonAction`, `RefereeCreateTokenAction`, `RefereeMoveCardZoneAction`)

### 2.2 Resultados y Eventos (`ActionExecutionResult` / `GameEvent`)
Cada comando devuelve un `ActionExecutionResult` tipado (`IsSuccess`, `ErrorCode` de `ActionErrorCode`, `ErrorReason` localizado y `Events`). Cuando es válido produce una secuencia ordenada de eventos atómicos. Ejemplos:
- `MulliganPhaseStartedEvent`, `MulliganTakenEvent(playerId, mulliganCount, isFreeMulligan)` y `OpeningHandKeptEvent(playerId, bottomedCardsCount)`
- `TurnStartedEvent(turnNumber, activePlayerId)`
- `PhaseChangedEvent(phase, step)`
- `PriorityChangedEvent(playerId)`
- `CardDrawnEvent(playerId, cardInstanceId)` *(oculto para otros jugadores)*
- `SpellPutOnStackEvent(stackItemId, cardId, controllerId, targets)` y `AbilityActivatedEvent(stackItemId, sourceInstanceId, playerId, label, targets)`
- `LandPlayedFromExileEvent(playerId, cardInstanceId)` *(permite detectar que una tierra fue jugada desde el exilio para disparadores como Prosper)*
- `ManaExpendedEvent(playerId, previousTotal, newTotal)` *(permite disparar efectos Expend N al cruzar umbrales de maná gastado en hechizos durante el turno, ej. Muerra, Teapot Slinger, Trailtracker Scout, Wandertale Mentor)*
- `StackItemResolvedEvent(stackItemId)`
- `PermanentEnteredBattlefieldEvent(permanentId, cardId, controllerId, tapped)`
- `PermanentTappedEvent(permanentId, isTapped)`
- `DamageDealtEvent(sourceId, targetId, amount, isCombatDamage, isCommanderDamage)`
- `LifeChangedEvent(playerId, oldLife, newLife)`
- `ZoneChangedEvent(cardInstanceId, fromZone, toZone)` *(también describe los movimientos de una elección de cartas resuelta)*
- `ManaUndoneEvent(playerId)`
- `LibrarySearchRequestedEvent(playerId, searchId, sourceName, maxSelect)` y `LibrarySearchResolvedEvent(playerId, searchId, selectedCount)`
- `CardsRevealedEvent(playerId, cardInstanceIds, cardNames)` *(informa al cliente las cartas reveladas por efectos como Loyal Tutor)*
- `PlayerConcededEvent(playerId)`
- `RefereeOverrideAppliedEvent(description)`

### Cómo esto habilita pasar de MTGO a Arena
- **En modo MTGO (Etapa 1):** Al recibir `DamageDealtEvent`, el cliente 2D actualiza la etiqueta de vida de `40` a `37` y agrega una línea en el Log de partida (con limitador de ráfagas `GameEventBurstLimiter` para colapsar movimientos masivos mayores a 6 eventos).
- **En modo Arena (Etapa 2):** Al recibir el **mismo** `DamageDealtEvent`, el cliente 3D dispara un proyectil de partículas desde la carta atacante hacia el retrato del jugador, reproduce un sonido de impacto, sacude la cámara y luego actualiza la vida.
- **Auto-tapper autoritativo (CQS puro):** `AutoTapSolver` calcula en `MtgEngine.Core` qué permanentes enderezados se girarían para pagar el coste efectivo de un hechizo (respetando reducciones de coste, *Commander Tax* y tierras condicionales) y lo proyecta en `CardView` (`CanAffordWithAutoTap` y `AutoTapPreviewIds`) sin duplicar reglas en Godot.
- **Anexos en el tablero 2D:** Godot agrupa Auras y Equipos bajo el permanente indicado por `CardView.AttachedToId`, tanto en el campo local como en los paneles de oponentes; los anexos cuyo objetivo no está visible se conservan como entradas independientes.

---

## 3. Arquitectura de Red (Multijugador Autoritativo)

Para 4 amigos, el modelo ideal es **Host Autoritativo (Cliente-Servidor en una de las PCs)** usando `ENetMultiplayerPeer` de Godot sobre Tailscale:

1. **El Host ejecuta el único `GameEngine` real.** Tiene el estado completo (incluyendo el orden de las 4 bibliotecas y las 4 manos).
2. **Los 3 Clientes son terminales visuales.** Envían su `PlayerAction` por RPC al Host.
3. **Handshake de compatibilidad en Lobby (`MatchProtocolInfo` + `CardCatalog.Fingerprint`):**
   - Cada jugador envía su versión de protocolo y la huella SHA-256 determinista de su catálogo de cartas en `LobbyDeckSelection`.
   - `LobbyRoomState` valida contra el Host antes de permitir marcar *Listo* o iniciar la partida, evitando desincronizaciones por builds o cachés desactualizados.
4. **Proyección de información oculta (`PlayerViewState`):**
   - El Host **nunca** envía el estado completo crudo a todos los clientes.
   - Antes de transmitir, genera una vista filtrada por jugador:
     - Tus cartas en mano → con ID y definición completa.
     - Cartas en mano de los 3 rivales → solo cantidad (o cartas reveladas si aplica un efecto tipo *Telepathy* o *Thoughtseize*).
     - Bibliotecas → solo cantidad de cartas restantes (salvo si se juega con el tope revelado).
     - Decisiones pendientes (`PendingLibrarySearchView`, `PendingCardChoiceView`, `PendingOptionChoiceView` y `PendingTargetChoiceView`) → solo el jugador que decide recibe las opciones; el resto recibe únicamente el nombre de quien está decidiendo (`WaitingForLibrarySearchPlayerName`, `WaitingForCardChoicePlayerName`, `WaitingForOptionChoicePlayerName` y `WaitingForTargetChoicePlayerName`).

---

## 4. Herramientas de Mesa Casera y Pruebas Deterministas (Vital para amigos)

En partidas reales de Commander siempre ocurren errores de clic o interacciones extremas que aún no están programadas. Para no arruinar una partida de 90 minutos y acelerar pruebas:

### 4.1 Sistema de Snapshots (Undo / Deshacer)
- Antes de ejecutar cada `PlayerAction` (o al inicio de cada cambio de prioridad relevante), el Host guarda un snapshot ligero en un historial (ej. los últimos 20 estados).
- Si alguien gira mal una tierra o ataca por error, el Host puede presionar **"Deshacer última acción"** (con acuerdo por voz en Discord) y restaurar el estado para todos.
- Adicionalmente, cualquier jugador con prioridad puede deshacer acciones consecutivas recientes de agregar maná mediante `UndoManaAction` (atajo `Z` en mesa) siempre que no haya ejecutado otra acción posterior.

### 4.2 Modo Árbitro (Overrides del Host)
Un panel oculto bajo un botón de "Mesa / Árbitro" para que el Host pueda corregir manualmente en caso de emergencia:
- Ajustar vida de un jugador (`+1 / -1 / -5`).
- Ajustar contadores (`+1/+1`, veneno, experiencia, *Commander Tax*, daño de comandante).
- Crear un token genérico (ej. `Beast 3/3`, `Treasure`, `Servo 1/1`).
- Mover una carta manualmente entre zonas (ej. Campo → Cementerio).

### 4.3 Escenarios Deterministas (*Debug Rigs*) y *SelfPlay*
- `DebugRigCatalog` expone escenarios prearmados con manos y mesas fijas (`combat-4p`, `stack-response`, `x-and-cost-reduction`, `tutor-shockland`) lanzables directamente desde el Lobby (**Probar Rig**) y verificables en xUnit sin jugar varios turnos al azar.
- `SelfPlayInvariantTests` ejecuta simulaciones 4P deterministas por semilla verificando invariantes de estado y cero fugas de información oculta tras cada acción.

> Tener estas dos válvulas de escape reduce drásticamente el estrés al probar las primeras versiones con tus amigos: si una carta rara tiene un bug, la resuelven manualmente en 5 segundos y siguen jugando.
