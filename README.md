# Unity 2D Arixu (Android + PC)

Juego arcade 2D en pantalla fija inspirado en el estilo **Fernanfloo** con temática de **ImArixu** y **Simba**, optimizado para **Android** y **PC**, con 3 vidas, billetes estilo GTA VI (`$`), arsenal modular de gimnasio/pádel, 4 jefes parodia inspirados en Battle Royale y menú de Ajustes completo.

## Novedades y sistemas incluidos

- **Menú de Ajustes (`SettingsMenuController` + `AudioSettingsManager`):**
  - Accesible desde **MainMenu** y desde la **Pausa** en `GameScene`.
  - Slider de **volumen maestro** y botón **Mutear / Desmutear** guardados en `PlayerPrefs`.
  - Guía clara de **controles de PC y Android**.
- **Moneda del juego y Tienda de Estilos (Billetes estilo GTA VI `$`):**
  - Recoger billetes suma al **marcador de puntos**, al **contador de billetes de la partida** y al **banco persistente** (`BANCO`) en `PlayerPrefs`.
  - Usa tus billetes en **MainMenu** para desbloquear los estilos de ImArixu (`Mono Pádel`: `$0`, `Gym Rosa & Azul`: `$50`, `Gym Negro & Azul`: `$120`), con guardado persistente entre sesiones.
- **Tipografía nítida TextMeshPro SDF:**
  - Todas las pantallas (`MainMenu`, `HUD_Canvas`, `SettingsMenu`, `Countdown`, `GameOver`) utilizan `TextMeshProUGUI` con Font Asset SDFAA 2048×2048 (`Arixu_InterSemiBold_SDF.asset`) y `CanvasScaler` `1920×1080` (`Match 0.5`).
- **Arsenal modular (`WeaponConfig` ScriptableObjects):**
  - `Weapon_01_PalaPadel`: Pala de Pádel (rápida y equilibrada).
  - `Weapon_02_Mancuerna`: Mancuerna Doble (disparo en abanico ×2).
  - `Weapon_03_Kettlebell`: Pesa Rusa 16kg (daño 2 con arco pesado).
  - `Weapon_04_DiscoGym`: Disco Olímpico 20kg (perforante, daño 2).
  - `Weapon_05_MartilloBan`: Martillo BAN icónico (veloz, daño 2).
  - Cambia de arma con `Q` / `E`, teclas `1`–`5` o botón táctil `ARMA` en Android.
- **3 Jefes modulares parodia (`BossConfig` + `BossController2D`) con vida 10 / 20 / 30 HP:**
  - **Nivel 1 · El Aero-Bus Troll** (`10 HP`): barridos aéreos soltando oleadas de bombas.
  - **Nivel 2 · Núcleo de la Tormenta** (`20 HP`): movimiento horizontal con ráfagas violetas dirigidas.
  - **Nivel 3 · Mega-Llama Piñata** (`30 HP`): rebotes caóticos que sueltan bombas y billetes bonus al golpearla.
  - Reciben daño de forma fiable por **golpes directos con pala/arma (`Espacio`)**, **proyectiles BAN (`B`)** y **bombas desviadas con parry** (que salen disparadas hacia el jefe causando daño extra).
- **Android 2D URP + Controles Táctiles:** orientación horizontal bloqueada, `SafeAreaFitter`, `MobileInputBridge`, `TouchControlsUI` multi-touch y `ArixuAndroidBuildTools` para APK Debug y Release AAB.
- **Modo QA rápido (`ArixuDebugController`):** solo activo en Editor y *Development Builds* (`F1` panel, `F2` +50 pts, `F3` saltar nivel, `F4/F5` vidas, `F6` Game Over, `F7` God Mode, `F8` invocar jefe, `F9` dañar jefe `-5 HP`).

## Controles

| Acción | PC | Android (Táctil) |
| --- | --- | --- |
| Mover a la izquierda / derecha | `A` / `D` o `←` / `→` | Botones `Izq` / `Der` (abajo-izq) |
| Saltar | `Flecha Arriba (↑)` o `W` | Botón `Saltar` (abajo-der) |
| Golpear / Desviar bombas (Pala / Parry) | **`Espacio`** | Botón `BAN!` / Atacar (abajo-der) |
| Lanzar BAN / Arma a distancia | **`B`** | Botón `BAN!` (abajo-der) |
| Agacharse (esquivar) | `S` o `Flecha Abajo (↓)` | Botón `BAJAR` (abajo-izq) |
| Cambiar arma / Cambiar estilo desbloqueado | `Q` / `E` o `1`–`5` · `C` | Botón `ARMA` / Menú Pausa |
| Pausa / Ajustes | `P` o `Esc` | Botón `||` (arriba-der) |

## Acceso directo y pruebas rápidas

- **Escritorio:** `C:\Users\ruben\Desktop\Unity 2D Arixu.lnk`
- **En el repo:** `Abrir_Unity_2D_Arixu.lnk` → ejecuta `Tools/Launch_Arixu_DevMenu.bat` (abrir Unity, `Art/Incoming`, compilar APK Debug, instalar por USB/ADB y ver Git).
- **En Unity:** ejecuta `Tools -> Arixu -> 2. Build Base Project (Prefabs + Levels + Scenes)` y pulsa **Play** en **Game** o **Simulator** (móvil horizontal).
