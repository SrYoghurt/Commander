# 05 — Pendientes Antes de Iniciar Fase 5 (MTG Arena 3D)

Lista de trabajo pendiente para completar la **Fase 3** y la **Fase 4** antes de pasar a la evolución visual 3D ([`04-Roadmap-y-Milestones.md`](./04-Roadmap-y-Milestones.md)).

---

## Estado Actual del Proyecto (Línea Base)
- **Mazos cargados en `Data/decks/` (12):** `Aminatou_control_B3.txt`, `Bello The bard.txt`, `chunli.txt`, `Korvold.txt`, `Kuja.txt`, `lord_windgrace.txt`, `Multiverse_Reforged.txt`, `neko waifu.txt`, `polilla.txt`, `prosper.txt`, `rootha_casino mage.txt`, `ygra_beatdown.txt`.
- **Motor y cliente 2D operativos:**
  - Lobby multijugador ENet (soporte para **2, 3 o 4 jugadores**, selector `2P`/`3P`/`4P` en Solo Test, validación de compatibilidad de protocolo + huella de catálogo `CardCatalog.Fingerprint`, avisos de legalidad Commander via `CommanderLegalityRules` y lanzador de **Debug Rigs** deterministas) + validación de mazos con normalización tolerante (`CardNameNormalizer`), descarga por URL Archidekt/Moxfield (`OnlineDeckFetcher`), arte oficial de tokens vía Scryfall `all_parts` y caché Scryfall.
  - Mesa 2D enriquecida con Modo Árbitro, Undo global del Host, **Undo de maná por jugador** (`UndoManaAction` / tecla `Z`), barra compacta de **fase única con popup de paradas automáticas** y **botón único de Prioridad / Terminar Turno / F6**, **Conceder / Reiniciar / Salir**, **Mulligan Commander** (1.º gratis + London Mulligan), **píldoras de maná por color MTG** (`ManaPoolBar` + `ManaVisualPalette`), **Pila LIFO visual con miniatura de carta y habilidad** (`StackPanel` + `StackItemViewBuilder`), **registro de eventos compacto y minimizable** (`MatchLogPanel`), **Mana Font** vectorial en el inspector (`ManaSymbolFormatter`), shaders `PlayableGlow` / `CommanderFoil` / `CardDissolve`, servicio de audio `GameAudioCuePlayer`, **limitador de ráfagas de eventos** (`GameEventBurstLimiter`) y **cementerios accesibles en todo momento** (`ZoneBrowserDialog`).
  - Selector interactivo de **color de maná**, **auto-tapper puro en motor** (`AutoTapSolver` proyectado en `CardView` e inspector), **modos de hechizos (`SelectedModes`)**, **valores `{X}` (`XValue`, con soporte para acotar por objetivos legales)**, **costes adicionales** (descarte/sacrificio pagados antes de entrar a la pila), habilidades activadas (con prompt de opciones al hacer clic en permanentes, *Filter Lands* y desde mano como *Cycling*/*Typecycling*/*Channel*) y **objetivos** (`ActionPromptBar`).
  - **100 % de los buscadores de biblioteca con prompt de objetivos válidos** (`LibrarySearchManager` + `LibrarySearchDialog`, incluyendo *Scheming Symmetry*, *Binding the Old Gods*, *Horizon Explorer* → *Lander*, *Opposition Agent*, *Through the Forest Gate*, *Weatherlight*, las 10 fetchlands clásicas, *Typecycling* genérico y `StapleTutorRegistry`) y **elecciones interactivas de cartas por zona pública** (`CardChoiceManager` + `CardChoiceContinuations` + `ResolveCardChoiceAction` reutilizando `LibrarySearchDialog` para cementerio, mano, exilio y campo de batalla), además de **traductor e intérprete declarativo de scripts de Forge** (`Tools/ForgeScriptImporter` + `MtgEngine.Core/Scripting/` + `ForgeTokenScriptParser`), regla de tierras (`CR 305`), primer robo `CR 103.8a`/`103.8c`, rulings de tierras contextuales, evaluador de capas `CR 613` (`LayerEvaluator`), reemplazos de daño `CR 616.1` (`DamageReplacementCalculator`) y reglas estáticas/reemplazos declarativos (`StaticPermissionRules`: *Abundance*, *Academy Manufactor*, *Augur of Autumn*, *Collective Inferno*, *Crucible of Worlds*, *Dosan the Falling Leaf*, *Fated Firepower*, *Propaganda*, *Rakdos, Lord of Riots*, *Vesuva*, *Jhoira's Familiar*).
- **Alcance de la auditoría de búsquedas:** `AllSearchersPromptTests.LocalCardsPoolAudit_EveryLibrarySearchCardShouldBeRegistered` exige que cada texto de búsqueda del `cards_pool.json` local tenga un registro; si la caché local no existe, la auditoría se omite. Esa comprobación confirma registro, no resolución completa de todas las ramas del texto. Se añadieron resoluciones focalizadas para *Archaeomancer's Map*, *Beseech the Mirror* sin *Bargain*, *Demolition Field*, el `+1` de *Liliana of the Dark Realms* y *Nature's Rhythm* con `{X}`; lanzar la carta exiliada por *Bargain*, *Harmonize* y las otras lealtades de Liliana siguen pendientes.
- **Imágenes locales:** `CardsPoolImageIntegrityTests` comprueba todas las rutas de imágenes frontales y posteriores no vacías del catálogo local; la caché actual tiene `834` imágenes frontales, `10` traseras y `38` de tokens. La prueba P-24 valida además definiciones e imágenes de las 100 cartas de `prosper.txt`; las caras sin arte posterior separado reutilizan la imagen frontal y la caché permanece fuera del control de versiones.
- **Tests:** `397/397` pruebas aprobadas en `MtgEngine.Tests`, `23/23` en `GodotClient.Tests` y `16/16` en `GameLauncher.Tests` con `dotnet test MtgCommander.sln`. Incluye 18 pruebas P-24 para 12 cartas de Prosper, nueve pruebas de costes alternativos P-25, dos prompts interactivos en Godot y quince casos P-21 del motor más un filtro de objetivo del cliente; `Necromancy` cubre selección del objetivo en su disparador ETB, reanimación/anexado, lanzamiento con flash y sacrificio al siguiente cleanup si se lanzó fuera de una ventana de conjuro. P-21 añade además pruebas de los dos disparadores de `Prosperous Innkeeper` en Ygra. La auditoría funcional de las demás cartas sigue pendiente.
- **Clasificación de cartas:** `Docs/DeckCoverageMatrix.md` y `YgraDeckCoverageMatrixTests` conservan la clasificación de la línea base de nueve mazos (`671` nombres distintos; `793` entradas únicas sumadas por lista): `120` efectos específicos probados, `15` soportes genéricos, `255` referencias literales sin prueba categorizada y `281` sin soporte identificado. Ygra (86: `28/15/13/30`), Aminatou (97: `34/22/4/37`) y Multiverse Reforged (100: `16/24/6/54`) están clasificados; `prosper.txt` tiene 88 nombres únicos clasificados como `35/12/3/38` (específicos/genéricos/registro sin prueba/sin soporte identificado). Doce evidencias de Prosper corresponden a P-24, dos a P-25 y 21 se respaldan en pruebas previas. **Esto no mide cobertura funcional total ni permite declarar un porcentaje de cartas terminadas.**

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

- [x] **Catálogo dentro de la meta de 8–12 mazos:** hay doce archivos en `Data/decks/`.
- [ ] **Clasificación reproducible del catálogo de doce mazos:** la matriz y `YgraDeckCoverageMatrixTests` conservan la línea base de nueve mazos (`671` nombres distintos; `793` entradas únicas por lista; `120/15/255/281` por categoría), clasifican Ygra (`28/15/13/30`), Aminatou y Multiverse Reforged con prueba por categoría. Para Prosper están clasificadas las 88 cartas (`35/12/3/38`; 12 evidencias específicas son del lote P-24, 2 de P-25 y 21 proceden de pruebas previas). P-21 añade prueba específica de los dos disparadores de `Prosperous Innkeeper` en Ygra. La auditoría habilidad por habilidad sigue parcial; “Solo definición” o “sin soporte” no acredita resolución ni ausencia funcional, y no se declara porcentaje funcional global.
- [x] **Tutores interactivos (Selector de Biblioteca):**
  - Acción autoritativa (`ResolveLibrarySearchAction`), `LibrarySearchManager` y diálogo `LibrarySearchDialog` con filtro estricto por tipo/subtipo o mazo completo (ej. *Demonic Tutor*, *Vampiric Tutor*, *Mystical Tutor*, *Enlightened Tutor*, *Eldritch Evolution*, *Whir of Invention*, *Realms Uncharted*, *Scapeshift*, *Cultivate*, Fetchlands).
- [ ] **Hechizos Modales, Valor `{X}` y Costes Alternativos:**
  - [x] Selector de modos en UI y motor usando `CastSpellAction.SelectedModes` y opciones unificadas `CastOptionKind` (*Rakdos Charm*, *Pyroblast*, *Red Elemental Blast*, *Spree* multimodo en *Final Showdown* e *Insatiable Avarice*, *Overload* en *Cyclonic Rift*, *Kicker*/*Multikicker* en *Tear Asunder* y *Zethi*, *Flashback* en *Faithful Mending*, *Spectacle* en *Light Up the Stage*).
  - [x] Selector numérico/rápido de `{X}` en UI usando `CastSpellAction.XValue` y `MaxAffordableX` (*Exsanguinate*, *Torment of Hailfire*, *Gaze of Granite*, *Worldsoul's Rage*, *Pest Infestation*).
  - [x] Mecánicas de doble cara/zona en motor: *Adventure* (*Bramble Familiar // Fetch Quest*), *Prepared* (`// Soul Tether` — 3 cartas + token *Heartwood*) y *Room* (*Spiked Corridor // Torture Pit* + tokens *Devil*); las decisiones de lanzamiento en Godot también están integradas abajo.
  - [x] Lote P-25 de costes alternativos: nueve cartas, incluyendo exiliar o sacrificar una carta, pagar vidas, devolver dos Islas, requisitos de comandante/turno/Swamp y condición de hechizos lanzados para *Mindbreak Trap*; selección separada y filtrada en Godot. La carta permite hasta cuatro objetivos y el motor/UI solo cubren uno; otros patrones y combinaciones con costes adicionales siguen pendientes.
- [ ] **Efectos Continuos / *Layers* Básicos (Nivel 5):**
  - [x] Base de Capas (`LayerEvaluator` + `BattlefieldLayerContext` + `CharacteristicStatEvaluator` en 1 pasada): estadísticas `*/*` en Capa 7a (*Lumra*, *Cultivator Colossus*, *Psychosis Crawler*, tokens de *Wrenn and Seven*), animación de tierras, Vehículos (`Crew N` en `VehicleCrewRules`) y **Station** (`StationRules` para *Exploration Broodship*, *Hearthhull*, *U.S.S. Discovery*, *U.S.S. Prometheus*, *Evendo*, *The Eternity Elevator*) en Capas 4/6; *Exploration Broodship* también permite lanzar un permanente propio del cementerio una vez en el turno propio sacrificando una tierra. Auras (`AuraRules` con `AttachedToId`, SBA `CR 704.5m` y modificadores en Capas 6/7c), equipos anexados (*Swiftfoot Boots*, *Lightning Greaves*, *Basilisk Collar*), *Anthems* (*Asceticism*, *Garruk's Uprising*, *Berserkers' Onslaught*, *Street Riot*), multiplicadores/modificadores de daño (*City on Fire*, *Gratuitous Violence*, *Solphim*, *Torbran*, *Tomik, Izzet Sparkmage*, *Torture Pit*, *Trance Kuja*, *The Rollercrusher Ride*), duplicadores de poder/estadísticas (*Mightform Harmonizer*, *Unnatural Growth*), **Emblemas** (`EmblemRules`), **Convoke** (`ConvokeRules` + *Connive*), **Gift** (`GiftRules` + `GiftSpellRegistry`), **Redirección y Copy Spell** (`StackManipulationRules` + `StackManipulationSpellRegistry`), **Prepared/Adventure/Room/Morbid** (`SplitAndSpecialMechanicsRules`) y animación condicional (*Bello, Bard of the Brambles*).
  - [x] UI para jugar cartas autorizadas desde el exilio (`ViewerPlayableExile`).
  - [x] UI para elegir opciones de lanzamiento `CastOptionKind` (`Gift`/`Adventure`/`Room`), destinatario oponente de `Gift` y cara de `Adventure`/`Room`.
  - [x] UI para seleccionar y confirmar las criaturas propias enderezadas que pagarán el coste con `Convoke`.
- [ ] **Calidad de vida previa a 3D:**
  - Guardar mazos favoritos en Lobby.
  - Registrar estadísticas locales básicas de partidas (ganador, comandante y duración).
  - **P-26 — Launcher Windows:** `Tools/GameLauncher` consulta por defecto `releases/latest/download/manifest.json`; `Tools/New-WindowsReleaseManifest.ps1` genera hash y URL del ZIP asociado al tag. La Release pública `v0.1.0` incluye `manifest.json`, el ZIP del juego y `GameLauncher.exe`; los tres assets responden correctamente. Falta validar instalación y actualización desde otro equipo Windows. No se incluye token de GitHub.

---

## Criterio para Pasar a Fase 5 (MTG Arena 3D)
Cuando los **8–12 mazos** funcionen de inicio a fin con triggers, habilidades activadas, tutores, `{X}`/modales y capas básicas probadas en partidas reales, se puede construir la mesa 3D en `GodotClient` consumiendo únicamente `GameEvent` y `PlayerViewState` sin tocar `MtgEngine.Core`.
