<#
.SYNOPSIS
    Genera el manifiesto P-26 que el launcher descarga desde una GitHub Release.
.EXAMPLE
    .\Tools\New-WindowsReleaseManifest.ps1 -Version '0.1.1' -PackagePath '.\Build\Salen_Mesitas-v0.1.1-Windows-x64.zip'
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,
    [Parameter(Mandatory)]
    [string]$PackagePath,
    [string]$Repository = 'SrYoghurt/Commander',
    [string]$Tag,
    [string]$ReleaseNotes = '',
    [string]$OutputPath = '.\Build\manifest.json'
)

$ErrorActionPreference = 'Stop'

if ($Repository -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$') {
    throw "El repositorio debe tener el formato propietario/repositorio."
}
if ([string]::IsNullOrWhiteSpace($Tag)) {
    $Tag = "v$Version"
}
if ($Tag -match '[/\\?#]') {
    throw 'La etiqueta no puede contener separadores de ruta ni caracteres de URL.'
}

$package = Get-Item -LiteralPath $PackagePath -ErrorAction Stop
if ($package.PSIsContainer -or $package.Extension -ne '.zip') {
    throw 'PackagePath debe apuntar a un archivo ZIP de la exportación de Windows.'
}

$tagSegment = [Uri]::EscapeDataString($Tag)
$packageSegment = [Uri]::EscapeDataString($package.Name)
$manifest = [ordered]@{
    version = $Version
    packageUrl = "https://github.com/$Repository/releases/download/$tagSegment/$packageSegment"
    sha256 = (Get-FileHash -LiteralPath $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    archiveRoot = 'Salen_Mesitas'
    releaseNotes = $ReleaseNotes
}

$output = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($output)) | Out-Null
$json = $manifest | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText($output, "$json`n", [Text.UTF8Encoding]::new($false))
Write-Host "Manifiesto listo: $output" -ForegroundColor Green
Write-Host "Sube el ZIP '$($package.Name)' y manifest.json a la Release '$Tag'."