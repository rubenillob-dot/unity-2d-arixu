# Auditoría Completa de Balance — Unity 2D Arixu

> Auditoría técnica y cuantitativa basada en los scripts y ScriptableObjects actuales del proyecto (`PlayerController2D`, `BanProjectile2D`, `PadelSwingHitbox2D`, `BossController2D`, `GameManager`, `SpawnerController`, `WeaponConfig`, `BossConfig`, `LevelConfig` y `CharacterSkinConfig`).

---

## 1. Resumen Ejecutivo

El bucle arcade central de **Unity 2D Arixu** es muy ágil, responsivo y divertido (movimiento veloz, salto con coyote time + jump buffer, parry de bombas con homing al jefe y ahora el lanzamiento giratorio del **Martillo BAN** con 5 HP de daño).

Sin embargo, el análisis matemático de todos los sistemas revela **3 desequilibrios prioritarios** y **4 oportunidades de pulido**:

| Prioridad | Área | Hallazgo Principal | Impacto |
|---|---|---|---|
| **Crítica** | Progresión de Niveles | Las metas acumuladas (`120 / 380 / 750`) no descuentan los `+200` y `+350` pts de los Jefes 1 y 2 → **los Jefes 2 y 3 aparecen casi al instante** tras superar el nivel anterior. | Alto |
| **Alta** | Balance de Arsenal vs BAN | Con el Martillo BAN en **5 HP** (`4.35 DPS`), supera entre **2.9× y 3.7×** al resto de armas (`1.18–1.48 DPS`). Además `unlockAllWeaponsForTesting = true` anula los costes de armas. | Medio-Alto |
| **Alta** | Jefes (TTK y Enrage) | El Jefe 1 (`10 HP`) cae en **2 martillos (~2.0 s)** y **nunca activa su fase Enrage** (`10 → 5 (50%) → 0`, umbral en `40%`). Además recibe daño durante su animación de entrada. | Medio-Alto |
| **Media** | Economía de Billetes | Una sola partida completa genera `~$290–$375`, mientras que desbloquear todas las skins cuesta `$170` (`$50 + $120`). | Medio |
| **Media** | Parry en Jefe 2 | Los rayos de `StormCore` (`BossProjectile2D`) se destruyen al hacer parry, pero no rebotan para dañar al jefe (a diferencia de las bombas del Jefe 1 y 3). | Medio |
| **Baja** | Contenido Huérfano | Existen `Level_04_FinalMecha.asset` y `Boss_04_MechaTitan.asset`, pero la campaña activa solo carga los niveles 1–3. | Bajo |
| **Baja** | Asimetría PC / Android | El botón táctil `BAN!` dispara melee/parry y proyectil BAN a la vez; en PC son independientes (`ESPACIO` y `B`). | Bajo |

---

## 2. Balance de Combate y Arsenal del Jugador

### 2.1 Comparativa de Armas y Acciones

| Arma / Acción | Control | Daño | Cooldown | DPS Teórico | Vel. (u/s) | Giro (°/s) | Gravedad | Especial | Coste ($) |
|---|---|---:|---:|---:|---:|---:|---:|---|---:|
| **Martillo BAN** *(Por defecto)* | `B` / `BAN!` | **5 HP** | 1.15 s | **4.35 HP/s** | 7.8 | 540°/s | 3.2 | Arco parabólico + auto-apuntado a Jefe/Heli | $0 |
| **Pala de Pádel** *(Lanzada)* | `B` (Q/E) | 1 HP | 0.85 s | 1.18 HP/s | 14.0 | 540°/s | 0.0 | Disparo recto rápido | $0 |
| **Mancuerna Doble** | `B` (Q/E) | 1 × 2 HP | 1.10 s | 0.91–1.82 HP/s | 12.8 | 680°/s | 0.0 | Abanico doble (16°) | $25\* |
| **Pesa Rusa 16kg** | `B` (Q/E) | 2 HP | 1.35 s | 1.48 HP/s | 14.5 | 420°/s | 4.5 | Arco pesado | $50\* |
| **Disco Olímpico 20kg** | `B` (Q/E) | 2 HP | 1.50 s | 1.33 HP/s | 12.5 | 760°/s | 0.0 | Perforante (`piercing`, salvo jefes) | $80\* |
| **Golpe Pala / Parry** | `ESPACIO` | 1 HP | 0.42 s | 2.38 HP/s | Radio 2.15u | — | — | Devuelve bombas → **2 HP** al Jefe + 25 pts + $5 | Gratis |

