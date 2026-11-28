# GEMINI.md — Reglas y Estándares de Desarrollo del Proyecto
# Commander 4P (MtgEngine + Godot 4 .NET)

Este archivo establece las directrices obligatorias de arquitectura, calidad de código, límites estructurales, prevención de código espagueti y protocolos de refactorización para el motor de reglas (`MtgEngine.Core`), pruebas (`MtgEngine.Tests`), herramientas (`Tools/`) y cliente (`GodotClient/`). Antigravity y Gemini aplican estas directivas en todo el repositorio.

---

## 1. Principios Fundamentales (Clean Code & Arquitectura)

1. **Responsabilidad Única (SRP):** Cada clase, módulo, escena o método debe resolver un único propósito bien delimitado.
2. **KISS & DRY:** Priorizar soluciones legibles y mantenibles sobre sobre-ingeniería prematura. Evitar duplicar lógica de reglas o de UI entre módulos.
3. **Boy Scout Rule:** Deja el código más limpio de lo que lo encontraste. Si detectas clases/métodos gigantes, nombres confusos o acoplamiento indebido al tocar un archivo, refactorízalo sin romper su contrato.
4. **Determinismo, Idempotencia y Resiliencia:**
   - El motor de reglas debe ser determinista ante la misma secuencia de `PlayerAction` y estado inicial.
   - Las operaciones de red (`ENetMultiplayerPeer`) y sincronización de estado (`PlayerViewState`) deben tolerar reintentos, latencia y reconexiones sin corromper la partida ni duplicar efectos.

---

## 2. Límites Estructurales y Reglas Anti-Monolito

Para evitar "archivos monstruo" o *God Objects*, se establecen los siguientes límites máximos:

### 2.1. Límites por Archivo y Clase
* **Motor y Herramientas (`MtgEngine.Core`, `Tools/`):** Máximo **250 líneas** por archivo `.cs`. Si supera ese límite, subdividir por subdominio en carpetas temáticas (ej. `TurnMachine/`, `Combat/`, `Stack/`, `Cards/`).
* **Scripts de UI / Escenas (`GodotClient/`):** Máximo **150 líneas** por script C# de componente visual. Las pantallas orquestadoras (ej. mesa principal o lobby) pueden llegar hasta **200 líneas** únicamente si solo coordinan subnodos/subescenas.
* **Servicios de Cliente / Red / Audio (`GodotClient/`):** Máximo **120–150 líneas** por clase. Si un script mezcla red ENet, audio y presentación visual, debe dividirse en clases dedicadas.
* **Un tipo principal por archivo:** Cada clase, `record` o `enum` público relevante vive en su propio archivo `.cs` con el mismo nombre (salvo `record`/`enum` pequeños estrechamente acoplados al mismo subdominio).

### 2.2. Límites por Método
* **Largo Máximo:** Ningún método debe superar las **30–40 líneas** de código ejecutable. Si supera ese límite, extraer bloques lógicos a métodos privados con nombre que revele intención.
* **Métodos por Clase:** Máximo **5 a 7 métodos públicos/principales** por clase. Si acumula más, viola el SRP y debe segregarse.

### 2.3. Prohibición de Archivos "Bolsa de Gatos"
* **Prohibidos `Utils.cs`, `Helpers.cs` o `Common.cs` genéricos:** Toda utilidad debe vivir en un módulo de dominio con nombre explícito (ej. `ManaCostParser.cs`, `DeckTxtParser.cs`, `CommanderDamageTracker.cs`).
* **Segregación de Modelos y Eventos:** Evitar un único archivo gigante `Models.cs`, `Actions.cs` o `Events.cs`. Agrupar por subdominio cuando superen las 200 líneas (`Actions/`, `Events/`, `State/`).

---

## 3. Reglas Anti-Código Espagueti y Separación de Capas

1. **Guard Clauses y Retorno Temprano (*Early Return*):**
   * Prohibida la "pirámide de la perdición" (anidamientos profundos de `if / else`).
   * Validar precondiciones, permisos de prioridad y errores al inicio del método y retornar de inmediato.
   * **Máximo 2 niveles de indentación** dentro de cualquier método.
