# Aprendizajes de motores similares y mejoras propuestas

## Objetivo

Estudiar motores de Magic: The Gathering de código abierto para incorporar ideas útiles a `MtgEngine.Core`, sin copiar implementaciones. El foco es mejorar la mantenibilidad, observabilidad y testabilidad del motor.

## Referencias útiles

- [Card-Forge/forge](https://github.com/Card-Forge/forge): motor de reglas maduro, extensible y con una gran cantidad de cartas implementadas.
- [Argentum Engine](https://github.com/wingedsheep/argentum-engine): motor moderno orientado a web y a contribuciones comunitarias.
- MTG Arena y MTG Online: clientes oficiales cerrados; son útiles como referencia de experiencia de usuario, no como código fuente.

## Ideas que conviene estudiar

### Cartas como datos

Forge modela muchas capacidades mediante definiciones y scripts de cartas, en vez de codificar cada carta directamente en el motor.

Para Commander, una evolución útil sería:

```text
CardDefinition
  └── AbilityDefinition[]
        └── EffectDefinition[]
              └── EffectHandler
```

Así, `StackResolver` no necesita conocer cartas concretas como `Eldritch Evolution`; solo busca el handler correspondiente y ejecuta el efecto con el estado, el `StackItem` y los eventos.

### Eventos observables

Los eventos deben permitir reconstruir qué ocurrió y validar reglas complejas en pruebas.

Eventos candidatos:

- `SpellResolvedEvent`
- `AbilityResolvedEvent`
- `DamageAssignedEvent`
- `CommanderDamageRecordedEvent`
- `StateBasedActionAppliedEvent`

No es necesario implementarlos todos de inmediato. Priorizar daño y resolución de la pila.

### Separación de responsabilidades

Mantener esta cadena:

```text
PlayerAction -> Validación -> Mutación -> Eventos -> PlayerViewState
```

El cliente Godot solo envía acciones y consume eventos/vistas filtradas. No debe calcular reglas ni modificar vidas, zonas o maná por cuenta propia.

## Mejoras concretas en MtgEngine.Core

### Eliminar cartas hardcodeadas

`StackResolver` detecta `Eldritch Evolution` comparando el nombre de la carta. Esto acopla el motor a una carta concreta.

Reemplazar por metadatos en `CardDefinition` o por entradas en el registro de efectos:

```csharp
public bool ExilesSelfOnResolve { get; init; }
public int? SacrificeManaValueTrigger { get; init; }
```

### Convertir errores en resultados de acción

`StackResolver` lanza `InvalidOperationException` en casos como habilidad no encontrada o maná que no puede descontarse.

Para acciones de jugador, devolver resultados tipados:

```csharp
return ActionExecutionResult.Fail("AbilityNotFound");
return ActionExecutionResult.Fail("ManaPaymentMismatch");
```

Reservar excepciones para errores de programación o invariantes internas.

### Mejorar `PaySpellCost`

Separar validación, cálculo de modificadores, pago y registro de Commander:

```csharp
var cost = ManaCostParser.Parse(card.Definition.ManaCost);
var modifiers = SpellCostCalculator.GetModifiers(state, player, card, sourceZone);

if (!ManaPaymentSolver.TryPay(...))
    return ActionExecutionResult.Fail("InsufficientMana");

player.IncrementCommanderCastCount(card.InstanceId);
```

### Validar zona original en costes adicionales

`PaySpellAdditionalCost` emite `ZoneChangedEvent(id, Zone.Hand, Zone.Graveyard)` sin considerar la zona original de la carta.

Usar la zona real antes de moverla:

```csharp
var sourceZone = costCard.CurrentZone;
state.MoveCardZone(id, Zone.Graveyard);
events.Add(new ZoneChangedEvent(id, sourceZone, Zone.Graveyard));
```

También conviene validar que la carta esté en una zona permitida para el coste alternativo.

### Simplificar detección de First Strike

`AnyCombatCreatureHasFirstOrDoubleStrike` puede recorrer atacantes y bloqueadores directamente, con retorno temprano al encontrar la primera criatura relevante.

Esto mejora legibilidad y evita construir secuencias intermedias innecesarias.

### Cachear costes de maná

Si `ManaCostParser` es determinista y devuelve estructuras inmutables, considerar una caché por `OracleId` para evitar parsear el mismo coste repetidamente.

Esta optimización es opcional y solo conviene si el parsing tiene un coste medible.

## Mejoras en tests

1. Validar `ErrorReason` en toda acción que deba fallar.
2. Usar `DamageDealtEvent` para comprobar daño asignado a bloqueadores y jugadores.
3. Validar el orden de `StackItemResolvedEvent` para comprobar resolución LIFO.
4. Probar límites exactos del Commander Tax: 3 maná debe fallar y 4 debe tener éxito.
5. Evitar mutación directa del estado en pruebas de integración.
6. Reemplazar bucles fijos de pases por condiciones explícitas de fase, prioridad o eventos.

## Prioridad de implementación

1. Reemplazar nombres hardcodeados de cartas por metadatos o handlers.
2. Convertir errores de acciones de jugador en `ActionExecutionResult.Fail`.
3. Añadir eventos de resolución y daño asignado.
4. Reforzar tests de First Strike, Trample, Deathtouch, LIFO y Commander Tax.
5. Evolucionar hacia un modelo declarativo de habilidades y efectos.