\* *Actualmente `PlayerController2D.unlockAllWeaponsForTesting` está en `true`, por lo que todas las armas están desbloqueadas desde el inicio.*

### 2.2 Diagnóstico y Recomendaciones
1. **Diferenciar roles del Martillo BAN frente al resto del arsenal:**
   - Ahora mismo no hay incentivo numérico para cambiar de arma con `Q`/`E`, ya que el Martillo BAN hace 5× el daño de la pala y 2.5× el daño de la pesa rusa/disco con un cooldown similar (`1.15s`).
   - **Propuesta recomendada:**
     - **Si quieres mantener `damage = 5` en el Martillo BAN** (súper satisfactorio): aumenta su cooldown a `1.85s – 2.20s` (baja su DPS a `2.27–2.70 HP/s`) y ajusta las demás armas para tener nichos claros:
       - *Pala de Pádel*: `damage = 1`, `cooldown = 0.55s` (anti-bombas/helicópteros rápido).
       - *Mancuerna Doble*: `damage = 1 × 2`, `cooldown = 0.90s` (control aéreo amplio).
       - *Pesa Rusa 16kg*: `damage = 3`, `cooldown = 1.25s` (daño medio-alto con arco).
       - *Disco Olímpico 20kg*: `damage = 3`, `cooldown = 1.35s`, `piercing = true` (limpia oleadas completas).
2. **Desacoplar daño melee de la pala (ya aplicado):**
   - `PlayerController2D.meleeSwingDamage = 1` evita que el barrido rápido de `ESPACIO` (`0.42s` CD) herede los `5 HP` del Martillo BAN (lo que daría `11.9 DPS` descontrolados).

---

## 3. Balance de Jefes y TTK (Time-To-Kill)

| Nivel | Jefe | HP | Patrón | Vel. (Normal → Enrage) | Cadencia (Normal → Enrage) | Umbral Enrage | Martillos BAN (5 HP) | TTK mínimo (BAN) | Parries (2 HP) | Recompensa Base (+Lluvia) |
|---|---|---:|---|---|---|---|---:|---:|---:|---|
| 1 | **El Aero-Bus Troll** | 10 | 2 → 3 bombas verticales | 3.8 → 5.0 u/s | 1.55 → 1.12 s | ≤ 4 HP (40%) | **2** | **~2.0 s** | 5 | +200 pts, +$25 (+$20) |
| 2 | **Núcleo de la Tormenta** | 20 | 3 → 5 rayos dirigidos | 4.3 → 5.7 u/s | 1.45 → 1.04 s | ≤ 8 HP (40%) | **4** | **~4.3 s** | 10\* | +350 pts, +$45 (+$20) |
| 3 | **Mega-Llama Piñata** | 30 | 2 → 3 bombas + billetes | 4.8 → 6.3 u/s | 1.30 → 0.94 s | ≤ 12 HP (40%) | **6** | **~6.6 s** | 15 | +500 pts, +$75 (+$20+) |

### 3.1 Hallazgos Clave
1. **Fase Enrage invisible en el Nivel 1:**
   - Con `10 HP` y golpes de `5 HP`, la vida del Aero-Bus pasa de `10 → 5 (50%) → 0`. Como `50% > 40%` (`enrageHealthPercent = 0.4`), **el Jefe 1 nunca llega a enfurecerse** si se usa el Martillo BAN.
   - *Ajuste rápido:* Subir `enrageHealthPercent` del Jefe 1 a `0.55` (así se enfurece justo tras el 1er martillo en 5/10 HP), o escalar vida de jefes a **`15 / 25 / 40 HP`** (3 / 5 / 8 martillos) si buscas combates de 6–15 segundos.
