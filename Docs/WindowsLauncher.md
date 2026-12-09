# Launcher de Windows — P-26

El launcher separado permite comprobar la versión, descargar el paquete del juego, verificar SHA-256, instalarlo bajo `%LOCALAPPDATA%\SalenMesitas\Game` y ejecutarlo. También permite iniciar sin conexión una versión ya instalada. No modifica la exportación de Godot ni requiere permisos de administrador.

## Manifiesto

El launcher necesita una URL HTTPS pública que devuelva un JSON como este:

```json
{
  "version": "0.1.1",
  "packageUrl": "https://descargas.example.org/Salen_Mesitas-Windows-x64.zip",
  "sha256": "64 caracteres hexadecimales del SHA-256 del ZIP",
  "archiveRoot": "Salen_Mesitas",
  "releaseNotes": "Correcciones y mejoras"
}
```

`version` usa tres componentes numéricos (`x.y.z`). `archiveRoot` es opcional; úsalo si el ZIP contiene una carpeta superior como `Salen_Mesitas/`. Si el ejecutable está directamente en la raíz del ZIP, omite esa propiedad. El paquete debe contener `Salen_Mesitas.exe` y todos los archivos de la exportación. El launcher rechaza URLs sin HTTPS, hashes incorrectos, rutas de extracción inseguras, enlaces simbólicos y paquetes que no incluyan el ejecutable.

## Publicar una actualización

1. Exporta el preset `Windows Desktop` desde la misma versión de Godot .NET usada para desarrollar.
2. Comprime la exportación completa, incluido el ejecutable, `Data` y el runtime .NET. Si comprimes la carpeta `Salen_Mesitas` en vez de su contenido, fija `archiveRoot` a `Salen_Mesitas`.
3. Sube el ZIP y el JSON a un hosting que permita descargas públicas por HTTPS; pega en el launcher la URL directa al JSON y pulsa **Guardar URL**.
4. Calcula el hash del ZIP y copia solo su valor hexadecimal al manifiesto:

   ```powershell
   Get-FileHash '.\Salen_Mesitas-Windows-x64.zip' -Algorithm SHA256
   ```

5. Publica primero el ZIP y después el manifiesto actualizado. Los jugadores descargan una vez `GameLauncher.exe`; en adelante el launcher comprueba, verifica, instala y abre el juego.

El repositorio Commander es privado, así que los amigos no podrán descargar sus assets de GitHub de forma anónima. No guardes un token dentro del launcher. Usa un repositorio público separado solo para binarios o un hosting/CDN público; el manifiesto no debe apuntar a la release privada actual.

## Compilar y publicar el launcher

Desde la raíz del repositorio:

```powershell
dotnet publish 'Tools\GameLauncher\GameLauncher.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Distribuye `GameLauncher.exe` de `Tools\GameLauncher\bin\Release\net11.0-windows\win-x64\publish`. Esta publicación contiene el launcher, no el juego; el paquete del juego se obtiene del manifiesto.

## Alcance actual

La implementación base y sus pruebas están integradas en `MtgCommander.sln`; `GameLauncher.Tests` pasa 15/15 y el publish self-contained `win-x64` compila. Sigue pendiente alojar una URL pública real y probar el flujo completo en un Windows limpio. SHA-256 detecta daños o discrepancias con el manifiesto, pero la autenticidad del manifiesto depende del hosting HTTPS y de mantener segura esa cuenta.