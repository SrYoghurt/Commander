# 03 — Reglas de Commander y Modelo de Datos

Este documento define las estructuras principales dentro de `MtgEngine.Core` y el orden recomendado para implementar las reglas de Magic sin ahogarse en complejidad innecesaria.

---

## 1. Modelo de Datos Base (`MtgEngine.Core`)

### 1.1 `CardDefinition` (Datos estáticos desde Scryfall)
Representa la carta impresa (inmutable y compartida):
- `OracleId` / `ScryfallId`
- `Name`, `ManaCost` (parseado en colores + genérico), `ManaValue` (CMC)
- `Types` (`Creature`, `Instant`, `Sorcery`, `Artifact`, `Enchantment`, `Planeswalker`, `Land`, `Battle`)
- `Supertypes` (`Legendary`, `Basic`, `Snow`)
- `Subtypes` (`Dragon`, `Elf`, `Equipment`, `Aura`, etc.)
- `BasePower`, `BaseToughness`, `BaseLoyalty`
- `Colors` (colores reales de la carta desde Scryfall, incluyendo cartas con *Devoid*) y `ColorIdentity` (para validación de mazos Commander; no se usa como sustituto del color real)
- `OracleText`, `Keywords` (`Flying`, `Trample`, etc.)
- `ImagePath` (ruta local en `Data/cache/`), `Layout`, `CommanderLegality` (`legal`/`banned`/`not_legal`) y `BackFace` (`CardFaceDefinition?` para cartas de doble cara)

### 1.2 `CardInstance` (Carta viva dentro de una partida)
Cada una de las 400 cartas en la mesa (4 mazos × 100):
- `InstanceId` (GUID o entero único en la partida)
- `Definition` (referencia a `CardDefinition`)
- `OwnerId`, `ControllerId`
- `CurrentZone` (`Library`, `Hand`, `Battlefield`, `Graveyard`, `Exile`, `Stack`, `Command`)
- `IsCommander` (`bool`)
- `IsToken` (`bool`)
- `IsTapped` (`bool`), `HasSummoningSickness` (`bool`)
- `DamageMarked` (`int`)
- `Counters` (`Dictionary<CounterType, int>`)
- `AttachedToId` (para Auras y Equipos), `Attachments` (lista de IDs anexados) y `ReturnControlAtEndOfTurnToPlayerId` (retorno de control temporal al finalizar el turno)

### 1.3 `PlayerState` (Estado de cada uno de los 4 jugadores)
- `PlayerId` (0..3), `Name`
- `Life` (inicia en **40**)
- `Library`, `Hand`, `Graveyard`, `Exile`, `CommandZone` (listas ordenadas de `InstanceId`)
- `CommanderIds` (1 o 2 si tiene *Partner* / *Background*)
- `CommanderCastCount` (`Dictionary<int, int>`) → calcula el **Commander Tax** (`+2` genérico por lanzamiento previo desde Command Zone)
- `CommanderDamageReceived` (`Dictionary<int, int>`) → daño de combate recibido por cada `commanderInstanceId` enemigo (derrota si llega a **21**)
- `ManaPool` (W, U, B, R, G, Colorless)
- `LandsPlayedThisTurn` / `MaxLandsPerTurn` (por defecto 1)
- `AutoPassTurn` (`bool`, para agilizar la mesa de 4)

### 1.4 `GameState`
- `TurnNumber`, `ActivePlayerIndex`, `PriorityPlayerIndex`
- `CurrentPhase`, `CurrentStep`
- `Players[2..4]` (`MinPlayerCount = 2`, `MaxPlayerCount = 4`)
- `Battlefield` (lista de permanentes activos)
- `Stack` (pila LIFO de `StackItem`: hechizos o habilidades en espera de resolverse)
- `ExtraTurnPlayerIds` (cola LIFO de turnos extra concedidos por efectos como `AddTurn`)
- `ConsecutivePasses` (cuando todos los jugadores vivos en orden de prioridad pasan sin agregar nada a la pila, se resuelve el tope o avanza al siguiente paso/fase)

