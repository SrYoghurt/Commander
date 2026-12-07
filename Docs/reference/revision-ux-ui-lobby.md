# Revisión UX/UI — Lobby (Godot)

> Fecha: 2026-12-07 · Rama: `dev-limpia` (commit base `db47c73`).
> Método: lectura de código, sin ejecutar el cliente. Estados: **Confirmado en código** · **Probar en editor**.
> Archivos leídos: `UI/Lobby/LobbyView.cs`, `Main.cs`.
> No leídos: `LobbyPlayerCard.cs`, los `.tscn` del Lobby, `LobbyNetworkService`, `DeckCatalogService`.
> Relacionado: `revision-ux-ui-mesa.md`.

## 1. Hallazgos

| ID | Severidad | Hallazgo | Estado |
| :-- | :-- | :-- | :-- |
| LB-01 | Alta | "Recargar mazos" (`RefreshDecks`) vacía la lista y selecciona siempre el primer mazo (`Select(0)`), aunque el jugador hubiera elegido otro. Si estaba listo, el mazo cambia sin aviso y se reenvía la selección a la red. | Confirmado en código |
| LB-02 | Alta | El botón "Iniciar Partida" se deshabilita sin decir por qué. Requiere ser anfitrión, mínimo de jugadores, y que todos tengan mazo válido, listo y versión compatible (`UpdateStartButtons`). El texto solo cambia entre "Iniciar Partida (NP)" y "(2-4P)". | Confirmado en código |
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
- **LB-02:** mostrar bajo el botón el motivo de la deshabilitación (p. ej. "Faltan jugadores", "Esperando a J3", "Versión incompatible: J2", "Solo el anfitrión puede iniciar").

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
- [ ] Con 2 jugadores y uno sin Listo, ver el botón Iniciar y si dice por qué está deshabilitado (LB-02)
- [ ] Con un mazo incompleto, ver si se entiende qué falta (LB-03)
- [ ] Invitado: terminar una partida y ver qué pasa con la sala (LB-04)
- [ ] Pulsar Host dos veces o Host estando conectado (LB-05)
- [ ] Escribir una IP inválida y leer el mensaje (LB-06)
- [ ] Cerrar y abrir el cliente: ¿se conserva algo? (LB-07)
- [ ] Unirse con otra versión de catálogo y ver cómo se indica (LB-12)
- [ ] Captura del Lobby con 4 asientos

## 4. Pendiente de revisar

`LobbyPlayerCard`, `LobbyNetworkService` (manejo de desconexión y reconexión) y `DeckCatalogService`.
