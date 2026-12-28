using System.Collections.Generic;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Controla el spawneo dinámico por encima y laterales de la cámara 2D fija,
    /// escalando dificultad, velocidades, pesos de aparición y aspecto visual según el LevelConfig activo.
    /// </summary>
    public class SpawnerController : MonoBehaviour
    {
        [Header("Prefabs de Gameplay")]
        [SerializeField] private Collectible coinPrefab;
        [SerializeField] private FallingHazard fallingHazardPrefab;
        [SerializeField] private FlyingEnemy flyingEnemyPrefab;
        [SerializeField] private Collectible heartPickupPrefab;

        [Header("Sistema de Jefes Modulares")]
        [SerializeField] private BossController2D bossPrefab;
        [SerializeField] private BossProjectile2D bossProjectilePrefab;

        [Header("Pluses (Power-Ups) y Drops de Armas Aleatorios")]
        [SerializeField] private PowerUpPickup powerUpPickupPrefab;
        [SerializeField] private List<PowerUpData> availablePowerUps = new List<PowerUpData>();
        [SerializeField] private WeaponDropPickup weaponDropPrefab;
        [SerializeField] private List<WeaponConfig> randomWeaponDrops = new List<WeaponConfig>();
        [Tooltip("Si está activo, evita soltar exactamente la misma arma que ImArixu lleva equipada (si hay otras opciones).")]
        [SerializeField] private bool avoidRepeatingEquippedWeapon = true;
        [SerializeField, Range(3f, 25f)] private float minSecondsBetweenPowerUps = 8.5f;
        [SerializeField, Range(4f, 30f)] private float minSecondsBetweenWeaponDrops = 11.0f;

        [Header("Referencias de Escena (para cambiar fondo y suelo por nivel)")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer groundRenderer;
        [SerializeField] private AudioSource musicSource;

        [Header("Ajustes de Zona de Spawn")]
        [SerializeField] private float topSpawnOffsetY = 1.15f;
        [SerializeField] private float horizontalPadding = 0.9f;
        [SerializeField] private float sideSpawnOffsetX = 1.4f;

        private Camera mainCamera;
        private float spawnTimer;
        private float powerUpCooldownTimer = 3.5f;
        private float weaponDropCooldownTimer = 5.0f;
        private LevelConfig activeConfig;
        private PlayerController2D cachedPlayer;

        private void Awake()
        {
            mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelChanged += HandleLevelChanged;
                GameManager.Instance.OnBossEncounterStarted += HandleBossEncounterStarted;
                ApplyLevelConfig(GameManager.Instance.CurrentLevelConfig);
            }
        }

        private void Start()
        {
            // En caso de que GameManager se haya inicializado en Awake después de OnEnable
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelChanged -= HandleLevelChanged;
                GameManager.Instance.OnLevelChanged += HandleLevelChanged;
                GameManager.Instance.OnBossEncounterStarted -= HandleBossEncounterStarted;
                GameManager.Instance.OnBossEncounterStarted += HandleBossEncounterStarted;
                ApplyLevelConfig(GameManager.Instance.CurrentLevelConfig);
            }

            spawnTimer = 0.6f;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelChanged -= HandleLevelChanged;
                GameManager.Instance.OnBossEncounterStarted -= HandleBossEncounterStarted;
            }
        }

        private void HandleBossEncounterStarted(BossConfig bossConfig)
        {
            if (bossPrefab == null || bossConfig == null) return;

            ClearActiveSpawnedObjects();
            BossController2D boss = Instantiate(bossPrefab, new Vector3(0f, 6.8f, 0f), Quaternion.identity);
            float endlessScale = GameManager.Instance != null ? GameManager.Instance.EndlessDifficultyMultiplier : 1f;
            boss.Initialize(bossConfig, fallingHazardPrefab, bossProjectilePrefab, coinPrefab, endlessScale);
            spawnTimer = 3.5f;
        }

        private void HandleLevelChanged(int displayLevel, LevelConfig config)
        {
            ClearActiveSpawnedObjects();
            ApplyLevelConfig(config);
            spawnTimer = 0.75f;
        }

        private void ApplyLevelConfig(LevelConfig config)
        {
            activeConfig = config;
            if (activeConfig == null) return;

            if (backgroundRenderer != null)
            {
                if (activeConfig.backgroundSprite != null)
                {
                    backgroundRenderer.sprite = activeConfig.backgroundSprite;
                }
                backgroundRenderer.color = activeConfig.backgroundTint;

                BackgroundFitter2D fitter = backgroundRenderer.GetComponent<BackgroundFitter2D>();
                if (fitter != null) fitter.FitNow();
            }

            if (groundRenderer != null)
            {
                groundRenderer.color = activeConfig.groundTint;
            }

            if (musicSource != null && activeConfig.levelMusic != null && musicSource.clip != activeConfig.levelMusic)
            {
                musicSource.clip = activeConfig.levelMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning)
            {
                return;
            }

            if (powerUpCooldownTimer > 0f) powerUpCooldownTimer = Mathf.Max(0f, powerUpCooldownTimer - Time.deltaTime);
            if (weaponDropCooldownTimer > 0f) weaponDropCooldownTimer = Mathf.Max(0f, weaponDropCooldownTimer - Time.deltaTime);

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                // Durante un jefe, soltamos apoyos ocasionales: curaciones, power-ups, armas o billetes
                if (GameManager.Instance != null && GameManager.Instance.IsBossFightActive)
                {
                    float roll = Random.value;
                    if (heartPickupPrefab != null && GameManager.Instance.CurrentLives < GameManager.Instance.MaxLives && roll < 0.40f)
                    {
                        SpawnHeartPickup();
                    }
                    else if (CanSpawnPowerUp() && roll < 0.58f)
                    {
                        SpawnRandomPowerUp();
                    }
                    else if (CanSpawnWeaponDrop() && roll < 0.72f)
                    {
                        SpawnRandomWeaponDrop();
                    }
                    else if (coinPrefab != null)
                    {
                        SpawnCoin();
                    }
                    spawnTimer = 4.0f;
                }
                else
                {
                    SpawnWeightedEntity();
                    spawnTimer = ComputeNextSpawnInterval();
                }
            }
        }

        private float ComputeNextSpawnInterval()
        {
            float baseInterval = activeConfig != null ? activeConfig.spawnInterval : 1.1f;
            float minInterval = activeConfig != null ? activeConfig.minSpawnInterval : 0.55f;
            float progress = GameManager.Instance != null ? GameManager.Instance.GetLevelProgressNormalized() : 0f;
            float endlessScale = GameManager.Instance != null ? GameManager.Instance.EndlessDifficultyMultiplier : 1f;

            float interval = Mathf.Lerp(baseInterval, minInterval, progress) / endlessScale;
            return Mathf.Max(0.22f, interval * Random.Range(0.85f, 1.15f));
        }

        private void SpawnWeightedEntity()
        {
            float coinW = activeConfig != null ? activeConfig.coinWeight : 45f;
            float hazardW = activeConfig != null ? activeConfig.hazardWeight : 40f;
            float flyingW = activeConfig != null ? activeConfig.flyingEnemyWeight : 12f;
            float heartW = activeConfig != null ? activeConfig.heartPickupWeight : 8f;
            float powerUpW = activeConfig != null ? activeConfig.powerUpWeight : 6f;
            float weaponW = activeConfig != null ? activeConfig.weaponDropWeight : 4.5f;

            // Solo spawnear vida extra si el jugador ha perdido al menos una vida
            bool canSpawnHeart = heartPickupPrefab != null
                && GameManager.Instance != null
                && GameManager.Instance.CurrentLives < GameManager.Instance.MaxLives;
            if (!canSpawnHeart) heartW = 0f;

            if (!CanSpawnPowerUp()) powerUpW = 0f;
            if (!CanSpawnWeaponDrop()) weaponW = 0f;

            // Respetar el máximo de helicópteros simultáneos en pantalla
            int maxFlying = activeConfig != null ? activeConfig.maxActiveFlyingEnemies : 1;
            if (flyingEnemyPrefab == null || FlyingEnemy.ActiveCount >= maxFlying)
            {
                flyingW = 0f;
            }

            if (coinPrefab == null) coinW = 0f;
            if (fallingHazardPrefab == null) hazardW = 0f;

            float totalWeight = coinW + hazardW + flyingW + heartW + powerUpW + weaponW;
            if (totalWeight <= 0f) return;

            float roll = Random.Range(0f, totalWeight);

            if (roll < coinW)
            {
                SpawnCoin();
                return;
            }
            roll -= coinW;

            if (roll < hazardW)
            {
                SpawnHazard();
                return;
            }
            roll -= hazardW;

            if (roll < flyingW)
            {
                SpawnFlyingEnemy();
                return;
            }
            roll -= flyingW;

            if (roll < heartW)
            {
                SpawnHeartPickup();
                return;
            }
            roll -= heartW;

            if (roll < powerUpW)
            {
                SpawnRandomPowerUp();
                return;
            }

            SpawnRandomWeaponDrop();
        }

        private bool CanSpawnPowerUp()
        {
            return powerUpCooldownTimer <= 0f
                && powerUpPickupPrefab != null
                && availablePowerUps != null
                && availablePowerUps.Count > 0;
        }

        private bool CanSpawnWeaponDrop()
        {
            return weaponDropCooldownTimer <= 0f
                && weaponDropPrefab != null
                && randomWeaponDrops != null
                && randomWeaponDrops.Count > 0;
        }

        private void SpawnRandomPowerUp()
        {
            PowerUpData chosen = PickWeightedPowerUp();
            if (chosen == null || powerUpPickupPrefab == null) return;

            Vector3 pos = GetRandomTopSpawnPosition();
            PowerUpPickup pickup = Instantiate(powerUpPickupPrefab, pos, Quaternion.identity);
            float speed = activeConfig != null ? activeConfig.collectibleFallSpeed * 0.86f : 2.8f;
            pickup.Configure(chosen, speed);
            powerUpCooldownTimer = minSecondsBetweenPowerUps;
        }

        private PowerUpData PickWeightedPowerUp()
        {
            if (availablePowerUps == null || availablePowerUps.Count == 0) return null;

            float total = 0f;
            for (int i = 0; i < availablePowerUps.Count; i++)
            {
                if (availablePowerUps[i] != null) total += Mathf.Max(0.05f, availablePowerUps[i].spawnWeight);
            }
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            for (int i = 0; i < availablePowerUps.Count; i++)
            {
                PowerUpData item = availablePowerUps[i];
                if (item == null) continue;
                roll -= Mathf.Max(0.05f, item.spawnWeight);
                if (roll <= 0f) return item;
            }
            return availablePowerUps[availablePowerUps.Count - 1];
        }

        private void SpawnRandomWeaponDrop()
        {
            WeaponConfig chosen = PickWeightedWeaponDrop();
            if (chosen == null || weaponDropPrefab == null) return;

            Vector3 pos = GetRandomTopSpawnPosition();
            WeaponDropPickup drop = Instantiate(weaponDropPrefab, pos, Quaternion.identity);
            float speed = activeConfig != null ? activeConfig.collectibleFallSpeed * 0.82f : 2.65f;
            drop.Configure(chosen, speed);
            weaponDropCooldownTimer = minSecondsBetweenWeaponDrops;
        }

        private WeaponConfig PickWeightedWeaponDrop()
        {
            if (randomWeaponDrops == null || randomWeaponDrops.Count == 0) return null;

            if (cachedPlayer == null)
            {
#if UNITY_6000_0_OR_NEWER
                cachedPlayer = FindAnyObjectByType<PlayerController2D>();
#else
                cachedPlayer = FindObjectOfType<PlayerController2D>();
#endif
            }

            WeaponConfig equipped = cachedPlayer != null ? cachedPlayer.CurrentWeapon : null;
            var candidates = new List<WeaponConfig>(randomWeaponDrops.Count);
            for (int i = 0; i < randomWeaponDrops.Count; i++)
            {
                WeaponConfig w = randomWeaponDrops[i];
                if (w == null || !w.includeInRandomDrops) continue;
                if (avoidRepeatingEquippedWeapon && w == equipped) continue;
                candidates.Add(w);
            }

            // Si todas estaban filtradas (solo había 1 arma), permitimos el pool completo
            if (candidates.Count == 0)
            {
                for (int i = 0; i < randomWeaponDrops.Count; i++)
                {
                    WeaponConfig w = randomWeaponDrops[i];
                    if (w != null && w.includeInRandomDrops) candidates.Add(w);
                }
            }

            float total = 0f;
            for (int i = 0; i < candidates.Count; i++) total += Mathf.Max(0.1f, candidates[i].dropWeight);
            if (total <= 0f) return null;

            float roll = Random.Range(0f, total);
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= Mathf.Max(0.1f, candidates[i].dropWeight);
                if (roll <= 0f) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        private void SpawnCoin()
        {
            Vector3 pos = GetRandomTopSpawnPosition();
            Collectible coin = Instantiate(coinPrefab, pos, Quaternion.identity);
            float endlessScale = GameManager.Instance != null ? GameManager.Instance.EndlessDifficultyMultiplier : 1f;
            float speed = (activeConfig != null ? activeConfig.collectibleFallSpeed : 3.4f) * endlessScale;
            int points = activeConfig != null ? activeConfig.coinPoints : 10;
            int bills = activeConfig != null ? activeConfig.billValue : 5;
            coin.Configure(speed, points, bills);
        }

        private void SpawnHeartPickup()
        {
            Vector3 pos = GetRandomTopSpawnPosition();
            Collectible heart = Instantiate(heartPickupPrefab, pos, Quaternion.identity);
            float speed = activeConfig != null ? activeConfig.collectibleFallSpeed * 0.9f : 3.0f;
            heart.Configure(speed, 25);
        }

        private void SpawnHazard()
        {
            Vector3 pos = GetRandomTopSpawnPosition();
            FallingHazard hazard = Instantiate(fallingHazardPrefab, pos, Quaternion.identity);
            float endlessScale = GameManager.Instance != null ? GameManager.Instance.EndlessDifficultyMultiplier : 1f;
            float speed = (activeConfig != null ? activeConfig.hazardFallSpeed : 4.5f) * endlessScale * Random.Range(0.92f, 1.12f);
            int destroyPts = activeConfig != null ? activeConfig.hazardDestroyPoints : 15;
            hazard.Configure(speed, destroyPts);
        }

        private void SpawnFlyingEnemy()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            float halfHeight = mainCamera != null ? mainCamera.orthographicSize : 5f;
            float halfWidth = mainCamera != null ? halfHeight * mainCamera.aspect : 8.89f;

            int direction = Random.value < 0.5f ? 1 : -1;
            float spawnX = direction > 0 ? -(halfWidth + sideSpawnOffsetX) : (halfWidth + sideSpawnOffsetX);
            float minY = activeConfig != null ? activeConfig.flyingEnemyMinY : 1.2f;
            float maxY = activeConfig != null ? activeConfig.flyingEnemyMaxY : 3.6f;
            float spawnY = Random.Range(minY, maxY);

            FlyingEnemy enemy = Instantiate(flyingEnemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
            float endlessScale = GameManager.Instance != null ? GameManager.Instance.EndlessDifficultyMultiplier : 1f;
            float speed = (activeConfig != null ? activeConfig.flyingEnemySpeed : 3.6f) * endlessScale;
            int killPts = activeConfig != null ? activeConfig.flyingEnemyKillPoints : 30;
            bool dropHazards = activeConfig != null && activeConfig.flyingEnemiesDropHazards;
            float dropSpeed = (activeConfig != null ? activeConfig.hazardFallSpeed : 4.5f) * endlessScale;

            enemy.Configure(direction, speed, killPts, halfWidth, dropHazards, fallingHazardPrefab, dropSpeed);
        }

        private Vector3 GetRandomTopSpawnPosition()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            float halfHeight = mainCamera != null ? mainCamera.orthographicSize : 5f;
            float halfWidth = mainCamera != null ? halfHeight * mainCamera.aspect : 8.89f;

            float x = Random.Range(-halfWidth + horizontalPadding, halfWidth - horizontalPadding);
            float y = (mainCamera != null ? mainCamera.transform.position.y : 0f) + halfHeight + topSpawnOffsetY;
            return new Vector3(x, y, 0f);
        }

        private void ClearActiveSpawnedObjects()
        {
#if UNITY_6000_0_OR_NEWER
            foreach (var h in FindObjectsByType<FallingHazard>(FindObjectsSortMode.None)) Destroy(h.gameObject);
            foreach (var c in FindObjectsByType<Collectible>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            foreach (var f in FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None)) Destroy(f.gameObject);
            foreach (var bp in FindObjectsByType<BossProjectile2D>(FindObjectsSortMode.None)) Destroy(bp.gameObject);
            foreach (var b in FindObjectsByType<BossController2D>(FindObjectsSortMode.None)) Destroy(b.gameObject);
            foreach (var pu in FindObjectsByType<PowerUpPickup>(FindObjectsSortMode.None)) Destroy(pu.gameObject);
            foreach (var wd in FindObjectsByType<WeaponDropPickup>(FindObjectsSortMode.None)) Destroy(wd.gameObject);
#else
            foreach (var h in FindObjectsOfType<FallingHazard>()) Destroy(h.gameObject);
            foreach (var c in FindObjectsOfType<Collectible>()) Destroy(c.gameObject);
            foreach (var f in FindObjectsOfType<FlyingEnemy>()) Destroy(f.gameObject);
            foreach (var bp in FindObjectsOfType<BossProjectile2D>()) Destroy(bp.gameObject);
            foreach (var b in FindObjectsOfType<BossController2D>()) Destroy(b.gameObject);
            foreach (var pu in FindObjectsOfType<PowerUpPickup>()) Destroy(pu.gameObject);
            foreach (var wd in FindObjectsOfType<WeaponDropPickup>()) Destroy(wd.gameObject);
#endif
        }
    }
}