---

## 2. Máquina de Turnos y Prioridad (APNAP)

### 2.1 Secuencia estándar de un turno
1. **Beginning Phase:** `Untap` (sin prioridad; los permanentes se enderezan salvo que un efecto lo impida) → `Upkeep` → `Draw` (en mesas de **3–4 jugadores** según `CR 103.8c`, el jugador inicial **sí roba** en el Turno 1; en partidas de **2 jugadores** según `CR 103.8a`, el jugador inicial **salta el primer robo** en el Turno 1 pasando de `Upkeep` a `Main1`).
2. **Precombat Main Phase (`Main1`)**
3. **Combat Phase:**
   - `BeginningOfCombat`
   - `DeclareAttackers` *(en 4P puedes dividir atacantes entre distintos jugadores o planeswalkers)*
   - `DeclareBlockers`
   - `CombatDamage` *(First Strike si aplica, luego daño normal; registrar Commander Damage si el atacante es comandante)*
   - `EndOfCombat`
4. **Postcombat Main Phase (`Main2`)**
5. **Ending Phase:** `EndStep` → `Cleanup` (descartar a mano máxima de 7, limpiar daño marcado y efectos *"until end of turn"*).

> **Ruling de tierras (Regla 305):** El jugador activo puede jugar **1 tierra por turno** (salvo efectos que otorguen drops adicionales) durante su **Main Phase 1 (`PrecombatMain`)** o su **Main Phase 2 (`PostcombatMain`)** con la pila vacía. El contador `LandsPlayedThisTurn` es compartido entre ambas Main Phases y se reinicia al comenzar el siguiente turno.

### 2.2 Prioridad y Orden APNAP
- Cuando un efecto o jugador pasa prioridad, el turno de respuesta avanza en sentido horario: `ActivePlayer → Jugador+1 → Jugador+2 → Jugador+3`.
- Cuando los **4 jugadores pasan sucesivamente** sin agregar nada a la pila:
  - Si la pila tiene elementos → se resuelve el elemento superior y la prioridad vuelve al `ActivePlayer`.
  - Si la pila está vacía → avanza al siguiente `Step` / `Phase` (vaciando el `ManaPool` al cambiar de paso/fase).
- **Triggers simultáneos (APNAP):** Si varias habilidades se disparan a la vez para distintos jugadores, se apilan primero las del Jugador Activo y luego las de los No Activos en orden de turno (de modo que las de los rivales se resuelven primero).
- El jugador asociado a cada trigger se determina por la habilidad declarativa y se conserva al apilarlo; no siempre coincide con el controlador de su fuente (por ejemplo, un trigger de mantenimiento puede corresponder al controlador de la criatura encantada).

### 2.3 Reglas Específicas de Commander
1. **Mulligan Commander (`MulliganManager`):** Primer mulligan gratis (7 cartas, 0 al fondo); a partir del segundo, **London Mulligan** enviando `MulligansTaken - 1` cartas al fondo de la biblioteca antes de iniciar el Turno 1.
2. **Command Zone Replacement (Regla 903.9):** Si un comandante iría al cementerio o exilio, después de comprobar *State-Based Actions*, su dueño elige si dejarlo ahí o moverlo a la *Command Zone*. Si iría a mano o biblioteca, la decisión es de reemplazo inmediato.
3. **State-Based Actions (SBA) en Commander:**
   - Vida `<= 0` → pierde el juego.
   - `CommanderDamageReceived[cmdId] >= 21` → pierde el juego.
   - `10+` contadores de veneno → pierde el juego.
   - Criatura con resistencia `<= 0` o daño marcado `>=` resistencia (o daño de *Deathtouch*) → va al cementerio.
   - Regla de Leyenda: si un jugador controla 2+ permanentes legendarios con el mismo nombre, elige uno y el resto va al cementerio.
