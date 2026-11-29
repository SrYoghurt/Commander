# 05 — Pendientes Antes de Iniciar Fase 5 (MTG Arena 3D)

Lista de trabajo pendiente para completar la **Fase 3** y la **Fase 4** antes de pasar a la evolución visual 3D ([`04-Roadmap-y-Milestones.md`](./04-Roadmap-y-Milestones.md)).

---

## Estado Actual del Proyecto (Línea Base)
- **Mazos cargados en `Data/decks/` (6):** `Korvold.txt`, `Kuja.txt`, `chunli.txt`, `lord_windgrace.txt`, `Bello The bard.txt`, `polilla.txt`.
- **Motor y cliente 2D operativos:**
  - Lobby multijugador ENet (soporte para **2, 3 o 4 jugadores** y selector `2P`/`3P`/`4P` en Solo Test) + validación de mazos y caché Scryfall.
  - Mesa 2D con Modo Árbitro, Undo global del Host, **Undo de maná por jugador** (`UndoManaAction` / tecla `Z`), F6 Auto-Pass, **Terminar Turno**, **Conceder / Reiniciar / Salir**, **Mulligan Commander** (1.º gratis + London Mulligan) y **cementerios accesibles en todo momento** (`ZoneBrowserDialog`).
  - Selector interactivo de **color de maná**, **costes adicionales** (descarte/sacrificio pagados antes de entrar a la pila), habilidades activadas (en mesa sin giro y desde mano como *Cycling*/*Channel*) y **objetivos** (`ActionPromptBar`).
  - Registro base de efectos Nivel 1–3 (`SpellEffectRegistry`), regla de tierras (`CR 305`) en Main 1 y Main 2, primer robo `CR 103.8a`/`103.8c`, tierras que entran giradas y evaluación continua de subtipos de tierra (*Urborg*, *Yavimaya*, *Dryad*, *Prismatic Omen*).
- **Tests:** `88/88` pruebas aprobadas en `MtgEngine.Tests`.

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
- [ ] **Tutores interactivos (Selector de Biblioteca):**
  - Acción autoritativa para buscar en biblioteca y UI con filtro de cartas (ej. *Demonic Tutor*, *Vampiric Tutor*, *Mystical Tutor*, *Enlightened Tutor*, *Realms Uncharted*).
- [ ] **Hechizos Modales, Valor `{X}` y Costes Alternativos:**
  - Agregar selector de modos en UI usando `CastSpellAction.SelectedModes` (ej. *Rakdos Charm*, *Final Showdown*).
  - Agregar selector numérico de `{X}` en UI usando `CastSpellAction.XValue` (ej. *Exsanguinate*, *Torment of Hailfire*, *Pest Infestation*, *Worldsoul's Rage*).
  - Soportar mecánicas presentes en los mazos: *Adventure*, *Prepare* (`// Soul Tether`), *Cycling*, *Flashback* y *Overload*.
- [ ] **Efectos Continuos / *Layers* Básicos (Nivel 5):**
  - Aplicar bonificadores y keywords de **Auras y Equipos** cuando `AttachedToId` esté activo (ej. *Lightning Greaves* otorgando *Haste* y *Shroud*).
  - Soportar *Anthems*, multiplicadores de daño (*Gratuitous Violence*, *City on Fire*) y animación condicional en mesa (ej. *Bello, Bard of the Brambles* animando artefactos/encantamientos MV ≥ 4 en tu turno).
- [ ] **Calidad de vida previa a 3D:**
  - Guardar mazos favoritos en Lobby.
  - Registrar estadísticas locales básicas de partidas (ganador, comandante y duración).

---

## Criterio para Pasar a Fase 5 (MTG Arena 3D)
Cuando los **8–12 mazos** funcionen de inicio a fin con triggers, habilidades activadas, tutores, `{X}`/modales y capas básicas probadas en partidas reales, se puede construir la mesa 3D en `GodotClient` consumiendo únicamente `GameEvent` y `PlayerViewState` sin tocar `MtgEngine.Core`.