2. **Cero Efectos Secundarios Ocultos (CQS):**
   * Un método de consulta o validación (ej. `CanCastSpell()`, `GetEffectiveToughness()`, `BuildPlayerViewState()`) **nunca** debe mutar `GameState` ni emitir eventos.
   * Las mutaciones ocurren únicamente de forma explícita en los manejadores de comandos (`PlayerAction` o overrides de Modo Árbitro).
3. **Dependencias Unidireccionales y Separación Motor vs Cliente:**
   * **`MtgEngine.Core` NO puede importar `Godot.*`** ni depender de UI, cámaras, audio o sockets.
   * **`GodotClient` NO decide reglas de Magic:** no calcula legalidad ni modifica vidas/zonas por cuenta propia; solo envía `PlayerAction` al Host y reacciona a `GameEvent` + `PlayerViewState`.
   * Flujo estricto: `State/Models -> Rules/Services -> GameEngine (Actions -> Events/Views) -> GodotClient (Red/UI)`.
4. **Cero `switch` Gigantes por Carta:**
   * Reemplazar cadenas largas de `if-elif` o `switch` por carta mediante registros/diccionarios de efectos reutilizables o estrategias polimórficas.

---

## 4. Protocolo y Reglas de Refactorización Sistemática

### 4.1. Disparadores Obligatorios de Refactorización (*Code Smells*)
Refactorizar de inmediato si ocurre cualquiera de estas condiciones:
1. Un archivo `.cs` supera las **250 líneas** (motor/tools) o **150–200 líneas** (cliente Godot).
2. Una clase acumula más de **7 métodos principales**.
3. Un método supera las **35–40 líneas** o tiene más de **2 niveles de indentación**.
4. Se detecta el mismo bloque de lógica repetido en **2 o más lugares**.
5. Un nodo de Godot mezcla lógica de red (`ENetMultiplayerPeer`), estado de partida y presentación visual directa.

### 4.2. Técnicas de Refactorización
* **Extract Method / Class:** Aislar bloques complejos en métodos privados o clases de servicio especializadas.
* **Extract Subscene / Component:** Descomponer interfaces extensas de Godot en subescenas reutilizables (`CardView.tscn`, `StackPanel.tscn`, `PlayerHud.tscn`).
* **Replace Conditional with Strategy / Dictionary:** Reemplazar ramificaciones largas de tipos de acción, fases o efectos de cartas por tablas de despacho o interfaces.

### 4.3. Preservación Estricta de Contratos
* Toda refactorización debe mantener intactos los contratos públicos (`PlayerAction`, `GameEvent`, `PlayerViewState`) y no romper ninguna prueba en `MtgEngine.Tests`.

---

## 5. Reglas del Motor de Reglas (`MtgEngine.Core` — C# / .NET 11)

* **Tipado y Nulabilidad:** Mantener `<Nullable>enable</Nullable>` sin suprimir advertencias innecesariamente (`!` solo cuando esté garantizado por invariante).
* **Inmutabilidad donde corresponde:** Modelar `CardDefinition`, `PlayerAction` y `GameEvent` como tipos inmutables (`record` / propiedades `init` / colecciones de solo lectura).
* **Prioridad, APNAP y Pila LIFO:** Toda resolución de hechizos/habilidades, paso de prioridad horario en 4 jugadores y *State-Based Actions* deben ejecutarse de forma centralizada en el motor.
* **Soporte nativo de Undo y Modo Árbitro:** Diseñar `GameState` para permitir serialización/clonación ligera de snapshots (últimas acciones) y correcciones manuales del Host sin corromper invariantes.
* **Proyección de Información Oculta:** El Host nunca expone cartas ocultas de manos rivales ni el orden de bibliotecas en `PlayerViewState`.

---

## 6. Reglas de Pruebas Automatizadas (`MtgEngine.Tests` — xUnit)

* **Stack de Testing:** `xUnit` puro en `MtgEngine.Tests`, rápido y determinista, sin dependencias de Godot ni llamadas HTTP/red reales.
* **Builders en Código (Cero Fixtures JSON Masivos):** Construir estados de prueba y mazos mínimos mediante *builders* o factorías legibles en C#.
* **Cobertura Prioritaria de Reglas Críticas:**
  * Máquina de turnos y fases (incluyendo robo en turno 1 en Commander 4P).
  * Prioridad APNAP entre 4 jugadores, Pila LIFO y atajo de auto-pass (F6).
  * Pago de maná, *Commander Tax* (`+2` por lanzamiento desde Command Zone), *Commander Damage* (derrota a 21) y *Command Zone Replacement*.
  * Combate múltiple hacia distintos oponentes, *First Strike* y *State-Based Actions*.
