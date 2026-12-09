<#
.SYNOPSIS
    Exporta Salen_Mesitas para Windows x64, empaqueta Data/ (sin oracle-cards.json) y genera el .zip distribuible.
.EXAMPLE
    .\Tools\Export-Windows.ps1 -GodotPath "C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64_console.exe"
.EXAMPLE
    $env:GODOT_PATH = "C:\Tools\Godot\Godot_v4.7.2-stable_mono_win64_console.exe"
    .\Tools\Export-Windows.ps1
#>
[CmdletBinding()]
param(
    [string]$GodotPath = $env:GODOT_PATH,
    [string]$OutputName = "Salen_Mesitas",
    [switch]$SkipZip
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$godotProject = Join-Path $repoRoot "GodotClient"
$buildRoot = Join-Path $repoRoot "Build"
$releaseDir = Join-Path $buildRoot $OutputName
$exePath = Join-Path $releaseDir "$OutputName.exe"
$zipPath = Join-Path $buildRoot "$OutputName-win64.zip"

if ([string]::IsNullOrWhiteSpace($GodotPath)) {
    throw "Indica la ruta del ejecutable de Godot con -GodotPath o configura la variable de entorno GODOT_PATH."
}
if (-not (Test-Path $GodotPath -PathType Leaf)) {
    throw "No se encontró el ejecutable de Godot en '$GodotPath'. Pasa -GodotPath con la ruta correcta."
}

Write-Host "[1/4] Limpiando carpeta de salida: $releaseDir" -ForegroundColor Cyan
if (Test-Path $releaseDir) {
    Remove-Item -Recurse -Force $releaseDir
}
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null

Write-Host "[2/4] Exportando Release desde Godot..." -ForegroundColor Cyan
$proc = Start-Process -FilePath $GodotPath -ArgumentList @(
    "--headless", "--quit", "--path", "`"$godotProject`"", "--export-release", "`"Windows Desktop`"", "`"$exePath`""
) -PassThru -NoNewWindow

$deadline = (Get-Date).AddMinutes(4)
$stableTicks = 0
$lastExeSize = -1L
$dataDir = Join-Path $releaseDir "data_GodotClient_windows_x86_64"
$clientDll = Join-Path $dataDir "GodotClient.dll"

while (-not $proc.HasExited -and (Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 1000
    if ((Test-Path $exePath) -and (Test-Path $clientDll)) {
        $size = (Get-Item $exePath).Length
        $unlocked = $false
        try {
            $fs = [System.IO.File]::Open($exePath, 'Open', 'Read', 'Read')
            $fs.Close()
            $unlocked = $true
        } catch {
            $unlocked = $false
        }

        if ($unlocked -and $size -gt 10MB -and $size -eq $lastExeSize) {
            $stableTicks++
            if ($stableTicks -ge 4) {
                Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
                break
            }
        } else {
            $stableTicks = 0
            $lastExeSize = $size
        }
    }
}

if (-not $proc.HasExited) {
    Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
}
if (-not (Test-Path $exePath) -or -not (Test-Path $clientDll)) {
    throw "Falló la exportación de Godot: faltan '$exePath' o '$clientDll'."
}

Write-Host "[3/4] Copiando Data/ necesario (decks, catálogo, scripts e imágenes)..." -ForegroundColor Cyan
$srcData = Join-Path $repoRoot "Data"
$dstData = Join-Path $releaseDir "Data"
$dstCache = Join-Path $dstData "cache"
New-Item -ItemType Directory -Force -Path $dstCache | Out-Null

Copy-Item -Recurse -Force (Join-Path $srcData "decks") (Join-Path $dstData "decks")
Copy-Item -Force (Join-Path $srcData "cache\cards_pool.json") $dstCache
Copy-Item -Force (Join-Path $srcData "cache\card_scripts.json") $dstCache

$srcImages = Join-Path $srcData "cache\images"
if (Test-Path $srcImages) {
    Copy-Item -Recurse -Force $srcImages (Join-Path $dstCache "images")
}

if (-not $SkipZip) {
    Write-Host "[4/4] Generando archivo ZIP: $zipPath" -ForegroundColor Cyan
    if (Test-Path $zipPath) {
        Remove-Item -Force $zipPath
    }
    Compress-Archive -Path $releaseDir -DestinationPath $zipPath -CompressionLevel Optimal
    $zipMb = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
    Write-Host "Listo: $zipPath ($zipMb MB)" -ForegroundColor Green
} else {
    Write-Host "Listo (sin ZIP): $releaseDir" -ForegroundColor Green
}
