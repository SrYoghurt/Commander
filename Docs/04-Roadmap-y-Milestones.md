# 04 — Roadmap y Milestones

Hoja de ruta práctica dividida en 5 fases. La meta es tener un **juego usable con tus amigos lo antes posible** (Fase 3) antes de invertir meses en gráficos avanzados (Fase 5).

---

## Fase 1: Datos + Sala Multijugador Vacía (Semanas 1–2)
**Meta:** Tener las cartas de su grupo descargadas localmente y lograr conectar a los 4 amigos en una sala.

- [ ] Instalar `.NET 11 SDK`, `Godot 4 .NET`, IDE, `Git` y `Tailscale`.
- [x] Crear la solución `MtgCommander.sln` y enlazar `MtgEngine.Core`, `MtgEngine.Tests` y `GodotClient`.
- [x] Recopilar los `.txt` de los primeros 4 mazos (1 por amigo).
- [x] Escribir herramienta en `Tools/` para filtrar Scryfall Bulk Data y descargar imágenes locales en `Data/cache/`.
- [x] Crear pantalla de Lobby en Godot con `ENetMultiplayerPeer`:
  - Host inicia partida en puerto configurable (ej. `7777`).
  - 3 amigos se unen por IP de Tailscale.
  - Sincronización de nombres, selección de mazo y confirmación de que las cartas cargan bien.

**Criterio de éxito:** Los 4 amigos abren el ejecutable en sus casas, entran a la sala y ven el comandante elegido por cada jugador.

---

## Fase 2: Motor de Reglas Core en C# Puro (Semanas 3–6)
**Meta:** Que las reglas fundamentales de Commander funcionen y estén cubiertas por tests automáticos, sin abrir aún gráficos complejos.

- [x] Implementar `GameState`, `PlayerState`, `CardInstance` y zonas (incluyendo `CommandZone`).
- [x] Implementar parser de costes de maná y pago desde el `ManaPool`.
- [x] Implementar máquina de Turnos, Fases y Pasos.
- [x] Implementar sistema de Prioridad APNAP y la Pila (`Stack`).
- [x] Implementar Combate completo (múltiples atacantes a distintos jugadores, bloqueos, *First Strike* y registro de *Commander Damage*).
- [x] Implementar *State-Based Actions* y reemplazo de Comandante al cambiar de zona.
- [x] Implementar sistema de Snapshots (Undo) y Log de `GameEvent`.
- [x] Escribir batería de tests unitarios en `MtgEngine.Tests` cubriendo pila, respuestas instantáneas, combate múltiple y muerte a 21 de daño de comandante.

**Criterio de éxito:** `dotnet test` pasa al 100% simulando turnos completos entre 4 jugadores vía código.

---

## Fase 3: Versión "MTG Online" Jugable (Semanas 7–12)
**Meta:** Primera interfaz 2D limpia y primera noche real de Commander entre los 4 amigos.

- [x] Diseñar layout 2D para 4 jugadores en Godot (`Control` nodes):
  - Mano interactiva abajo con hover para ampliar la carta.
  - Campo propio amplio + 3 paneles compactos para oponentes con **botón de inspección/zoom rápido**.
  - Ventana de la Pila, barra de fases clickable (para paradas), panel de *Commander Damage / Tax* y Log lateral.
  - Campo propio ordenado por tipo (`PlayerBattlefieldPanel`: criaturas —con atacantes resaltados—, tierras y permanentes de soporte); Auras y Equipos se muestran bajo el permanente anexado tanto en el campo local como en paneles de oponentes. Incluye animación de giro (`Tween`), imágenes/fallback de tokens y cartas de doble cara (`DFC`/`MDFC`).
  - Botones de **Pasar Prioridad**, **Terminar Turno**, **Auto-Pass (F6)**, barra de **Mulligan Commander** y selector interactivo de **color de maná / objetivos**.
- [x] Conectar `PlayerAction` (Cliente → Host por RPC) y `GameEvent` + `PlayerViewState` (Host → Clientes).
- [x] Implementar panel de **Modo Árbitro** (ajustar vidas, tokens y mover zonas manualmente) + botón **Undo**.
- [x] Programar los **primeros 4 mazos completos** *(base Nivel 1–4 implementada: `ActivateAbilityAction`, `ActivateHandAbilityAction`, `ConcedeAction`, `TriggerManager` APNAP, `SpellEffectRegistry`, costes adicionales previos a la pila, cementerios accesibles en todo momento, modo 2–4 jugadores, *Fetchlands*, *Shocklands*, *Planeswalkers*, *Equip* y triggers de comandantes; pendiente prueba real en mesa)*.

