# Unity 2D Arixu (Android + PC)

Juego arcade 2D en pantalla fija inspirado en el estilo **Fernanfloo** (esquivar peligros, atacar enemigos voladores lanzando **BAN**, recoger monedas, gestionar 3 vidas y superar niveles progresivos) con temática de **ImArixu** y **Simba**, optimizado para **Android** y testeable en el Editor con teclado o controles táctiles.

## Características principales

- **Listo para Android (2D URP):** orientación horizontal bloqueada (`LandscapeLeft`/`LandscapeRight`), API mínima 24 (Android 7.0+), Package ID `com.imarixu.unity2darixu`, 60 FPS, `SafeAreaFitter` para notches/cámaras perforadas y encuadre adaptable (`AspectRatioCamera2D`) para pantallas 16:9, 19.5:9, 20:9 y 21:9.
- **Controles táctiles + Teclado simultáneos (`MobileInputBridge` + `TouchControlsUI`):** botones en pantalla (Izquierda, Derecha, Saltar, Lanzar BAN con *cooldown* radial y Pausa) con soporte multi-touch y activables en el Editor para pruebas rápidas.
- **3 vidas** (corazones), **puntuación** y **récord persistente** guardado en `PlayerPrefs`.
- **Niveles progresivos** mediante `ScriptableObject` (`LevelConfig`): cambian fondo, tintes, velocidad de caída, frecuencia de spawn y comportamiento de helicópteros.
- **Modo QA / Depuración rápida (`ArixuDebugController`):** solo activo en Editor y *Development Builds* (`F1..F7` o botón compacto `QA` en pantalla) para saltar de nivel, sumar puntos, probar vidas o forzar Game Over en segundos.
- **Automatización en Unity (`Tools -> Arixu`):**
  - `Tools/Arixu/1. Sync Incoming Art`: escanea `Assets/_Project/Art/Incoming/`, configura los sprites y actualiza prefabs/niveles sin romper referencias.
  - `Tools/Arixu/2. Build Base Project (Prefabs + Levels + Scenes)`: configura Android, tags/layers, crea los 3 niveles, los 7 prefabs y las 3 escenas (`MainMenu`, `GameScene`, `GameOver`).
  - `Tools/Arixu/Build/5. Build Android Debug APK (QA + Touch)`: compila el APK de prueba en `Builds/Android/Unity2DArixu_Debug.apk`.
  - `Tools/Arixu/Build/6. Build Android Release AAB (Google Play)`: compila el `.aab` de publicación.

## Acceso directo y menú rápido local

Dentro de la carpeta del repositorio tienes:
- `Abrir_Unity_2D_Arixu.lnk` (acceso directo local) → ejecuta `Tools/Launch_Arixu_DevMenu.bat`.
- Permite en 1 clic: abrir el proyecto en Unity, abrir `Assets/_Project/Art/Incoming`, compilar el APK Debug por CLI, instalarlo en tu móvil por USB (`ADB`) o ver el estado de Git.

## Cómo probar el avance

### 1. En el Editor de Unity (PC)
1. Abre la carpeta `unity-2d-arixu` con **Unity 2022.3 LTS** o **Unity 6** (incluyendo módulo **Android Build Support**).
2. Ejecuta en el menú superior: `Tools -> Arixu -> 2. Build Base Project (Prefabs + Levels + Scenes)`.
3. En la pestaña **Game**, cambia a **Simulator** (*Device Simulator*) y elige un móvil Android en horizontal (ej. Pixel / Galaxy) o resolución `16:9` / `20:9`.
4. Pulsa **Play**:
   - Prueba con **teclado** (`A/D` o Flechas, `Espacio/W`, `J/Shift`, `P/Esc`).
   - Prueba los **botones táctiles** en pantalla haciendo clic directamente sobre ellos.
   - Usa el botón **QA** (o `F1..F7`) para saltar niveles (`F3`), restar vida (`F4`) o forzar Game Over (`F6`).

### 2. En un móvil Android real (APK Debug)
1. Activa **Opciones de desarrollador** y **Depuración USB** en tu móvil Android y conéctalo al PC.
2. En Unity ejecuta `Tools -> Arixu -> Build -> 5. Build Android Debug APK (QA + Touch)` (o usa la opción `[4]` de `Abrir_Unity_2D_Arixu.lnk`).
3. Instala el APK con la opción `[5]` del menú rápido (`adb install -r Builds/Android/Unity2DArixu_Debug.apk`) o copia el archivo `Unity2DArixu_Debug.apk` al teléfono e instálalo directamente.

## Estructura de carpetas

```text
unity-2d-arixu/
├── Abrir_Unity_2D_Arixu.lnk        # Acceso directo local al menú rápido
├── Tools/
│   ├── Launch_Arixu_DevMenu.bat    # Menú rápido de desarrollo y pruebas
│   └── Build_Android_APK.ps1       # Script CLI para compilar e instalar APK
└── Assets/_Project/
    ├── Art/
    │   ├── Incoming/               # Suelta aquí tus imágenes reales
    │   └── Placeholders/           # 18 placeholders marcados listos para compilar
    ├── Audio/                      # Música y SFX
    ├── Prefabs/                    # 7 prefabs generados por el Editor Tool
    ├── Scenes/                     # MainMenu, GameScene, GameOver
    ├── ScriptableObjects/Levels/   # Level_01, Level_02, Level_03 + ArtRegistry
    ├── Scripts/
    │   ├── Core/                   # GameManager, ArixuDebugController, MobileRuntimeBootstrap, CameraShake2D, AspectRatioCamera2D
    │   ├── Data/                   # LevelConfig, ArtAssetRegistry
    │   ├── Editor/                 # ArixuIncomingArtImporter, ArixuProjectBuilder, ArixuAndroidBuildTools
    │   ├── Gameplay/               # SpawnerController, FallingHazard, Collectible, FlyingEnemy, SimpleParticleBurst
    │   ├── Player/                 # PlayerController2D, MobileInputBridge, BanProjectile2D, SimbaCompanion2D
    │   └── UI/                     # HUDController, TouchControlsUI, SafeAreaFitter, MainMenuController, GameOverController
    └── UI/
```
