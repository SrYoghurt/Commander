# Revisión UX/UI — Lobby (Godot)

> Fecha: 2026-12-07 · Rama: `dev-limpia` (commit base `db47c73`).
> Método: lectura de código, pruebas automatizadas focalizadas y carga del proyecto con Godot 4.7.2 en modo headless; falta la revisión visual en editor. Estados: **Confirmado en código** · **Probar en editor**.
> Archivos leídos: `UI/Lobby/LobbyView.cs`, `LobbyView.tscn`, `LobbyPlayerCard.cs`, `LobbyPlayerCard.tscn`, `LobbyNetworkService`, `DeckCatalogService` y pruebas P-27.
> La apariencia final de los mensajes de estado sigue pendiente de validar en el editor.
> Relacionado: `revision-ux-ui-mesa.md`.

## 1. Hallazgos

| ID | Severidad | Hallazgo | Estado |
| :-- | :-- | :-- | :-- |
| LB-01 | Alta | "Recargar mazos" (`RefreshDecks`) vacía la lista y selecciona siempre el primer mazo (`Select(0)`), aunque el jugador hubiera elegido otro. Si estaba listo, el mazo cambia sin aviso y se reenvía la selección a la red. | Confirmado en código |
| LB-02 | Alta | El botón "Iniciar Partida" muestra debajo la causa concreta: crear/unirse a sala, solo anfitrión, mínimo de jugadores, versión incompatible, mazo inválido o jugador que falta estar listo. Los tooltips explican también el bloqueo de Prueba Solo, Probar Rig y Marcar Listo. | Implementado y probado (`LobbyStartRequirementBuilderTests`, P-27); validar presentación en editor |
| LB-03 | Media | La validación del mazo muestra solo conteos ("Faltan defs: N", "Faltan imgs: N", "Avisos EDH: N"). No lista qué cartas faltan ni cuáles son los avisos. | Confirmado en código |
| LB-04 | Media | Al volver de una partida, un jugador que no es anfitrión se desconecta de la sala (`ReturnFromMatch` → `Disconnect()`). Para jugar otra, tiene que reunirse. El anfitrión solo pierde el estado Listo. | Confirmado en código |
| LB-05 | Media | Anfitrión, Unirse y Desconectar no se habilitan o deshabilitan según el estado. `UpdateConnectionButtons` solo gestiona Desconectar y el botón Listo; con sala activa, Host y Unirse siguen pulsables. | Confirmado en código (efecto: probar) |
| LB-06 | Media | La IP solo se recorta (`Trim`); no se valida formato ni se muestra error específico. Los errores de conexión llegan como texto en la barra de estado. | Confirmado en código |
| LB-07 | Media | Nombre, IP, puerto y mazo elegido no se guardan en este archivo. Cada vez que se abre el cliente hay que reescribirlos. | Confirmado en este archivo (otros servicios no revisados) |
| LB-08 | Baja | Cada letra escrita en el nombre envía la selección por la red (`TextChanged` → `SendDeckSelection`) y no se valida nombre vacío. | Confirmado en código |
| LB-09 | Baja | "Prueba solo" y "Lanzar rig" (herramientas de depuración) comparten la barra lateral con los controles de partida real. | Confirmado en código |
| LB-10 | Baja | Los botones de conexión están activos antes de terminar `LoadCatalogAsync`. El mensaje "Catálogo cargado" aparece al final. | Confirmado en código (efecto: probar) |
| LB-11 | Baja | Los mazos se listan por nombre de archivo (`.txt`). No se ven comandante ni estado de validez antes de elegir. | Confirmado en código |
| LB-12 | Info | Un jugador con versión incompatible impide iniciar (`IsVersionCompatible`). No se vio si `LobbyPlayerCard` lo indica. | Probar en editor |

## 2. Cambios sugeridos

### Prioridad 1

- **LB-01:** recordar el mazo seleccionado antes de recargar y volver a seleccionarlo si sigue existiendo; si desaparece, avisar en la barra de estado.
- **LB-02 (P-27):** el motivo del botón Iniciar y los tooltips de los botones bloqueados ya están implementados; revisar en editor con estados válidos e inválidos.

### Prioridad 2

- **LB-03:** añadir un botón o sección con la lista de cartas sin definición o sin imagen y los avisos EDH.
- **LB-04:** permitir que los invitados permanezcan en la sala al terminar la partida, o avisar claramente antes de salir.
- **LB-05:** deshabilitar Host y Unirse mientras haya sesión activa y bloquear los campos de red.
- **LB-06:** validar la IP y el puerto antes de conectar; mostrar un error en la zona de estado.
- **LB-07:** guardar nombre, IP, puerto y último mazo en un archivo de configuración local (conecta con P-12, mazos favoritos).

### Prioridad 3

- **LB-08:** enviar el nombre al terminar de editar (`TextSubmitted` o pérdida de foco) y no permitir nombre vacío.
- **LB-09:** mover las herramientas de depuración a una sección colapsable "Desarrollo".
- **LB-10:** deshabilitar Host y Unirse hasta que cargue el catálogo.
- **LB-11:** mostrar el comandante junto al nombre del mazo; al integrar P-12, mostrar favoritos primero.

## 3. Checklist para el editor

- [ ] Elegir el mazo 3, pulsar Recargar y ver cuál queda (LB-01)
- [ ] Con 2 jugadores y uno sin Listo, comprobar el motivo bajo Iniciar; probar también mazo inválido y versión incompatible (LB-02, P-27)
- [ ] Con un mazo incompleto, ver si se entiende qué falta (LB-03)
- [ ] Invitado: terminar una partida y ver qué pasa con la sala (LB-04)
- [ ] Pulsar Host dos veces o Host estando conectado (LB-05)
- [ ] Escribir una IP inválida y leer el mensaje (LB-06)
- [ ] Cerrar y abrir el cliente: ¿se conserva algo? (LB-07)
- [ ] Unirse con otra versión de catálogo y ver cómo se indica (LB-12)
- [ ] Captura del Lobby con 4 asientos

## 4. Pendiente de revisar

`LobbyPlayerCard`, `LobbyNetworkService` (manejo de desconexión y reconexión) y `DeckCatalogService`.

## 5. Escalabilidad de selección de mazos

La miniatura local del comandante se amplió a `144×201 px` para hacerla más legible en la selección del mazo. El botón «Marcar Listo» tiene una altura de `48 px`, tipografía mayor y estilos de alto contraste para los estados normal, hover, listo y deshabilitado. `LobbyPreviewLayoutTests` protege el tamaño, la proporción de la carta y los estilos declarados; Godot 4.7.2 carga la escena en modo headless, pero falta comprobar visualmente que el panel conserve el espacio de sus demás controles en el editor. La lista de mazos continúa plana: `Data/decks/` no tiene perfiles ni metadatos de propiedad, así que agruparla por jugador requiere definir primero cómo se crean los perfiles y cómo se asignan las listas; no se infiere esa relación del nombre del archivo.
