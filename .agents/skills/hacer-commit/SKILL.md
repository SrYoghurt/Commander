---
name: hacer-commit
description: >-
  Audita, redacta y ejecuta commits semánticos con título descriptivo y cuerpo detallado (Conventional Commits), evaluando y sincronizando la documentación del proyecto (Docs/ y GEMINI.md) antes de confirmar el commit, siempre bajo autorización explícita del usuario.
---

# Skill: Flujo de Commits Semánticos y Sincronización de Documentación

Esta skill define el protocolo para crear commits en el repositorio **Commander**. Garantiza un historial de Git claro y mantiene la documentación sincronizada con el código.

---

## Regla Cero: Autorización Explícita Obligatoria

> [!IMPORTANT]
> **Nunca ejecutar `git commit` ni `git push` de manera autónoma.**
> Esta skill solo se ejecuta cuando el usuario lo solicite explícitamente (ej. *"Haz un commit..."*, *"Comitea los cambios..."*).

---

## Protocolo de 4 Pasos para Cada Commit

### Paso 1: Inspección de Cambios
1. Ejecutar `git status` para revisar archivos modificados, agregados o eliminados.
2. Ejecutar `git diff` para revisar el alcance técnico de los cambios.
3. Confirmar que compila y pasan las pruebas (`dotnet test MtgCommander.sln`).

### Paso 2: Auditoría y Sincronización de Documentación (Doc-Sync)
Antes de confirmar el commit, evaluar si los cambios impactan la documentación existente y actualizarla en el mismo commit si corresponde:

| Tipo de Cambio en Código | Documento(s) que DEBE revisarse/actualizarse |
|---|---|
| Setup, dependencias, `.NET`, Godot o `.gitignore` | [`Docs/01-Setup-y-Herramientas.md`](Docs/01-Setup-y-Herramientas.md) |
| Arquitectura, `PlayerAction`, `GameEvent`, `PlayerViewState`, red o Undo/Árbitro | [`Docs/02-Arquitectura-Motor-y-Cliente.md`](Docs/02-Arquitectura-Motor-y-Cliente.md) |
| Modelo de datos, reglas de Commander, turnos o pipeline Scryfall | [`Docs/03-Reglas-Commander-y-Modelo-Datos.md`](Docs/03-Reglas-Commander-y-Modelo-Datos.md) |
| Avance o cierre de hitos / checklists del proyecto | [`Docs/04-Roadmap-y-Milestones.md`](Docs/04-Roadmap-y-Milestones.md) y [`Docs/README.md`](Docs/README.md) |
| Nuevas directrices de código o convenciones | [`GEMINI.md`](GEMINI.md) |

### Paso 3: Estructura Obligatoria del Mensaje de Commit

```text
<tipo>(<scope opcional>): <descripción concisa en imperativo y minúsculas>

Motivo / Contexto:
- Explicar brevemente por qué fue necesario este cambio o qué problema resuelve.

Detalle de Cambios:
- [Componente/Archivo]: Explicación específica del cambio realizado.

Documentación / Contratos Actualizados:
- Indicar qué archivos de documentación se sincronizaron (o 'Ninguno requerido').
```

#### Tipos Permitidos (Conventional Commits)
- `feat`: Nueva funcionalidad.
- `fix`: Corrección de error.
- `refactor`: Refactorización sin cambiar comportamiento.
- `docs`: Cambios exclusivos en documentación.
- `test`: Pruebas en `MtgEngine.Tests`.
- `chore`: Configuración, dependencias o mantenimiento.
- `perf`: Mejora de rendimiento.

### Paso 4: Ejecución del Commit en PowerShell

Usar múltiples banderas `-m` para preservar título y bloques:

```powershell
git commit -m "feat(core): implementar modelo base de estado y zonas" `
  -m "Motivo / Contexto:
Establecer las estructuras base del motor de reglas para turnos, jugadores y zonas de Commander." `
  -m "Detalle de Cambios:
- MtgEngine.Core/State/GameState.cs: estado global de partida para 4 jugadores.
- MtgEngine.Tests/State/GameStateTests.cs: pruebas iniciales de vida en 40 y zonas." `
  -m "Documentación / Contratos Actualizados:
- Docs/04-Roadmap-y-Milestones.md: marcado avance inicial de Fase 2."
```