**Criterio de éxito:** Completan al menos 1 partida real de 4 jugadores de principio a fin hablando por Discord.

---

## Fase 4: Catálogo Completo del Grupo — 8 a 12 Mazos (Semanas 13–20)
**Meta:** Que cada amigo pueda elegir cualquiera de sus 2–3 mazos frecuentes.

- [ ] Auditar e incorporar las cartas únicas de los doce mazos actuales (reutilizando habilidades/efectos ya construidos): la línea base reproducible de nueve mazos tiene 671 nombres distintos y 793 entradas únicas sumadas por lista (177/15/257/222 por categoría). Bello (85: `18/2/33/32`), Ygra (86: `47/15/11/13`), Aminatou (97: `39/22/4/32`), Multiverse Reforged (100: `49/24/6/21`) y Prosper (88: `86/2/0/0`) están clasificados. Los lotes P-21 incluyen `Prosperous Innkeeper`, `Warstorm Surge`, `Farewell`, `Vandalblast`, `Toxic Deluge`, el lote Ygra, 44 cartas staples/payoffs multi-mazo y los 19 planeswalkers de Multiverse Reforged (incluido `Karn, the Great Creator` en Ygra). La auditoría funcional completa de los doce mazos sigue pendiente y las filas de `Docs/DeckCoverageMatrix.md` no implican soporte completo.
- [ ] Agregar soporte para tutores *(completado: `LibrarySearchManager` + `LibrarySearchDialog` con filtro por criterio / mazo completo y rulings de tierras)*, *modal spells* *(1 modo + selector `{X}` completado)* y costes alternativos/adicionales (*Kicker*, *Overload*, *Flashback*, etc. según aparezcan en sus mazos). P-25 cubre ya nueve cartas de los mazos con pago alternativo de maná/vida, exilio, sacrificio, devolución y requisitos de turno/comandante/Swamp; para *Mindbreak Trap* solo está cubierto un objetivo, no los cuatro permitidos. Falta auditar otras formas de pago y las interacciones con costes adicionales.
- [ ] Agregar soporte de efectos continuos complejos conforme aparezcan en sus listas.
- [ ] Guardar mazos favoritos y estadísticas básicas de partidas locales (quién ganó, con qué comandante, duración).

**Criterio de éxito:** Los 8–12 mazos del grupo están operativos sin depender excesivamente del Modo Árbitro.

---

## Fase 5: Evolución Visual a "MTG Arena" (Post-Estabilidad)
**Meta:** Transformar la presentación 2D en una mesa 3D inmersiva sin modificar `MtgEngine.Core`.

### 5.1 Mesa 3D y Cartas Físicas
- [ ] Reemplazar la vista de tablero 2D por un entorno 3D (`Node3D`, `Camera3D` en perspectiva, `DirectionalLight3D` con sombras suaves, tapete con textura PBR).
- [ ] Representar cartas como mallas 3D con marco, dorso y textura frontal dinámica.
- [ ] Mantener la UI de texto/menús (Pila, selector de biblioteca, tooltips detallados) en capa 2D nítida encima del 3D (`CanvasLayer`).

### 5.2 Animaciones y *Game Feel*
- [ ] Curvas suaves con `Tween` al robar cartas, jugar permanentes, girar tierras (`90°`) y declarar ataques.
- [ ] **Auto-tapper inteligente:** Al pasar el mouse sobre una carta en mano, resaltar las tierras que se girarán automáticamente para pagarla (permitiendo girar manualmente si el jugador prefiere otro maná) *(base autoritativa CQS `AutoTapSolver` + `CardView.AutoTapPreviewIds` ya implementada en el motor; pendiente resaltado visual 3D)*.
- [ ] Agrupamiento visual de tierras básicas idénticas y pilas limpias de tokens (`x4`).

### 5.3 Shaders, Partículas y Sonido
- [x] Shader de borde luminoso para cartas jugables con prioridad activa *(base 2D `PlayableGlow.gdshader` conectada a `CanAffordWithAutoTap` en `CardTileView`)*.
- [x] Shader *foil* / holográfico para comandantes *(base 2D `CommanderFoil.gdshader` conectada en `CardTileView`, más `CardDissolve.gdshader` listo para destrucción/exilio)*.
- [ ] `GPUParticles3D` conectados a `GameEvent` (proyectiles de daño, disolución al destruir/exiliar, invocación del comandante).
- [ ] Banco de efectos de sonido cortos (`AudioStreamPlayer`: robar, barajar, girar, golpe de combate, counterspell, cambio de turno) *(servicio `GameAudioCuePlayer` con control de ráfagas ya conectado a `TableView`; pendiente añadir archivos `.wav`/`.ogg` CC0 en `GodotClient/Assets/Audio/`)*.
