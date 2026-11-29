# 06 — Guía de Reglas Oficiales de MTG para Implementar Cartas

Guía práctica de referencia basada en las **Magic: The Gathering Comprehensive Rules** oficiales descargadas localmente en [`Docs/reference/MagicCompRules.txt`](./reference/MagicCompRules.txt) (*vigencia: 6 de noviembre de 2026*).

> **Uso recomendado al programar cartas:** antes de codificar un hechizo, habilidad activada, trigger o efecto continuo nuevo, consulta la sección correspondiente en `Docs/reference/MagicCompRules.txt` para mantener fidelidad exacta con las reglas oficiales y mapearla al módulo correcto de `MtgEngine.Core`.

---

## 1. Mapa Rápido de Reglas Oficiales vs. `MtgEngine.Core`

| Regla Oficial (CR) | Tema | Dónde se implementa en el motor |
| :--- | :--- | :--- |
| **101** | *Golden Rules* ("can't" gana a "can", carta sobre regla) | `ActionValidator`, `AbilityValidator`, `SpellTargetValidator` |
| **115** | Objetivos legales al lanzar y al resolver (*fizzle* si son ilegales) | `SpellTargetValidator`, `SpellEffectRegistry.TryResolve`, `ActivatedAbilityRegistry.TryResolve` |
| **116 / 117** | Acciones especiales, Timing y Prioridad en sentido horario | `PriorityManager`, `ActionValidator` |
| **120** | Daño (combate, no-combate, *Deathtouch*, *Lifelink*, *Trample*) | `CombatDamageResolver`, `InteractionEffectHandlers` |
| **305** | Tierras: 1 por turno en Main 1 o Main 2 con pila vacía (acción especial) | `ActionValidator.ValidatePlayLand`, `LandEntryRules`, `GameEngine.ExecutePlayLand` |
| **400–408** | Zonas (`Library`, `Hand`, `Battlefield`, `Graveyard`, `Stack`, `Exile`, `Command`) | `GameState.MoveCardZone`, `Zone` |
| **500–514** | Estructura de turno (Untap, Upkeep, Draw, Main1, Combat, Main2, End, Cleanup) | `TurnMachine` |
| **601.2** | Lanzar hechizos (pila, modos, `{X}`, costes adicionales, impuestos y reducciones) | `StackResolver.PutSpellOnStack`, `SpellCostCalculator`, `ManaPaymentSolver` |
| **602 / 605 / 606** | Habilidades activadas, habilidades de maná y habilidades de Lealtad | `ActivatedAbilityRegistry`, `AbilityValidator`, `StackResolver.PutAbilityOnStack` |
| **603** | Habilidades disparadas (*Triggered Abilities*) y cola **APNAP** | `TriggerManager`, `TriggerRegistry`, `TriggerHandlers` |
| **608.2** | Resolución LIFO, revalidación de objetivos y movimiento de zona final | `StackResolver.ResolveTopOfStack` |
| **613 / 616** | Sistema de **Capas (Layers 1–7)** y reemplazos de daño | `LayerEvaluator`, `BattlefieldLayerContext`, `CardCharacteristicEvaluator`, `DamageReplacementCalculator` |
| **704.5** | *State-Based Actions* (vida ≤ 0, veneno ≥ 10, daño letal, lealtad 0, Leyenda, tokens) | `StateBasedActionProcessor` |
| **903** | Reglas específicas de **Commander** (*Color Identity*, Tax +2, daño 21, Regla 903.9) | `DeckValidator`, `PlayerState`, `StateBasedActionProcessor` |

---

## 2. Reglas Críticas al Implementar Cartas Nuevas

### 2.1 Tierras (`CR 305`)
- **CR 305.1–305.3:** Jugar una tierra es una acción especial (no usa la pila, no admite respuestas). Solo puede hacerse durante **Main Phase 1 (`PrecombatMain`)** o **Main Phase 2 (`PostcombatMain`)** del turno propio con la pila vacía.
- **CR 305.2:** Límite base de **1 tierra por turno** compartido entre Main 1 y Main 2 (`PlayerState.LandsPlayedThisTurn`), ampliable por efectos continuos (`Azusa`, `Exploration`, `Dryad`) o resueltos (`Summer Bloom`).
- **CR 305.4:** Efectos que **"ponen"** (*put*) tierras en el campo (ej. *Cultivate*, *Harrow*, *Fetchlands*) **no** consumen el land drop del turno.
- **CR 305.6–305.7:** Ganar un subtipo básico (*Urborg*, *Yavimaya*, *Dryad*) otorga la habilidad de maná intrínseca correspondiente sin borrar las habilidades impresas de la tierra.

