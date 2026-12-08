---
sessionId: session-261205-235828-x9h7
---

# Requisitos

### Objetivo
Planificar el avance de reglas y efectos para los nueve mazos de `Data/decks/`, priorizando de mayor a menor el progreso ya existente y aprovechando primero las mecánicas reutilizables.

### Alcance y criterios
- Completar efectos de cartas que ya tienen infraestructura parcial antes de abordar motores con mayor trabajo nuevo.
- Considerar una carta cubierta solo cuando su comportamiento relevante esté implementado y tenga pruebas de resolución; distinguir soporte genérico, implementación específica y verificación extremo a extremo.
- Crear una línea base por cartas únicas y mecánicas a partir de los nueve mazos. No presentar un porcentaje total como cobertura funcional hasta que ese inventario sea comprobable.
- Mantener la compatibilidad con los registries y flujos de elección existentes; incluir UI solo si una decisión requerida no puede completarse con los prompts actuales.
- Fuera de alcance: contenido visual 3D, activos de presentación y mecánicas no presentes en los mazos actuales.

# Diseño Técnico

### Estado y patrones existentes
- Hay nueve listas en `Data/decks/`; `Docs/05-Pendientes-Pre-Arena.md` conserva una línea base antigua de seis y 278 pruebas, por lo que requiere actualizarse al medir el avance.
- `MtgEngine.Core/Effects/NewDeckCommanderRules.cs` ya cubre efectos de Y’shtola y Rootha, Veyran, Ygra, Mazirek, Altar of the Brood, Mirkwood Bats y Disciple of the Vault. `ActivatedAbilityRegistry.cs`, `BattlefieldLayerContext.cs` y `LayerEvaluator.cs` proporcionan la base para sacrificios, Food y tipos efectivos.
- `LandfallAndUpkeepTriggerRegistry.cs` crea actualmente Treasure con Tireless Provisioner, sin ofrecer la elección Food/Treasure. `TriggerManager.cs` debe limitar la duplicación de Veyran a triggers causados por lanzar/copiar instantáneos o conjuros, no a cualquier trigger de tipo `SpellCast`.
- `SpellEffectRegistry.cs`, `TriggerRegistry.cs` y los registros especializados (`StackManipulationSpellRegistry`, `GiftSpellRegistry`, `LandfallAndUpkeepTriggerRegistry`) son el patrón para extender efectos por carta. `CardChoiceManager` y `TargetChoiceManager` resuelven elecciones diferidas del motor.
- `SpellEffectRegistryIntegrityTests.cs` verifica duplicados e integridad de definiciones, pero no contrasta el catálogo de los mazos con efectos ejecutables. `DeckValidator` valida la lista, no la resolución de texto de cartas.

### Orden de prioridad por progreso
1. **Alto — Ygra, paquete Food/sacrificio:** ya existen conversión de criaturas a Food, habilidad de Food, Ward, reemplazos de tokens, outlets y triggers de sacrificio; cerrar elecciones y casos faltantes da el mayor incremento con la base actual.
2. **Alto/medio — resto de sinergias Ygra:** completar las piezas de creación, procesamiento y payoff de Food/tokens (`Hazel of the Rootbloom`, `Greta, Sweettooth Scourge`, `Peregrin Took`, `Camellia, the Seedmiser`, `Savvy Hunter`, `Marionette Master`, `Marionette Apprentice`, entre otras del mazo).
3. **Medio — Y’shtola:** preservar el trigger del comandante ya implementado y cubrir permanentes y hechizos del mazo todavía sin definición específica, reutilizando interacción, robo, elecciones de objetivos y efectos existentes.
4. **Menor progreso relativo — Rootha:** conservar el seguimiento de valor de maná y la base de triggers, corregir Veyran y añadir los motores de copia/valor y hechizos característicos que no tienen reglas específicas.

### Medición y validación
Añadir una matriz o prueba de cobertura reproducible que clasifique cada carta única del catálogo como: efecto específico probado, soporte genérico probado, solo definición/carga de script, o sin soporte identificado. Considerar scripts Forge disponibles por separado de los registros versionados para que la cobertura declarada sea reproducible. Añadir pruebas de comportamiento junto a cada tramo de mecánicas y actualizar el documento de pendientes con los resultados reales.

# Pruebas

### Validación
- Para cada carta añadida o corregida, comprobar el flujo que dispara su habilidad, la elección requerida, la resolución y el estado/eventos resultantes.
- Cubrir las interacciones cruzadas relevantes: creación/sacrificio de tokens, Food otorgado por Ygra, duplicación de triggers de Magecraft, hechizos copiados y hechizos con `{X}` cuando aparezcan en las listas.
- Ejecutar primero pruebas focalizadas del proyecto `MtgEngine.Tests` y después la suite completa del motor; ejecutar pruebas de `GodotClient.Tests` solo si se cambia la integración de prompts.
- Verificar que la matriz distingue cartas sin soporte específico de cartas atendidas por scripts externos y que el total usa cartas únicas, no copias del mazo.

