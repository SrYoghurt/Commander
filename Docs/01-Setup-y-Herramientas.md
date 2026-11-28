
# 01 — Setup y Herramientas

Guía de preparación del entorno antes de empezar a programar el motor de reglas o abrir escenas en Godot.

---

## 1. Descargas necesarias (Todas gratuitas)

### 1.1 .NET 11 SDK
- **Propósito:** Compilar el motor de reglas en C# y ejecutar pruebas unitarias desde terminal.
- **Instalación:** Descarga el instalador **SDK 11.0** (x64 para Windows) desde [dotnet.microsoft.com](https://dotnet.microsoft.com/).
- **Verificación:** Abre PowerShell y ejecuta:
  ```powershell
  dotnet --version
  ```

### 1.2 Godot Engine 4 — Edición `.NET`
- **Propósito:** Motor del juego (UI 2D, tablero 3D, shaders, audio, red multijugador).
- **Importante:** Descarga específicamente **Godot Engine - .NET** (NO la versión estándar), desde [godotengine.org](https://godotengine.org/).
- **Instalación:** Es portable. Descomprime el `.zip` en una ruta fija y corta (ej. `C:\Dev\Godot\`) y crea un acceso directo al ejecutable.

### 1.3 Editor de Código (IDE) — Elige uno
- **Opción A — JetBrains Rider (Recomendado):** Gratuito para uso personal/no comercial. Tiene integración directa para Godot 4 + C# y excelente depurador.
- **Opción B — Visual Studio Code:** Ligero y rápido. Instala estas dos extensiones:
  - `C# Dev Kit` (Microsoft)
  - `godot-tools` (geequlim)

### 1.4 Git y GitHub Desktop
- **Propósito:** Control de versiones para trabajar por hitos y poder revertir cambios si una mecánica rompe algo.
- **Instalación:** Instala **Git** ([git-scm.com](https://git-scm.com/)) y opcionalmente **GitHub Desktop** ([desktop.github.com](https://desktop.github.com/)) si prefieres interfaz visual.

### 1.5 Tailscale (Para jugar entre los 4 amigos)
- **Propósito:** Conectar las 4 PCs en una red privada virtual sin configurar *port forwarding* en routers ni alquilar servidores.
- **Uso:** Cada amigo instala Tailscale ([tailscale.com](https://tailscale.com/)). Uno comparte acceso a su máquina (o todos usan la misma tailnet) y los clientes se conectan a la IP `100.x.y.z` del Host.

---

## 2. Estructura de Carpetas Recomendada

Dentro de la carpeta raíz `Commander/`:

```text
Commander/
├── Docs/                     # Esta documentación
├── MtgEngine.Core/           # Librería C# pura: reglas, estado, pila, cartas
├── MtgEngine.Tests/          # Proyecto xUnit: tests unitarios de reglas
├── GodotClient/              # Proyecto Godot 4 .NET: escenas, UI 2D/3D, red, audio
├── Tools/                    # Scripts auxiliares (ej. importador de Scryfall)
├── Data/
│   ├── decks/                # Archivos .txt exportados de Moxfield / Archidekt
│   └── cache/                # JSON e imágenes descargadas de Scryfall (ignorado en Git)
├── .gitignore
└── MtgCommander.sln          # Solución .NET unificada
```

---

## 3. Inicialización de la Solución `.NET` + Godot

Cuando ya tengas instalados **.NET 11 SDK** y **Godot 4 .NET**, ejecuta estos pasos desde la carpeta `Commander/`:

### Paso 1: Crear los proyectos C# del motor y tests
```powershell
dotnet new sln -n MtgCommander -f sln
dotnet new classlib -n MtgEngine.Core -f net11.0
dotnet new xunit -n MtgEngine.Tests -f net11.0
dotnet add MtgEngine.Tests/MtgEngine.Tests.csproj reference MtgEngine.Core/MtgEngine.Core.csproj
dotnet sln add MtgEngine.Core/MtgEngine.Core.csproj MtgEngine.Tests/MtgEngine.Tests.csproj
```

Verifica que compila y corren los tests base:
```powershell
dotnet test
```

### Paso 2: Crear el proyecto Godot en `GodotClient/`
1. Abre **Godot 4 .NET** → **New Project**.
2. Selecciona la ruta `.../Commander/GodotClient`.
3. Renderer recomendado: **Forward+** (ideal para cuando evoluciones a tablero 3D, sombras y shaders) o **Compatibility** si algún amigo tiene una laptop muy antigua sin buen soporte Vulkan.
4. Dentro de Godot, crea una escena y script C# de prueba (ej. `Main.tscn` + `Main.cs`) para que Godot genere automáticamente `GodotClient.csproj`.
5. Ajusta `<TargetFramework>net11.0</TargetFramework>` y agrega `<Nullable>enable</Nullable>` en `GodotClient/GodotClient.csproj` (Godot lo genera con `net8.0` por defecto), y conecta `GodotClient` con el motor de reglas:
   ```powershell
   dotnet add GodotClient/GodotClient.csproj reference MtgEngine.Core/MtgEngine.Core.csproj
   dotnet sln MtgCommander.sln add GodotClient/GodotClient.csproj
   ```
   *(Para editar código en tu IDE, abre siempre la solución unificada `MtgCommander.sln` de la raíz en lugar de `GodotClient/GodotClient.sln`).*

### Paso 3: Configurar el editor externo en Godot
1. En Godot ve a **Editor → Editor Settings**.
2. Navega a **Dotnet → Editor → External Editor**.
3. Selecciona **JetBrains Rider** o **Visual Studio Code**.

---

## 4. Configuración de `.gitignore`

Crea un archivo `.gitignore` en `Commander/` para no subir binarios, cachés de Godot ni cientos de imágenes descargadas de Scryfall:

```gitignore
# .NET / C#
bin/
obj/
*.user
*.suo
.vs/
.idea/

# Godot 4
GodotClient/.godot/
GodotClient/.mono/
*.tmp

# Datos locales pesados (cada amigo descarga o sincroniza su caché)
Data/cache/
*.png
*.jpg
```

*(Nota: si quieres incluir iconos o texturas propias dentro de `GodotClient/Assets/`, puedes exceptuar `GodotClient/Assets/` o limitar la regla de imágenes solo a `Data/cache/`).*

---

## 5. Preparación de los Mazos de Prueba

Pide a tus 3 amigos que exporten **1 mazo inicial cada uno** desde Moxfield o Archidekt en formato **MTGO / Plain Text (`.txt`)** y guárdalos en `Data/decks/`:
- `Data/decks/jugador1_mazo1.txt`
- `Data/decks/jugador2_mazo1.txt`
- `Data/decks/jugador3_mazo1.txt`
- `Data/decks/jugador4_mazo1.txt`

> **Consejo para arrancar rápido:** Si alguno de tus amigos tiene un mazo con mecánicas relativamente directas (criaturas, combate, rampa, removal puntual, pocos efectos de reemplazo exóticos), úsenlo en esta primera tanda para validar el motor rápido.
