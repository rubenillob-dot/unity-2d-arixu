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
echo   [0] Salir
echo ============================================================
set /p "OPT=Elige una opcion [0-7]: "

if "%OPT%"=="1" goto OPEN_UNITY
if "%OPT%"=="2" goto OPEN_EXPLORER
if "%OPT%"=="3" goto OPEN_INCOMING
if "%OPT%"=="4" goto BUILD_APK
if "%OPT%"=="5" goto INSTALL_APK
if "%OPT%"=="6" goto GIT_STATUS
if "%OPT%"=="7" goto BUILD_WEBGL
if "%OPT%"=="0" exit /b 0
goto MENU

:OPEN_UNITY
set "UNITY_EXE="
for /f "delims=" %%F in ('powershell -NoProfile -Command "$r='C:\Program Files\Unity\Hub\Editor'; if(Test-Path $r){ Get-ChildItem $r -Directory | ForEach-Object { Join-Path $_.FullName 'Editor\Unity.exe' } | Where-Object { Test-Path $_ } | Sort-Object -Descending | Select-Object -First 1 }"') do set "UNITY_EXE=%%F"

if defined UNITY_EXE (
    echo Abriendo Unity Editor con el proyecto...
    start "" "%UNITY_EXE%" -projectPath "%REPO_DIR%"
) else if exist "C:\Program Files\Unity Hub\Unity Hub.exe" (
    echo Unity Editor no encontrado directamente. Abriendo Unity Hub...
    start "" "C:\Program Files\Unity Hub\Unity Hub.exe"
) else (
    echo [AVISO] No se detecto Unity Hub ni Unity Editor en C:\Program Files.
    echo Instala Unity Hub + Unity 2022.3 LTS o Unity 6 ^(con Android Build Support^)
    echo y anade la carpeta: %REPO_DIR%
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
