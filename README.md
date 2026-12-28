# Unity 2D Arixu

Juego arcade 2D en pantalla fija inspirado en el estilo **Fernanfloo** (esquivar peligros, atacar enemigos voladores lanzando **BAN**, recoger monedas, gestionar 3 vidas y superar niveles progresivos) con temática de **ImArixu** y **Simba**.

## Características principales

- **Pantalla fija 16:9 (1920x1080)** con escalado limpio de cámara 2D (`AspectRatioCamera2D`) y HUD adaptable (`CanvasScaler`).
- **3 vidas** (corazones), **puntuación** y **récord persistente** guardado en `PlayerPrefs`.
- **Niveles progresivos** configurables mediante `ScriptableObject` (`LevelConfig`): cambian fondo, tintes, velocidad de caída, frecuencia de spawn y comportamiento de helicópteros/enemigos voladores.
- **Jugador completo (`PlayerController2D`)**: movimiento horizontal ágil, salto con *coyote time* y *jump buffer*, invulnerabilidad temporal con parpadeo tras recibir daño, y ataque especial (**lanzar BAN**) con *cooldown* visible en el HUD.
- **Compañero Simba (`SimbaCompanion2D`)**: sigue a ImArixu con animación suave y puede recoger monedas cercanas.
- **Automatización en el Editor (`Tools -> Arixu`)**:
  - `Tools/Arixu/1. Sync Incoming Art`: escanea `Assets/_Project/Art/Incoming/`, configura los sprites automáticamente y actualiza los prefabs sin romper referencias.
  - `Tools/Arixu/2. Build Base Project (Prefabs + Levels + Scenes)`: genera los 3 niveles `LevelConfig`, todos los prefabs y las 3 escenas (`MainMenu`, `GameScene`, `GameOver`) ya conectadas y listas para pulsar **Play**.

## Estructura de carpetas

```text
Assets/_Project/
├── Art/
│   ├── Incoming/         # Suelta aquí tus sprites finales (ImArixu, Simba, ban, helicóptero, etc.)
│   └── Placeholders/     # Placeholders claramente marcados listos para jugar desde el minuto 1
├── Audio/                # Espacio preparado para música y efectos de sonido (SFX)
├── Prefabs/              # Prefabs generados/conectados por el Editor Tool
├── Scenes/               # MainMenu.unity, GameScene.unity, GameOver.unity
├── ScriptableObjects/
│   └── Levels/           # LevelConfig por nivel (Level_01, Level_02, Level_03)
├── Scripts/
│   ├── Core/             # GameManager, CameraShake2D, AspectRatioCamera2D, GameTagsAndLayers
│   ├── Data/             # LevelConfig, ArtAssetRegistry
│   ├── Editor/           # ArixuIncomingArtImporter, ArixuProjectBuilder
│   ├── Gameplay/         # SpawnerController, FallingHazard, Collectible, FlyingEnemy, SimpleParticleBurst
│   ├── Player/           # PlayerController2D, BanProjectile2D, SimbaCompanion2D
│   └── UI/               # HUDController, MainMenuController, GameOverController
└── UI/                   # Recursos y layouts de interfaz
```

## Cómo empezar en Unity

1. Abre **Unity Hub** y añade esta carpeta (`unity-2d-arixu`) con **Unity 2022.3 LTS** o **Unity 6** (2D URP).
2. Espera a que Unity importe los paquetes y compile los scripts.
3. *(Opcional)* Coloca tus imágenes (`.png`/`.jpg`) en `Assets/_Project/Art/Incoming/` usando nombres descriptivos (ej. `arixu.png`, `simba.png`, `ban.png`, `helicoptero.png`, `corazon.png`, `moneda.png`, `fondo1.png`, `fondo2.png`, `fondo3.png`).
4. En la barra superior de Unity ejecuta:
   - `Tools -> Arixu -> 2. Build Base Project (Prefabs + Levels + Scenes)`
5. Se abrirá `GameScene.unity` lista para pulsar **Play** (o abre `MainMenu.unity` para empezar desde el menú principal).

> Si añades o cambias imágenes más adelante en `Assets/_Project/Art/Incoming/`, ejecuta `Tools -> Arixu -> 1. Sync Incoming Art` y tus prefabs/niveles se actualizarán sin perder referencias.

## Controles por defecto

| Acción | Teclas |
| --- | --- |
| Mover izquierda / derecha | `A` / `D` o `←` / `→` |
| Saltar | `Espacio`, `W` o `↑` |
| Lanzar BAN (ataque especial) | `J`, `K`, `Z`, `X`, `Shift Izq` o `Click Izquierdo` |
| Pausar | `P` o `Esc` |

## Licencia / Créditos

Proyecto temático de **ImArixu** desarrollado en Unity 2D sin dependencias externas de pago.
