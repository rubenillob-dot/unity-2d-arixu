param(
    [switch]$InstallOnly,
    [switch]$BuildAndInstall
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ApkPath = Join-Path $ProjectRoot "Builds\Android\Unity2DArixu_Debug.apk"
$LogPath = Join-Path $ProjectRoot "Builds\Android\build_debug.log"
$PackageId = "com.imarixu.unity2darixu"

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

function Find-Adb {
    $cmd = Get-Command adb -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $unityExe = Find-UnityEditor
    if ($unityExe) {
        $editorDir = Split-Path -Parent $unityExe
        $bundledAdb = Join-Path $editorDir "Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
        if (Test-Path $bundledAdb) { return $bundledAdb }
    }

    $localSdk = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
    if (Test-Path $localSdk) { return $localSdk }

    return $null
}

if (-not $InstallOnly) {
    $unityExe = Find-UnityEditor
    if (-not $unityExe) {
        Write-Host "[ERROR] No se encontro Unity.exe en 'C:\Program Files\Unity\Hub\Editor'." -ForegroundColor Red
        Write-Host "Instala Unity 2022.3 LTS o Unity 6 con el modulo 'Android Build Support' desde Unity Hub." -ForegroundColor Yellow
        exit 1
    }

    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ApkPath) | Out-Null
    Write-Host "Usando Unity Editor: $unityExe" -ForegroundColor Cyan
    Write-Host "Compilando APK Debug de Android (esto puede tardar varios minutos la primera vez)..." -ForegroundColor Cyan

    & $unityExe -batchmode -quit -projectPath $ProjectRoot -buildTarget Android `
        -executeMethod "Arixu.EditorTools.ArixuAndroidBuildTools.BuildDebugApkFromCommandLine" `
        -logFile $LogPath

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $ApkPath)) {
        Write-Host "[ERROR] Fallo la compilacion del APK. Revisa el log: $LogPath" -ForegroundColor Red
        exit 1
    }

    Write-Host "[OK] APK Debug generado en: $ApkPath" -ForegroundColor Green
}

if ($InstallOnly -or $BuildAndInstall) {
    if (-not (Test-Path $ApkPath)) {
        Write-Host "[ERROR] No existe el APK en: $ApkPath" -ForegroundColor Red
        Write-Host "Compilalo primero desde Unity (Tools -> Arixu -> Build -> 5. Build Android Debug APK) o con la opcion [4]." -ForegroundColor Yellow
        exit 1
    }

    $adb = Find-Adb
    if (-not $adb) {
        Write-Host "[AVISO] No se encontro 'adb.exe'. Puedes copiar manualmente este APK a tu movil e instalarlo:" -ForegroundColor Yellow
        Write-Host "  $ApkPath" -ForegroundColor White
        exit 1
    }

    Write-Host "Buscando dispositivos Android conectados por USB..." -ForegroundColor Cyan
    & $adb devices
    Write-Host "Instalando $ApkPath ..." -ForegroundColor Cyan
    & $adb install -r $ApkPath
    if ($LASTEXITCODE -eq 0) {
        Write-Host "[OK] APK instalado. Lanzando Unity 2D Arixu en el dispositivo..." -ForegroundColor Green
        & $adb shell monkey -p $PackageId -c android.intent.category.LAUNCHER 1 | Out-Null
    } else {
        Write-Host "[ERROR] Revisa que la Depuracion USB este activada y aceptada en tu movil." -ForegroundColor Red
        exit 1
    }
}