### 2.2 Lanzamiento de Hechizos y Costes (`CR 601.2` y `903.8`)
Orden estándar al validar y pagar un hechizo:
1. Verificar ventana de tiempo (`Instant` / `Flash` vs. ventana de Conjuro en `Main1`/`Main2` con pila vacía).
2. Fijar elecciones previas: `{X}` (`CastSpellAction.XValue`), modos (`SelectedModes`) y objetivos (`TargetIds`).
3. Calcular coste total: `ManaCost` base + costes adicionales (*Commander Tax* `+2` por casteo previo desde Command Zone, impuestos como *Defense Grid* o *Grand Arbiter*) − reducciones genéricas (*Blasphemous Act*, *Baral*, *Mindsplice Apparatus*), validando cualquier coste adicional no-maná (`SpellAdditionalCostKind`: descarte de carta o sacrificio de tierra/criatura/artefacto).
4. Pagar con `ManaPaymentSolver.TryPay` y ejecutar `PaySpellAdditionalCost` **antes** de mover el objeto a la pila (`Zone.Stack`), manteniendo el lanzador la prioridad inicial.

### 2.3 Habilidades Activadas, Maná y Planeswalkers (`CR 602`, `605`, `606`)
- **CR 605 (Mana Abilities):** Las habilidades que solo agregan maná (sin objetivo) no usan la pila y resuelven de inmediato (incluye tierras, rocas y sacrificio de *Treasure*).
- **CR 602.2:** En habilidades con pila, los costes (`{T}`, maná, vida, sacrificio, ajuste de lealtad) se pagan **al activar**, antes de pasar prioridad; si el permanente es sacrificado como coste, ya está en el cementerio cuando la habilidad resuelve.
- **CR 606.3 (Planeswalkers):** Las habilidades de lealtad solo se activan a velocidad de conjuro (`Main1`/`Main2`, pila vacía) y máximo **1 vez por turno por permanente**.
- **Equip (`CR 702.6`):** Solo a velocidad de conjuro y únicamente sobre una criatura que controles (`TargetKind.ControlledCreature`).

### 2.4 Triggers en Orden APNAP (`CR 603.3`)
- Los triggers no se ejecutan en mitad de la resolución de otro efecto; se recolectan en `TriggerManager` y se apilan cuando un jugador va a recibir prioridad.
- Se apilan en orden **APNAP**: primero los del Jugador Activo (`ActivePlayer`) y luego los de los demás jugadores en sentido horario. Al ser la pila **LIFO**, los triggers de los rivales se resuelven primero.

### 2.5 Capas / Efectos Continuos (`CR 613`)
Cuando se implementen efectos continuos más complejos en **Fase 4** (*Bello*, *Anthems*, cambios de control, copia):
1. **Capa 1:** Valores copiables (*Vesuva*, clones).
2. **Capa 2:** Cambios de control (*Zealous Conscripts*).
3. **Capa 3:** Cambios de texto.
4. **Capa 4:** Cambios de tipo/subtipo (*Urborg*, *Yavimaya*, *Bello* animando artefactos/encantamientos).
5. **Capa 5:** Cambios de color.
6. **Capa 6:** Concesión/remoción de habilidades (*Swiftfoot Boots*, *Take Up the Shield*).
7. **Capa 7:** Modificadores de Fuerza/Resistencia (`7a` definidores → `7b` fijadores de valor como *4/4* → `7c` contadores y `+X/+Y` → `7d` intercambio F/R).

### 2.6 State-Based Actions (`CR 704.5`) y Commander (`CR 903`)
- Comprobar siempre después de resolver cualquier elemento de pila o daño de combate antes de otorgar prioridad:
  - `704.5a`: Vida `<= 0` → pierde.
  - `704.5c`: Veneno `>= 10` → pierde.
  - `903.10a`: `21+` de daño de combate de un mismo comandante → pierde.
  - `704.5f–h`: Resistencia `<= 0`, daño marcado `>=` resistencia o daño de *Deathtouch* → al cementerio.
  - `704.5i`: Planeswalker con lealtad `0` → al cementerio.
  - `704.5j`: Regla de Leyenda por controlador y nombre.
  - `704.5d`: Tokens fuera de `Battlefield` dejan de existir.
  - `903.9`: Reemplazo de comandante al ir a `Graveyard`, `Exile`, `Hand` o `Library`.

---

## 3. Cómo Consultar Rápido `MagicCompRules.txt`

Para buscar cualquier regla o keyword puntual desde terminal en el repositorio:

```powershell
Select-String -Path Docs\reference\MagicCompRules.txt -Pattern "^(603\.|702\.|704\.5)"
```

Para actualizar el archivo en el futuro cuando salga una nueva edición de reglas:
1. Revisar el enlace `.txt` publicado en `https://magic.wizards.com/en/rules`.
2. Reemplazar `Docs/reference/MagicCompRules.txt` y actualizar la fecha de vigencia en este documento.