### Casos de regresión prioritarios
- `Tireless Provisioner` permite escoger Food o Treasure y ambas elecciones crean el token correcto.
- `Mirkwood Bats` y los payoffs de sacrificio responden a los eventos exactos de creación/sacrificio de tokens, sin duplicar triggers.
- Veyran solo duplica triggers que correspondan a lanzar o copiar instantáneos/conjuros; otros eventos `SpellCast` no se duplican indebidamente.
- Los efectos de Y’shtola y Rootha no se aplican a hechizos, jugadores o eventos fuera de sus condiciones.

# Delivery Steps

### ✓ Step 1: Establecer línea base y cerrar el núcleo Food/sacrificio de Ygra
El paquete central de Food de Ygra queda medido por cartas únicas y sus decisiones y triggers principales tienen resolución correcta.
- Contrastar `Data/decks/ygra_beatdown.txt` con `NewDeckCommanderRules`, `ActivatedAbilityRegistry`, `LandfallAndUpkeepTriggerRegistry` y los registros de tokens para identificar qué ya está probado y qué falta.
- Añadir cobertura verificable para la elección Food/Treasure de `Tireless Provisioner` y para creación/sacrificio de tokens con `Mirkwood Bats` y payoffs asociados.
- Registrar en una matriz de cobertura los estados: efecto específico probado, soporte genérico probado, script externo solamente o sin soporte identificado.
- Añadir pruebas de resolución a `NewDeckCommanderMechanicsTests.cs` o a los archivos de efectos correspondientes.

### ✓ Step 2: Completar payoffs y motores Food de Ygra
Las sinergias principales de Food y tokens del mazo Ygra tienen efectos específicos probados y conectados al flujo de juego.
- Implementar las habilidades pendientes de `Hazel of the Rootbloom`, `Greta, Sweettooth Scourge`, `Peregrin Took`, `Camellia, the Seedmiser` y `Savvy Hunter` sobre las reglas existentes de tokens, sacrificios y elecciones.
- Añadir los efectos de `Marionette Master`, `Marionette Apprentice`, `Skullclamp` y `Haywire Mite` donde falten, reutilizando triggers, objetivos y costes del motor.
- Probar cadenas representativas de crear Food, convertir tokens con Academy Manufactor, sacrificar y resolver los payoffs, incluyendo condiciones de control y zonas.
- Actualizar la matriz para distinguir las cartas de Ygra cubiertas de las que siguen sin efecto implementado.

### ✓ Step 3: Ampliar la cobertura específica del mazo Y’shtola
Las cartas de interacción y los motores principales de Y’shtola que hoy dependen de reglas genéricas o no tienen efecto quedan implementados y probados.
- Auditar `Data/decks/neko waifu.txt` contra `NewDeckCommanderRules.cs`, `SpellEffectRegistry.cs`, `TriggerRegistry.cs` y los registries de habilidades activadas.
- Priorizar las piezas aún no cubiertas de valor/restricción como `Bolas's Citadel`, `Narset, Parter of Veils`, `Kambal, Consul of Allocation`, `Lotho, Corrupt Shirriff` y `Torrential Gearhulk`.
- Implementar primero habilidades que reutilicen el modelo actual de triggers, robo, pérdida/ganancia de vidas, pila y elecciones; probar respuestas, restricciones y efectos de fin de turno.
- Añadir pruebas focalizadas al registro de efectos que corresponda y reflejar por carta el resultado en la matriz.

### ✓ Step 4: Completar motores de copia y efectos de Rootha
El mazo Rootha cuenta con triggers de copia/valor y hechizos característicos correctamente resueltos, sin duplicaciones indebidas.
- Auditar `Data/decks/rootha_casino mage.txt` contra `NewDeckCommanderRules.cs`, `TriggerManager.cs`, `StackManipulationSpellRegistry.cs` y `SpellEffectRegistry.cs`.
- Corregir el alcance del duplicador de Veyran para duplicar solo triggers causados por lanzar o copiar instantáneos/conjuros.
- Incorporar motores y payoffs pendientes como `Alania, Divergent Storm`, `Arcane Bombardment`, `Double Vision`, `Lutri`, `Brudiclad`, `Storm-Kiln Artist` y `Zaffai`, reutilizando la pila y el sistema de copias existentes.
- Añadir efectos para los hechizos de alto impacto del mazo —por ejemplo `Magma Opus`, `Creative Technique`, `Aminatou's Augury`, `Mnemonic Deluge` y `Surge to Victory`— con pruebas de objetivos, copias, elecciones y zonas.

### ✓ Step 5: Extender la cobertura al catálogo completo y actualizar la hoja de ruta
Los nueve mazos tienen un reporte reproducible de cobertura y la documentación refleja el estado comprobado del motor.
- Extender la matriz de cartas únicas a los otros seis mazos y agrupar brechas por mecánicas reutilizables, priorizando las que desbloqueen varias cartas a la vez.
- Ampliar las pruebas de integridad para detectar cartas de mazo sin categoría de cobertura, sin confundir validación de catálogo con ejecución de efectos.
- Ejecutar pruebas focalizadas y la suite completa de `MtgEngine.Tests`; añadir validación de `GodotClient.Tests` cuando se haya tocado un flujo de elección de UI.
- Actualizar `Docs/05-Pendientes-Pre-Arena.md` y `Docs/04-Roadmap-y-Milestones.md` con los nueve mazos y cifras basadas en cobertura verificada, no en cantidad de copias o cartas listadas.