# Launcher de Windows — P-26

El launcher separado permite comprobar la última versión publicada en GitHub Releases, descargar el paquete del juego, verificar SHA-256, instalarlo bajo `%LOCALAPPDATA%\SalenMesitas\Game` y ejecutarlo. También permite iniciar sin conexión una versión ya instalada. No modifica la exportación de Godot ni requiere permisos de administrador.

## Manifiesto

Por defecto, el launcher consulta `https://github.com/SrYoghurt/Commander/releases/latest/download/manifest.json`. Puede cambiarse por otra URL HTTPS en la caja de texto y guardarse. GitHub solo resuelve `latest` a una Release publicada; los borradores no están disponibles para los jugadores.

```json
{
  "version": "0.1.1",
  "packageUrl": "https://github.com/SrYoghurt/Commander/releases/download/v0.1.1/Salen_Mesitas-v0.1.1-Windows-x64.zip",
  "sha256": "64 caracteres hexadecimales del SHA-256 del ZIP",
  "archiveRoot": "Salen_Mesitas",
  "releaseNotes": "Correcciones y mejoras"
}
```

`version` usa tres componentes numéricos (`x.y.z`). `archiveRoot` es opcional; úsalo si el ZIP contiene una carpeta superior como `Salen_Mesitas/`. Si el ejecutable está directamente en la raíz del ZIP, omite esa propiedad. El paquete debe contener `Salen_Mesitas.exe` y todos los archivos de la exportación. El launcher rechaza URLs sin HTTPS, hashes incorrectos, rutas de extracción inseguras, enlaces simbólicos y paquetes que no incluyan el ejecutable.

## Publicar una actualización

1. Exporta el preset `Windows Desktop` desde la misma versión de Godot .NET usada para desarrollar. Si PowerShell bloquea scripts, ejecútalos con `powershell -ExecutionPolicy Bypass -File <script>` (solo afecta a ese proceso). `Tools\Export-Windows.ps1` genera `Build\Salen_Mesitas-win64.zip` con el ejecutable, `Data` y el runtime .NET.
2. Ponle al ZIP el nombre que subirás como asset de la Release, por ejemplo `Salen_Mesitas-v0.1.1-Windows-x64.zip`.
3. Genera `Build\manifest.json`; el script calcula SHA-256 del archivo local y construye `packageUrl` con el repositorio, tag y nombre exactos del ZIP:

   ```powershell
   Copy-Item '.\Build\Salen_Mesitas-win64.zip' '.\Build\Salen_Mesitas-v0.1.1-Windows-x64.zip'
   .\Tools\New-WindowsReleaseManifest.ps1 -Version '0.1.1' `
       -PackagePath '.\Build\Salen_Mesitas-v0.1.1-Windows-x64.zip' `
       -ReleaseNotes 'Correcciones y mejoras'
   ```

4. Crea una Release con tag `v0.1.1` y adjunta el ZIP y `manifest.json`. Adjunta también `GameLauncher.exe` para los jugadores que aún no tengan el launcher.
5. Publica la Release. Desde entonces el launcher descargado consulta automáticamente el manifiesto de esa última versión publicada, verifica el hash, instala el ZIP y abre el juego. Para cada actualización repite el proceso con un nuevo número/tag; el `packageUrl` generado siempre apunta al asset de su Release concreta.

El repositorio Commander es público. No guardes tokens de GitHub dentro del launcher ni del manifiesto. El ZIP del juego y el manifiesto se publican como assets de Release; la URL `latest/download/manifest.json` es estable, pero solo funciona cuando existe una Release publicada.

## Compilar y publicar el launcher

Desde la raíz del repositorio:

```powershell
dotnet publish 'Tools\GameLauncher\GameLauncher.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Distribuye `GameLauncher.exe` de `Tools\GameLauncher\bin\Release\net11.0-windows\win-x64\publish`. Esta publicación contiene el launcher, no el juego; el paquete del juego se obtiene del manifiesto. El launcher en sí no se autoactualiza: si cambia, comparte su nuevo ejecutable en otra Release.

## Alcance actual

La implementación y el generador de manifiesto están integrados en `MtgCommander.sln` y `Tools\New-WindowsReleaseManifest.ps1`; el launcher usa la URL de Releases por defecto. La Release pública más reciente, `v0.2.0` (2026-12-20), incluye `manifest.json`, el ZIP del juego y `GameLauncher.exe`; los tres assets quedaron subidos y `latest/download/manifest.json` devuelve la versión `0.2.0` con el SHA-256 del ZIP publicado. Falta probar instalación y actualización en otro Windows. SHA-256 detecta daños o discrepancias con el manifiesto, pero la autenticidad del manifiesto depende de GitHub y de proteger la cuenta.