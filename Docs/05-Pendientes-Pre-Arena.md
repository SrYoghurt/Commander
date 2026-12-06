# 05 — Pendientes Antes de Iniciar Fase 5 (MTG Arena 3D)

Lista de trabajo pendiente para completar la **Fase 3** y la **Fase 4** antes de pasar a la evolución visual 3D ([`04-Roadmap-y-Milestones.md`](./04-Roadmap-y-Milestones.md)).

---

## Estado Actual del Proyecto (Línea Base)
- **Mazos cargados en `Data/decks/` (6):** `Korvold.txt`, `Kuja.txt`, `chunli.txt`, `lord_windgrace.txt`, `Bello The bard.txt`, `polilla.txt`.
- **Motor y cliente 2D operativos:**
  - Lobby multijugador ENet (soporte para **2, 3 o 4 jugadores**, selector `2P`/`3P`/`4P` en Solo Test, validación de compatibilidad de protocolo + huella de catálogo `CardCatalog.Fingerprint`, avisos de legalidad Commander via `CommanderLegalityRules` y lanzador de **Debug Rigs** deterministas) + validación de mazos con normalización tolerante (`CardNameNormalizer`), descarga por URL Archidekt/Moxfield (`OnlineDeckFetcher`), arte oficial de tokens vía Scryfall `all_parts` y caché Scryfall.
  - Mesa 2D enriquecida con Modo Árbitro, Undo global del Host, **Undo de maná por jugador** (`UndoManaAction` / tecla `Z`), barra compacta de **fase única con popup de paradas automáticas** y **botón único de Prioridad / Terminar Turno / F6**, **Conceder / Reiniciar / Salir**, **Mulligan Commander** (1.º gratis + London Mulligan), **píldoras de maná por color MTG** (`ManaPoolBar` + `ManaVisualPalette`), **Pila LIFO visual con miniatura de carta y habilidad** (`StackPanel` + `StackItemViewBuilder`), **registro de eventos compacto y minimizable** (`MatchLogPanel`), **Mana Font** vectorial en el inspector (`ManaSymbolFormatter`), shaders `PlayableGlow` / `CommanderFoil` / `CardDissolve`, servicio de audio `GameAudioCuePlayer`, **limitador de ráfagas de eventos** (`GameEventBurstLimiter`) y **cementerios accesibles en todo momento** (`ZoneBrowserDialog`).
  - Selector interactivo de **color de maná**, **auto-tapper puro en motor** (`AutoTapSolver` proyectado en `CardView` e inspector), **modos de hechizos (`SelectedModes`)**, **valores `{X}` (`XValue`, con soporte para acotar por objetivos legales)**, **costes adicionales** (descarte/sacrificio pagados antes de entrar a la pila), habilidades activadas (con prompt de opciones al hacer clic en permanentes, *Filter Lands* y desde mano como *Cycling*/*Typecycling*/*Channel*) y **objetivos** (`ActionPromptBar`).
  - **100 % de los buscadores de biblioteca con prompt de objetivos válidos** (`LibrarySearchManager` + `LibrarySearchDialog`, incluyendo *Scheming Symmetry*, *Binding the Old Gods*, *Horizon Explorer* → *Lander*, *Opposition Agent*, *Through the Forest Gate*, *Weatherlight*, las 10 fetchlands clásicas, *Typecycling* genérico y `StapleTutorRegistry`) y **elecciones interactivas de cartas por zona pública** (`CardChoiceManager` + `CardChoiceContinuations` + `ResolveCardChoiceAction` reutilizando `LibrarySearchDialog` para cementerio, mano, exilio y campo de batalla), además de **traductor e intérprete declarativo de scripts de Forge** (`Tools/ForgeScriptImporter` + `MtgEngine.Core/Scripting/` + `ForgeTokenScriptParser`), regla de tierras (`CR 305`), primer robo `CR 103.8a`/`103.8c`, rulings de tierras contextuales, evaluador de capas `CR 613` (`LayerEvaluator`), reemplazos de daño `CR 616.1` (`DamageReplacementCalculator`) y reglas estáticas/reemplazos declarativos (`StaticPermissionRules`: *Abundance*, *Academy Manufactor*, *Augur of Autumn*, *Collective Inferno*, *Crucible of Worlds*, *Dosan the Falling Leaf*, *Fated Firepower*, *Propaganda*, *Rakdos, Lord of Riots*, *Vesuva*, *Jhoira's Familiar*).
- **Tests:** `267/267` pruebas aprobadas en `MtgEngine.Tests` (con códigos tipados `ActionErrorCode`, driver compartido `EngineTestDriver`, aserciones por eventos `DamageDealtEvent`/`StackItemResolvedEvent`, integridad del registro de hechizos `SpellEffectRegistryIntegrityTests`, elecciones de cartas por zona y continuaciones, objetivos interactivos de scripts Forge y copias de *Zethi*, reglas de mazos reales con Devotion/Delirium/reemplazos, Planeswalkers en combate y daño directo, jugar desde el exilio con caducidad, Auras y Vehículos (`Crew`), multi-objetivo y costes alternativos unificados, **Top 4 de mecánicas**: **Emblemas** de 4 Planeswalkers, **Convoke** + *Connive*, **Station** para los 6 Spacecraft/Planet + *Discover 5* y **Gift** para las 7 cartas con Gift, modificadores de daño incluyendo *Tomik, Izzet Sparkmage*, *Rakdos Charm* modo 3, autodaño de tierras, *Fight* vía Forge, *Mightform Harmonizer*, *Unnatural Growth* y `Trample` + `Deathtouch` con múltiples bloqueadores + *City on Fire*, fuzzer *Headless SelfPlay* 4P, auditoría automática de buscadores en `AllSearchersPromptTests`, legalidad Commander y pruebas de scripts Forge).

---

## 1. Cierre de Fase 3 — Primeros 4 Mazos Jugables
Meta: jugar una partida completa de 4 amigos sin depender constantemente del Modo Árbitro.

- [x] **Habilidades activadas en mesa (`ActivateAbilityAction`):**
  - Permitir activar habilidades no-maná desde permanentes en `Battlefield`.
  - Soportar *Fetchlands* (`{T}, Sacrificar`), habilidades con coste de maná/vida y habilidades de *Planeswalkers* (ej. *Lord Windgrace*).
  - Soportar habilidad *Equip* (anexar equipo a criatura controlada usando `AttachedToId`, otorgando keywords como *Hexproof* / *Haste* de *Swiftfoot Boots*).
- [x] **Motor de Triggers (Nivel 4):**
  - Implementar cola de disparadores automáticos en orden **APNAP** sobre la Pila LIFO:
    - `OnEntersBattlefield` (ETB)
    - `OnDies`
    - `OnAttack`
    - `OnSpellCast`
    - `OnUpkeep`
    - `OnLandfall`
  - Cubrir triggers clave de los comandantes actuales (*Korvold*, *Zethi*, *Kuja*, *Valgavoth*, *Lord Windgrace* / staples).
- [x] **Completar cartas Nivel 1–3 de los primeros 4 mazos:**
  - Ampliar `SpellEffectRegistry` para las cartas restantes de `Korvold`, `Kuja`, `chunli` y `lord_windgrace`.
  - Soportar reducción de coste (ej. *Blasphemous Act*, *Baral*, *Grand Arbiter Augustin IV*) y pago opcional de vida al entrar tierras (*Shocklands*).
- [ ] **Prueba real 4P:**
  - Completar al menos **1 partida entera de 4 jugadores** por Tailscale y corregir bugs detectados en mesa.

---

## 2. Fase 4 — Catálogo Completo del Grupo (8 a 12 Mazos)
Meta: soportar todos los mazos habituales del grupo antes de rediseñar la capa visual en 3D.

- [ ] **Completar los 8–12 mazos en `Data/decks/`:**
  - Agregar los 2 a 6 mazos restantes del grupo e importarlos con `Tools/ScryfallImporter`.
- [x] **Tutores interactivos (Selector de Biblioteca):**
  - Acción autoritativa (`ResolveLibrarySearchAction`), `LibrarySearchManager` y diálogo `LibrarySearchDialog` con filtro estricto por tipo/subtipo o mazo completo (ej. *Demonic Tutor*, *Vampiric Tutor*, *Mystical Tutor*, *Enlightened Tutor*, *Eldritch Evolution*, *Whir of Invention*, *Realms Uncharted*, *Scapeshift*, *Cultivate*, Fetchlands).
- [ ] **Hechizos Modales, Valor `{X}` y Costes Alternativos:**
  - [x] Selector de modos en UI y motor usando `CastSpellAction.SelectedModes` y opciones unificadas `CastOptionKind` (*Rakdos Charm*, *Pyroblast*, *Red Elemental Blast*, *Spree* multimodo en *Final Showdown* e *Insatiable Avarice*, *Overload* en *Cyclonic Rift*, *Kicker*/*Multikicker* en *Tear Asunder* y *Zethi*, *Flashback* en *Faithful Mending*, *Spectacle* en *Light Up the Stage*).
  - [x] Selector numérico/rápido de `{X}` en UI usando `CastSpellAction.XValue` y `MaxAffordableX` (*Exsanguinate*, *Torment of Hailfire*, *Gaze of Granite*, *Worldsoul's Rage*, *Pest Infestation*).
  - [ ] Soportar mecánicas restantes de doble cara/zona: *Adventure* y *Prepare* (`// Soul Tether`), más UI dedicada en Godot para seleccionar `CastOptionKind` y ranuras multi-objetivo.
- [ ] **Efectos Continuos / *Layers* Básicos (Nivel 5):**
  - [x] Base de Capas (`LayerEvaluator` + `BattlefieldLayerContext` + `CharacteristicStatEvaluator` en 1 pasada): estadísticas `*/*` en Capa 7a (*Lumra*, *Cultivator Colossus*, *Psychosis Crawler*, tokens de *Wrenn and Seven*), animación de tierras, Vehículos (`Crew N` en `VehicleCrewRules`) y **Station** (`StationRules` para *Exploration Broodship*, *Hearthhull*, *U.S.S. Discovery*, *U.S.S. Prometheus*, *Evendo*, *The Eternity Elevator*) en Capas 4/6, Auras (`AuraRules` con `AttachedToId`, SBA `CR 704.5m` y modificadores en Capas 6/7c), equipos anexados (*Swiftfoot Boots*, *Lightning Greaves*, *Basilisk Collar*), *Anthems* (*Asceticism*, *Garruk's Uprising*, *Berserkers' Onslaught*, *Street Riot*), multiplicadores/modificadores de daño (*City on Fire*, *Gratuitous Violence*, *Solphim*, *Torbran*, *Tomik, Izzet Sparkmage*, *Trance Kuja*, *The Rollercrusher Ride*), duplicadores de poder/estadísticas (*Mightform Harmonizer*, *Unnatural Growth*), **Emblemas** (`EmblemRules` para *Chandra*, *Nissa*, *Ob Nixilis*, *Wrenn and Seven*), **Convoke** (`ConvokeRules` + *Connive*), **Gift** (`GiftRules` + `GiftSpellRegistry` para las 7 cartas con Gift) y animación condicional (*Bello, Bard of the Brambles*).
  - [ ] Efectos continuos restantes de los mazos 5–12 (ej. *Room* / *Torture Pit*, redirección de objetivos en pila) y UI dedicada en Godot para exilio jugable (`ViewerPlayableExile`), `CastOptionKind.Gift` y `ConvokeCreatureIds`.
- [ ] **Calidad de vida previa a 3D:**
  - Guardar mazos favoritos en Lobby.
  - Registrar estadísticas locales básicas de partidas (ganador, comandante y duración).

---

## Criterio para Pasar a Fase 5 (MTG Arena 3D)
Cuando los **8–12 mazos** funcionen de inicio a fin con triggers, habilidades activadas, tutores, `{X}`/modales y capas básicas probadas en partidas reales, se puede construir la mesa 3D en `GodotClient` consumiendo únicamente `GameEvent` y `PlayerViewState` sin tocar `MtgEngine.Core`.
