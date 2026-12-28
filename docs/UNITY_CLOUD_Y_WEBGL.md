# Guía: Vincular "Unity 2D Arixu" con Unity Cloud y compartir avances WebGL

Esta guía te permite conectar tu proyecto local con el **Panel / Dashboard de Unity (Unity Cloud)** y compartir avances en web (**Unity Play** o **itch.io**) manteniendo **Android como plataforma principal** y **GitHub como repositorio Git** sin mezclar carpetas ni filtrar credenciales.

---

## 1. Vincular el Project ID con Unity Cloud (Dashboard)

### Paso A — Iniciar sesión en Unity Hub
1. Abre **Unity Hub** e inicia sesión con tu cuenta de Unity (icono de perfil arriba a la izquierda -> **Sign in**).
2. Comprueba que la carpeta `C:\Users\ruben\Documents\Ari\unity-2d-arixu` esté añadida en **Projects** y ábrela con **Unity 2022.3 LTS** o **Unity 6**.
   - Si el Editor te pide iniciar sesión al abrir **Services**, inicia sesión en **Unity Hub** primero y pulsa **Refresh** en el Editor.

### Paso B — Enlazar el proyecto en el Editor
1. En Unity abre: **`Edit -> Project Settings -> Services`** (en Unity 6 también aparece en el menú superior **Services -> General Settings**).
2. Selecciona tu **Organization** (tu cuenta personal de Unity).
3. Elige una de estas dos opciones:
   - **Opción 1 (más rápida):** Haz clic en **`Create project ID`** — Unity crea el proyecto `"Unity 2D Arixu"` automáticamente en tu Unity Cloud Dashboard y rellena el `cloudProjectId` en `ProjectSettings/ProjectSettings.asset`.
   - **Opción 2 (si ya creaste el proyecto en la web):** Haz clic en **`Use an existing Unity project ID`**, selecciona tu **Organization** y tu proyecto en la lista, y pulsa **`Link project ID`**.
4. **Recomendación sobre Control de Versiones:** como ya usas **GitHub**, **NO actives Unity Version Control (Plastic SCM)** en este proyecto para evitar conflictos entre Git y Plastic.

---

## 2. Mantener Android como principal y exportar WebGL aparte

Las salidas están separadas en carpetas independientes (ambas ignoradas por `.gitignore`):
- **Android (target principal):** `Builds/Android/Unity2DArixu_Debug.apk` y `Builds/Android/Unity2DArixu_Release.aab`
  - Menú Unity: `Tools -> Arixu -> Build -> 5. Build Android Debug APK` / `6. Build Android Release AAB`
  - Acceso directo escritorio (`Unity 2D Arixu.lnk`): opciones `[4]` y `[5]`.
- **WebGL (avances para compartir en navegador / Unity Play):** `Builds/WebGL/Site/` y `Builds/WebGL/Unity2DArixu_WebGL.zip`
  - Menú Unity: `Tools -> Arixu -> Build -> 7. Build WebGL Preview (Builds/WebGL - Sin tocar Android)`
    - Compila WebGL con `Gzip + Decompression Fallback` (compatible con Unity Play e itch.io), genera el `.zip` y **restaura automáticamente tu target activo a Android** al terminar.
  - Acceso directo escritorio (`Unity 2D Arixu.lnk`): opción `[7]` (compila WebGL y abre una vista previa local en `http://localhost:8080`).

### Compartir el avance en Unity Play
1. Instala el módulo **WebGL Build Support** en Unity Hub (en tu versión de Unity -> *Add Modules*).
2. *(Opcional, para subir en 1 clic desde Unity)* Instala **WebGL Publisher** (`Window -> Package Manager -> Unity Registry -> WebGL Publisher`) y usa `Publish -> WebGL Project` apuntando a `Builds/WebGL/Site`.
3. *(Alternativa sin paquetes extra)* Sube directamente `Builds/WebGL/Unity2DArixu_WebGL.zip` a **itch.io** (HTML5) o usa **WebGL Publisher** hacia **Unity Play**.

---

## 3. Seguridad y GitHub

`.gitignore` excluye automáticamente:
- `Library/`, `Temp/`, `Obj/`, `Builds/` (tanto `Builds/Android/` como `Builds/WebGL/`), `Logs/`, `UserSettings/`
- Temporales de Unity Cloud / Plastic / Collab (`.plastic/`, `collab-backup/`)
- Credenciales y claves de firma (`.env`, `*.token`, `*.keystore`, `*.jks`, `google-services.json`, `*service-account*.json`)

> `ProjectSettings/ProjectSettings.asset` solo guarda el `cloudProjectId` (identificador de proyecto, no contraseñas ni tokens de sesión), por lo que es seguro mantenerlo en Git cuando Unity lo genere tras enlazar el proyecto.
