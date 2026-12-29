@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
set "REPO_DIR=%~dp0.."
for %%I in ("%REPO_DIR%") do set "REPO_DIR=%%~fI"

:MENU
cls
echo ============================================================
echo        UNITY 2D ARIXU - MENU RAPIDO DE DESARROLLO
echo ============================================================
echo  Proyecto: %REPO_DIR%
echo.
echo   [1] Abrir proyecto en Unity Hub / Unity Editor
echo   [2] Abrir carpeta del repositorio en el Explorador
echo   [3] Abrir carpeta Art\Incoming (para soltar tus sprites)
echo   [4] Compilar APK Debug de Android (CLI)
echo   [5] Instalar y abrir APK Debug por USB (ADB)
echo   [6] Ver estado de Git y ultimos commits
echo   [7] Compilar y previsualizar avance WebGL aparte (Builds\WebGL)
echo   [8] Abrir Unity Hub (gestionar licencias y versiones)
echo   [0] Salir
echo ============================================================
set "OPT="
set /p "OPT=Elige una opcion [0-8]: "

if "%OPT%"=="1" goto OPEN_UNITY
if "%OPT%"=="2" goto OPEN_EXPLORER
if "%OPT%"=="3" goto OPEN_INCOMING
if "%OPT%"=="4" goto BUILD_APK
if "%OPT%"=="5" goto INSTALL_APK
if "%OPT%"=="6" goto GIT_STATUS
if "%OPT%"=="7" goto BUILD_WEBGL
if "%OPT%"=="8" goto OPEN_HUB
if "%OPT%"=="0" exit /b 0
goto MENU

:FIND_UNITY_HUB
set "UNITY_HUB_EXE="
if exist "%LOCALAPPDATA%\Microsoft\WindowsApps\unityhub.exe" (
    set "UNITY_HUB_EXE=%LOCALAPPDATA%\Microsoft\WindowsApps\unityhub.exe"
) else if exist "C:\Program Files\Unity Hub\Unity Hub.exe" (
    set "UNITY_HUB_EXE=C:\Program Files\Unity Hub\Unity Hub.exe"
)
exit /b 0

:OPEN_UNITY
set "UNITY_EXE="
for /f "delims=" %%F in ('powershell -NoProfile -Command "$r='C:\Program Files\Unity\Hub\Editor'; if(Test-Path $r){ Get-ChildItem $r -Directory | ForEach-Object { Join-Path $_.FullName 'Editor\Unity.exe' } | Where-Object { Test-Path $_ } | Sort-Object -Descending | Select-Object -First 1 }"') do set "UNITY_EXE=%%F"

call :FIND_UNITY_HUB

if not defined UNITY_EXE goto OPEN_UNITY_FALLBACK

set "HAS_LICENSE=0"
for /f "delims=" %%L in ('powershell -NoProfile -Command "$c = Join-Path (Split-Path -Parent '%UNITY_EXE%') 'Data\Resources\Licensing\Client\Unity.Licensing.Client.exe'; if (-not (Test-Path $c)) { '1' } else { $o = (& $c --showEntitlements 2>&1 | Out-String).Trim(); if ($o -and $o -notmatch 'No licenses were found') { '1' } else { '0' } }"') do set "HAS_LICENSE=%%L"

if "!HAS_LICENSE!"=="1" (
    echo Abriendo Unity Editor con el proyecto...
    start "" "%UNITY_EXE%" -projectPath "%REPO_DIR%"
    pause
    goto MENU
)

echo [AVISO] No hay ninguna licencia de Unity activada en este equipo.
echo Inicia sesion en Unity Hub y activa tu licencia gratuita ^(Personal^):
echo   Preferences / Settings -^> Licenses -^> Add -^> Get a free personal license
if defined UNITY_HUB_EXE (
    echo.
    echo Abriendo Unity Hub automaticamente...
    start "" "!UNITY_HUB_EXE!"
) else (
    echo [AVISO] No se encontro Unity Hub instalado.
)
pause
goto MENU

:OPEN_UNITY_FALLBACK
if defined UNITY_HUB_EXE (
    echo Unity Editor no encontrado directamente. Abriendo Unity Hub...
    start "" "!UNITY_HUB_EXE!"
) else (
    echo [AVISO] No se detecto Unity Hub ni Unity Editor en el equipo.
    echo Instala Unity Hub + Unity 2022.3 LTS o Unity 6 ^(con Android Build Support^)
    echo y anade la carpeta: %REPO_DIR%
)
pause
goto MENU

:OPEN_HUB
call :FIND_UNITY_HUB
if defined UNITY_HUB_EXE (
    echo Abriendo Unity Hub...
    start "" "!UNITY_HUB_EXE!"
) else (
    echo [AVISO] No se detecto Unity Hub instalado.
)
pause
goto MENU

:OPEN_EXPLORER
start "" explorer.exe "%REPO_DIR%"
goto MENU

:OPEN_INCOMING
start "" explorer.exe "%REPO_DIR%\Assets\_Project\Art\Incoming"
goto MENU

:BUILD_APK
powershell -NoProfile -ExecutionPolicy Bypass -File "%REPO_DIR%\Tools\Build_Android_APK.ps1"
pause
goto MENU

:INSTALL_APK
powershell -NoProfile -ExecutionPolicy Bypass -File "%REPO_DIR%\Tools\Build_Android_APK.ps1" -InstallOnly
pause
goto MENU

:GIT_STATUS
echo.
git -C "%REPO_DIR%" status
echo.
git -C "%REPO_DIR%" log -n 5 --oneline
echo.
pause
goto MENU

:BUILD_WEBGL
powershell -NoProfile -ExecutionPolicy Bypass -File "%REPO_DIR%\Tools\Build_WebGL_Preview.ps1"
pause
goto MENU