2. **Vulnerabilidad durante la entrada (`isEntering`):**
   - `BossController2D.TakeDamage()` acepta golpes mientras el jefe todavía está entrando desde el borde izquierdo (`isEntering == true`). Un jugador rápido puede quitarle 5 HP (50% del Jefe 1) antes de que empiece su patrón de ataque.
   - *Ajuste recomendado:* Ignorar daño (o aplicar daño reducido) mientras `isEntering == true`.
3. **Asimetría de Parry en el Jefe 2 (`StormCore`):**
   - Las bombas de los Jefes 1 y 3 (`FallingHazard`) rebotan automáticamente hacia el jefe infligiendo **2 HP** al hacer parry con `ESPACIO`.
   - En cambio, los rayos del Jefe 2 (`BossProjectile2D.ParryBySwing()`) solo se destruyen y dan `+15 pts`, sin devolver daño al jefe.
   - *Ajuste recomendado:* Permitir que los rayos parreados también salgan reflejados hacia `BossController2D.ActiveBoss` por `1–2 HP`.

---

## 4. Curva de Niveles, Progresión y Spawning

### 4.1 Tabla de Parámetros por Nivel

| Nivel | Nombre | Meta (`targetScoreToAdvance`) | Puntos al entrar (desde nivel previo) | Delta real a farmear | Spawn Interval | Vel. Peligro | Vel. Billete | Helis (máx / drop) | Pesos (Bill / Haz / Heli / Heart) | Puntos (Bill / Haz / Heli) |
|---|---|---:|---:|---:|---|---:|---:|---|---|---|
| 1 | Directo Tranquilo | 120 | 0 | **120 pts** (~25–35 s) | 1.15 → 0.72 s | 4.3 u/s | 3.2 u/s | 1 / No | 48 / 36 / 12 / 8 | 10 / 15 / 30 |
| 2 | Chat Descontrolado | 380 | **~320–380** | **0–60 pts** (~1–8 s) | 0.92 → 0.54 s | 5.4 u/s | 3.8 u/s | 2 / Sí | 42 / 42 / 18 / 9 | 15 / 20 / 40 |
| 3 | Caos Total en Stream | 750 | **~730–790** | **0–20 pts** (~1–3 s) | 0.76 → 0.42 s | 6.4 u/s | 4.3 u/s | 3 / Sí | 38 / 46 / 24 / 10 | 20 / 25 / 50 |

### 4.2 Bug de Ritmo Detectado en `GameManager.AddScore()`
- `GameManager` compara `CurrentScore >= cfg.targetScoreToAdvance` usando la **puntuación acumulada global** de la partida.
- Al vencer al Jefe 1 (`+200 pts` + billetes), el jugador ya entra al Nivel 2 con `~340–380 pts`, cuando la meta del Nivel 2 es `380 pts`.
- Al vencer al Jefe 2 (`+350 pts` + billetes), el jugador entra al Nivel 3 con `~730–790 pts`, cuando la meta del Nivel 3 es `750 pts`.
- Además, si se accede a Nivel 2 o 3 desde el **Selector de Niveles** (`MainMenu`), el jugador empieza en `0 pts` y debe farmear `380` o `750` puntos completos.
- **Solución recomendada:** Cambiar la condición de avance a **puntos ganados dentro del nivel actual** (`CurrentScore - currentLevelStartScore >= targetScoreToAdvance`), con metas sugeridas:
  - **Nivel 1:** `120 pts` (~25 s)
  - **Nivel 2:** `220 pts` (~30 s)
  - **Nivel 3:** `320 pts` (~35 s)

---

## 5. Movilidad, Supervivencia y Experiencia de Juego

