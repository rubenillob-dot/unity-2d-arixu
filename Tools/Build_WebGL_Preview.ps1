param(
    [switch]$ServeOnly,
    [int]$Port = 8080
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$WebSiteDir = Join-Path $ProjectRoot "Builds\WebGL\Site"
$ZipPath = Join-Path $ProjectRoot "Builds\WebGL\Unity2DArixu_WebGL.zip"
$LogPath = Join-Path $ProjectRoot "Builds\WebGL\build_webgl.log"

function Find-UnityEditor {
    $candidates = @()
    $hubRoot = "C:\Program Files\Unity\Hub\Editor"
    if (Test-Path $hubRoot) {
        $candidates += Get-ChildItem -Path $hubRoot -Directory | ForEach-Object {
            Join-Path $_.FullName "Editor\Unity.exe"
        }
    }
    $candidates += "C:\Program Files\Unity\Editor\Unity.exe"
    return ($candidates | Where-Object { Test-Path $_ } | Sort-Object -Descending | Select-Object -First 1)
}

if (-not $ServeOnly) {
    $unityExe = Find-UnityEditor
    if (-not $unityExe) {
        Write-Host "[ERROR] No se encontro Unity.exe en 'C:\Program Files\Unity\Hub\Editor'." -ForegroundColor Red
        Write-Host "Instala Unity 2022.3 LTS o Unity 6 con el modulo 'WebGL Build Support' en Unity Hub." -ForegroundColor Yellow
        exit 1
    }

    New-Item -ItemType Directory -Force -Path (Join-Path $ProjectRoot "Builds\WebGL") | Out-Null
    Write-Host "Compilando avance WebGL aislado en Builds\WebGL\Site (sin afectar Builds\Android)..." -ForegroundColor Cyan

    & $unityExe -batchmode -quit -projectPath $ProjectRoot -buildTarget WebGL `
        -executeMethod "Arixu.EditorTools.ArixuWebGLBuildTools.BuildWebGLPreviewFromCommandLine" `
        -logFile $LogPath

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $WebSiteDir "index.html"))) {
        Write-Host "[ERROR] Fallo la compilacion WebGL. Revisa el log: $LogPath" -ForegroundColor Red
        exit 1
    }

    Write-Host "[OK] Build WebGL lista en: $WebSiteDir" -ForegroundColor Green
    if (Test-Path $ZipPath) {
        Write-Host "[OK] ZIP listo para compartir (Unity Play / itch.io): $ZipPath" -ForegroundColor Green
    }
}

if (Test-Path (Join-Path $WebSiteDir "index.html")) {
    $py = Get-Command python -ErrorAction SilentlyContinue
    if ($py) {
        Write-Host "Sirviendo vista previa local en http://localhost:$Port (Ctrl+C para detener)..." -ForegroundColor Cyan
        Start-Process "http://localhost:$Port"
        & python -m http.server $Port --directory $WebSiteDir
    } else {
        Write-Host "Abre la carpeta en un servidor local o sube el ZIP a Unity Play / itch.io: $WebSiteDir" -ForegroundColor Yellow
    }
}