4. **Subtipos continuos de tierras (`CardCharacteristicEvaluator`):** Efectos globales y por controlador (*Urborg, Tomb of Yawgmoth*, *Yavimaya, Cradle of Growth*, *Dryad of the Ilysian Grove*, *Prismatic Omen*) evaluados de forma pura sobre `Battlefield`.

---

## 3. Estrategia de Implementación de Cartas (Por Capas de Complejidad)

No programes cartas sueltas sin estructura. Agrupa efectos reutilizables en scripts o fábricas por comportamiento:

| Nivel | Categoría | Ejemplos típicos |
| :--- | :--- | :--- |
| **Nivel 1** | Tierras y Aceleradores | Tierras básicas, duals que entran giradas, *Command Tower*, *Sol Ring*, *Arcane Signet*, *Cultivate* |
| **Nivel 2** | Criaturas y Keywords | Criaturas con *Flying, Trample, Deathtouch, Lifelink, Vigilance, Haste, Menace, Reach, Ward, Hexproof* |
| **Nivel 3** | Interacción y Robo | *Swords to Plowshares*, *Path to Exile*, *Counterspell*, *Beast Within*, *Harmonize*, *Sign in Blood* |
| **Nivel 4** | Triggers Comunes | `OnEntersBattlefield`, `OnDies`, `OnAttack`, `OnSpellCast`, `OnUpkeep`, `OnLandfall` |
| **Nivel 5** | Efectos Continuos / *Layers* | Anthems (*"+1/+1 a tus criaturas"*), *Auras/Equipos*, cambio de tipos o habilidades |

> **Regla de oro para Layers (Regla 613):** No implementes el sistema completo de 7 capas el día 1. Implementa primero un evaluador de características (`GetEffectivePower`, `GetEffectiveToughness`, `GetEffectiveKeywords`) con modificadores ordenados por prioridad básica, y amplíalo solo cuando una carta real de los 8–12 mazos de tu grupo necesite una interacción específica de capas.

---

## 4. Pipeline de Datos con Scryfall, Forge Scripts y URLs de Mazos

Para trabajar rápido y sin saturar la API ni programar cartas simples a mano:
1. **Importación de mazos (`Tools/ScryfallImporter`):**
   - Lee todos los `.txt` de `Data/decks/` (o importa directamente mazos públicos desde **Archidekt / Moxfield** mediante `--deck-url <url>` con `OnlineDeckFetcher`).
   - Descarga `Oracle Cards` desde `https://scryfall.com/docs/api/bulk-data`, filtra `Data/cache/cards_pool.json` (incluyendo `legalities.commander` y `all_parts`), descarga las imágenes de cartas + arte oficial de **tokens** (`Data/cache/images/tokens/<slug>.jpg`) y opcionalmente `/symbology` (`--fetch-symbology`).
2. **Validación oficial Commander (`CommanderLegalityRules`):**
   - Evalúa comandante legal, parejas *Partner* / *Partner with* / *Choose a Background* / *Friends forever* / *Doctor's companion*, identidad de color, singleton y banlist (Scryfall + banlist JSON estilo MTGJSON).
3. **Scripting declarativo desde Forge (`Tools/ForgeScriptImporter` + `MtgEngine.Core/Scripting/`):**
   - Traduce scripts `.txt` de `Card-Forge/forge` (`SP$`, `SP$ Charm` modales, `AB$` con costes de maná/tap/vida/lealtad/descarte/sacrificio, `T:Mode$` incluyendo `ChangesZone`, `Drawn`, `SpellCast`, `Phase`, `Sacrificed`, `DamageDone`, `LifeLostAll`, `TapsForMana`, fórmulas dinámicas `SVar:X:Count$...` y `tokenscripts/`) a `Data/cache/card_scripts.json`, ejecutados como respaldo no invasivo detrás de los registros manuales en C#.
4. Godot lee exclusivamente desde `Data/cache/` y `GodotClient/Assets/` (incluyendo **Mana Font** y shaders locales), permitiendo jugar incluso **sin conexión a internet** si están en LAN.