- **Movilidad del Jugador (`PlayerController2D`):**
  - Velocidad horizontal `9.0 u/s` en una arena visible de `15.64 u` → cruce completo en `1.74 s`. Aceleración `75` / deceleración `85` → respuesta arcade instantánea.
  - Salto (`jumpForce = 13`, `gravityScale = 3.2`, altura ~`2.69 u`) con `coyoteTime = 0.10 s`, `jumpBufferTime = 0.12 s` y recorte al soltar (`×0.55`). Muy bien calibrado.
  - **Agacharse (`Crouch`):** Reduce hitbox vertical al `55%` y velocidad al `55%`. Como la mayoría de peligros caen en vertical, su utilidad principal es esquivar rayos laterales bajos del Jefe 2 o helicópteros bajos (`minY = 0.6`).
- **Supervivencia y Curación:**
  - `3 vidas`, invulnerabilidad de `1.5 s` tras golpe + `0.15–0.22 s` de gracia tras parry.
  - Durante peleas de jefe, `SpawnerController` genera un pickup cada `4.2 s` con **45% de probabilidad de corazón** si el jugador tiene menos de 3 vidas. Es generoso y evita frustración en pantalla táctil; si se busca mayor tensión en Nivel 3, puede bajarse a `25–30%`.
- **Compañero Simba (`SimbaCompanion2D`):**
  - Sigue al jugador a `1.85 u` y recoge billetes/monedas automáticamente. Funciona muy bien como incentivo de posicionamiento y premio visual sin romper el reto.

---

## 6. Economía de Billetes ($) y Tienda de Vestimentas

| Artículo | Tipo | Coste | Estado Actual |
|---|---|---:|---|
| Mono Pádel | Skin 1 | $0 | Desbloqueado por defecto |
| Gym Rosa & Azul | Skin 2 | $50 | Desbloqueable en Tienda (MainMenu) |
| Gym Negro & Azul | Skin 3 | $120 | Desbloqueable en Tienda (MainMenu) |
| **Total Tienda Skins** | — | **$170** | — |

- **Flujo estimado por partida completa (Niveles 1–3):**
  - Nivel 1 (oleada + Jefe 1 + lluvia): `~$95` → desbloquea **Gym Rosa ($50)** tras una sola fase 1.
  - Nivel 2 (oleada + Jefe 2 + lluvia): `~$80–120`.
  - Nivel 3 (oleada + Jefe 3 + piñata + lluvia): `~$115–160`.
  - **Total run completa:** **`$290 – $375`** (≈ **2×** el coste total de toda la tienda).
- **Recomendación:** Excelente para partidas demo o casuales rápidas. Si deseas mayor rejugabilidad (3–5 partidas para completar colección), ajusta los precios a `$75 / $180` o habilita la compra de las armas de gimnasio (`$25 / $50 / $80`) desactivando `unlockAllWeaponsForTesting` y añadiendo un selector/tienda de armas en `MainMenu`.

---

## 7. Checklist de Acciones Sugeridas (Orden de Mayor Impacto)

1. **[Prioridad 1 — Progresión]** Evaluar `targetScoreToAdvance` por puntos ganados dentro del nivel (`CurrentScore - currentLevelStartScore`) para que los Niveles 2 y 3 tengan sus oleadas completas antes del jefe.
2. **[Prioridad 2 — Jefes]** Proteger al jefe durante `isEntering`, subir `enrageHealthPercent` del Jefe 1 a `0.55` (o ajustar HP de jefes a `15 / 25 / 40`) y permitir que el parry de `BossProjectile2D` refleje daño al Jefe 2.
3. **[Prioridad 3 — Arsenal]** Ajustar cooldown del Martillo BAN (`1.8s–2.0s`) o potenciar las armas de gimnasio (`Q/E`) para que todo el arsenal tenga propósito táctico junto al BAN de 5 HP.
4. **[Prioridad 4 — Limpieza Técnica]** Integrar o archivar `Level_04_FinalMecha` / `Boss_04_MechaTitan`, y actualizar los avisos menores de Unity 6.7 (`FindAnyObjectByType` y `AndroidApiLevel26`).
