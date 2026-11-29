# Proyecto Commander 4P — Documentación Técnica

Documentación de arquitectura, configuración de entorno y hoja de ruta para desarrollar un juego de **Magic: The Gathering (formato Commander para 4 jugadores)** de uso personal entre amigos, diseñado para iniciar con una interfaz funcional estilo **MTG Online** y evolucionar visualmente hacia **MTG Arena** usando **Godot 4 (.NET / C#)**.

---

## Visión y Alcance

- **Formato:** Commander (EDH), mesas de **4 jugadores** (40 vidas, daño de comandante a 21, zona de comandante e impuesto de comandante).
- **Alcance realista de cartas:** Entre **8 y 12 mazos** del grupo de amigos (~400 a 650 cartas únicas descontando tierras básicas y staples repetidas). No se intenta implementar las +27,000 cartas de MTG, sino construir un motor sólido orientado a las mecánicas que el grupo realmente juega.
- **Estrategia de evolución visual:**
  1. **Etapa 1 (MTG Online):** Motor de reglas autoritativo en C# puro + interfaz 2D clara y rápida para empezar a jugar pronto.
  2. **Etapa 2 (MTG Arena):** Reemplazo/mejora de la capa de presentación en Godot (tablero 3D, iluminación, shaders, partículas y audio) consumiendo exactamente los mismos eventos del motor de reglas.

---

## Stack Tecnológico Principal

| Componente | Tecnología | Rol |
| :--- | :--- | :--- |
| **Motor de Reglas** | C# (.NET 11) | Librería pura (`MtgEngine.Core`) sin dependencias de Godot |
| **Tests de Reglas** | xUnit (`MtgEngine.Tests`) | Verificación rápida de interacciones, pila y combate |
| **Cliente / Gráficos / Red** | Godot Engine 4 (.NET) | UI 2D inicial, tablero 3D futuro, shaders, audio y `ENetMultiplayerPeer` |
| **Datos e Imágenes** | Scryfall Bulk Data / API | Metadata e imágenes locales de los mazos del grupo |
| **Conectividad Online** | Tailscale | Red privada entre los 4 amigos sin abrir puertos ni pagar servidores |
| **Control de Versiones** | Git + GitHub Desktop | Historial de cambios y respaldo del proyecto |

---

## Índice de Documentos

1. **[01 — Setup y Herramientas](./01-Setup-y-Herramientas.md)**  
   Qué descargar, cómo instalar cada herramienta, estructura de carpetas, creación de la solución `.NET` + Godot y configuración de Tailscale y `.gitignore`.
2. **[02 — Arquitectura: Motor y Cliente](./02-Arquitectura-Motor-y-Cliente.md)**  
   Separación estricta entre `MtgEngine.Core` y `GodotClient`, patrón Comandos/Eventos, red autoritativa para evitar filtrar cartas ocultas, sistema Undo y Modo Árbitro.
3. **[03 — Reglas de Commander y Modelo de Datos](./03-Reglas-Commander-y-Modelo-Datos.md)**  
   Estructuras de estado (`GameState`, `PlayerState`, `CardInstance`), máquina de turnos/fases, prioridad APNAP, atajos de velocidad (F6) e implementación incremental de cartas con Scryfall.
4. **[04 — Roadmap y Milestones](./04-Roadmap-y-Milestones.md)**  
   Plan de desarrollo en 5 fases con checklists, criterios de finalización por hito y guía de transición visual de 2D (MTGO) a 3D (MTG Arena).
5. **[05 — Pendientes Pre-Arena](./05-Pendientes-Pre-Arena.md)**  
   Checklist detallado de las funcionalidades pendientes de Fase 3 y Fase 4 antes de iniciar la migración visual 3D (Fase 5).
6. **[06 — Guía de Reglas Oficiales de MTG para Implementar Cartas](./06-Guia-Reglas-MTG-y-Cartas.md)**  
   Mapa práctico entre las *Comprehensive Rules* oficiales ([`MagicCompRules.txt`](./reference/MagicCompRules.txt)) y los módulos de `MtgEngine.Core`.