* **Aislamiento:** Cada test debe crear su propio `GameState` aislado sin estado estático compartido. Todo cambio en reglas debe validarse con `dotnet test MtgCommander.sln`.

---

## 7. Reglas del Cliente Godot (`GodotClient` — Godot 4.7 .NET)

* **Host Autoritativo (`ENetMultiplayerPeer`):** Solo el Host ejecuta `GameEngine`. Los clientes envían `PlayerAction` por RPC y reciben únicamente eventos y su `PlayerViewState` filtrado.
* **Ciclo de Vida y Limpieza:** Desconectar señales de Godot y eventos C# en `_ExitTree()` cuando corresponda para evitar fugas de memoria o invocaciones sobre nodos liberados (`IsInstanceValid`).
* **Etapa 1 (MTGO 2D) -> Etapa 2 (Arena 3D):** La capa visual debe consumir exclusivamente `GameEvent` y `PlayerViewState` para que cambiar la presentación 2D a 3D no requiera tocar `MtgEngine.Core`.
* **Assets y Caché Local:** Leer imágenes de cartas desde `Data/cache/` de forma segura (con fallback visual si falta una imagen) y sin requerir internet durante la partida.
* **Calidad de Audio/Animación:** Evitar reproducir sonidos o animaciones de eventos superpuestos sin control cuando lleguen múltiples `GameEvent` en ráfaga (usar cola o secuenciación en el cliente).

---

## 8. Manejo de Errores, Logging y Seguridad

* **Manejo Granular de Excepciones:**
  * Prohibido `catch (Exception) { }` vacío que silencie errores.
  * Capturar excepciones específicas o devolver resultados tipados de validación en el motor (ej. acción ilegal con motivo claro, sin botar la partida por un clic inválido).
* **Logging Limpio:**
  * En `MtgEngine.Core`, reportar diagnósticos o errores mediante eventos/resultados estructurados (no `Console.WriteLine` dispersos).
  * En `GodotClient`, usar `GD.Print` / `GD.PrintErr` con contexto útil (jugador, acción, fase) solo para diagnóstico relevante, sin saturar cada frame (`_Process`).
* **Credenciales y Datos Pesados:**
  * Ningún token o dato privado en el código fuente.
  * Mantener `Data/cache/` e imágenes descargadas fuera de Git según [.gitignore](.gitignore).

---

## 9. Convenciones de Nombres y Flujo de Git

* **Control Estricto de Commits y Pushes:**
  * **Queda estrictamente prohibido ejecutar `git commit` o `git push` de forma autónoma.**
  * El asistente solo edita, crea, compila y prueba archivos en el área de trabajo local.
  * Solo se ejecutarán comandos de `commit` o `push` cuando el usuario lo ordene de manera explícita.
* **Protocolo de Commits (Skill `hacer-commit`):**
  * Seguir el flujo definido en [`.agents/skills/hacer-commit/SKILL.md`](.agents/skills/hacer-commit/SKILL.md).
  * Prefijo Conventional Commit (`feat:`, `fix:`, `refactor:`, `docs:`, `test:`, `chore:`, `perf:`) en minúsculas e imperativo, con cuerpo en 3 bloques (*Motivo / Contexto*, *Detalle de Cambios*, *Documentación / Contratos Actualizados*).
  * **Doc-Sync obligatorio:** Antes de commitear, verificar si el cambio impacta documentos en `Docs/` (`01-Setup-y-Herramientas.md`, `02-Arquitectura-Motor-y-Cliente.md`, `03-Reglas-Commander-y-Modelo-Datos.md`, `04-Roadmap-y-Milestones.md`, `README.md`) o este `GEMINI.md` y actualizarlos en el mismo commit.
* **Convenciones de Archivos en C# / Godot:**
  * Proyectos, clases, interfaces (`I...`), métodos públicos, propiedades, scripts `.cs` y escenas `.tscn`: `PascalCase` (`TurnMachine.cs`, `LobbyView.tscn`).
  * Variables locales y parámetros: `camelCase`; campos privados: `_camelCase`.
