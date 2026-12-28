using System.Collections;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Controlador modular de jefes inspirados en parodias de Battle Royale
    /// (Aero-Bus, Núcleo de la Tormenta, Mega-Llama Piñata, Mecha-Titán).
    /// Se configura completamente desde un ScriptableObject BossConfig.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BossController2D : MonoBehaviour
    {
        public static BossController2D ActiveBoss { get; private set; }

        [Header("Prefabs que puede lanzar el Jefe")]
        [SerializeField] private FallingHazard hazardPrefab;
        [SerializeField] private BossProjectile2D bossProjectilePrefab;
        [SerializeField] private Collectible bonusBillPrefab;

        [Header("Zona de Movimiento Superior")]
        [SerializeField] private float arenaHalfWidth = 7.2f;
        [SerializeField] private float hoverBaseY = 2.85f;
        [SerializeField] private float entryStartY = 6.8f;

        private BossConfig config;
        private SpriteRenderer sr;
        private int currentHealth;
        private int maxHealth = 12;
        private bool isEntering = true;
        private bool isEnraged;
        private float attackTimer;
        private float movePhase;
        private float horizontalDir = 1f;
        private int barrageCounter;
        private Transform playerTransform;
        private Coroutine hitFlashRoutine;

        public BossConfig Config => config;
        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void OnEnable()
        {
            ActiveBoss = this;
        }

        private void OnDisable()
        {
            if (ActiveBoss == this) ActiveBoss = null;
        }

        public void Initialize(
            BossConfig bossConfig,
            FallingHazard hazard,
            BossProjectile2D projectile,
            Collectible billPrefab,
            float difficultyScale = 1f)
        {
            config = bossConfig;
            if (hazard != null) hazardPrefab = hazard;
            if (projectile != null) bossProjectilePrefab = projectile;
            if (billPrefab != null) bonusBillPrefab = billPrefab;

            maxHealth = Mathf.RoundToInt((config != null ? config.maxHealth : 12) * difficultyScale);
            currentHealth = maxHealth;
            isEnraged = false;
            isEntering = true;
            attackTimer = 1.2f;

            if (sr != null && config != null)
            {
                if (config.bossSprite != null) sr.sprite = config.bossSprite;
                sr.color = config.bossTint;

                if (sr.sprite != null && sr.sprite.bounds.size.sqrMagnitude > 0.001f)
                {
                    float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                    float scale = config.bossScale / maxDim;
                    transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                arenaHalfWidth = Mathf.Max(5.5f, cam.orthographicSize * cam.aspect - 1.6f);
            }

            transform.position = new Vector3(0f, entryStartY, 0f);
            FindPlayer();

            GameManager.Instance?.NotifyBossHealthChanged(config, currentHealth, maxHealth);
        }

        private void FindPlayer()
        {
#if UNITY_6000_0_OR_NEWER
            PlayerController2D p = FindFirstObjectByType<PlayerController2D>();
#else
            PlayerController2D p = FindObjectOfType<PlayerController2D>();
#endif
            if (p != null) playerTransform = p.transform;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (!GameManager.Instance.IsGameActive || GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            if (isEntering)
            {
                Vector3 pos = transform.position;
                pos.y = Mathf.MoveTowards(pos.y, hoverBaseY, 4.5f * Time.deltaTime);
                transform.position = pos;
                if (Mathf.Abs(pos.y - hoverBaseY) < 0.05f)
                {
                    isEntering = false;
                    if (CameraShake2D.Instance != null) CameraShake2D.Instance.Shake(0.22f, 0.2f);
                }
                return;
            }

            UpdateMovement();
            UpdateAttacks();
        }

        private void UpdateMovement()
        {
            float speed = (config != null ? config.moveSpeed : 3.8f) * (isEnraged ? 1.35f : 1f);
            BossAttackPattern pattern = config != null ? config.attackPattern : BossAttackPattern.CarpetDropSweep;
            movePhase += Time.deltaTime * (isEnraged ? 2.4f : 1.7f);

            Vector3 pos = transform.position;

            switch (pattern)
            {
                case BossAttackPattern.CarpetDropSweep:
                    pos.x += horizontalDir * speed * Time.deltaTime;
                    pos.y = hoverBaseY + Mathf.Sin(movePhase * 1.4f) * 0.35f;
                    if (pos.x >= arenaHalfWidth) { pos.x = arenaHalfWidth; horizontalDir = -1f; }
                    else if (pos.x <= -arenaHalfWidth) { pos.x = -arenaHalfWidth; horizontalDir = 1f; }
                    break;

                case BossAttackPattern.StormPulseVolley:
                    pos.x = Mathf.Sin(movePhase * 0.85f) * arenaHalfWidth * 0.85f;
                    pos.y = hoverBaseY + Mathf.Sin(movePhase * 1.7f) * 0.85f;
                    break;

                case BossAttackPattern.PinataChaosBounce:
                    pos.x += horizontalDir * (speed * 1.15f) * Time.deltaTime;
                    pos.y = hoverBaseY - 0.3f + Mathf.Abs(Mathf.Sin(movePhase * 2.1f)) * 1.15f;
                    if (pos.x >= arenaHalfWidth) { pos.x = arenaHalfWidth; horizontalDir = -1f; }
                    else if (pos.x <= -arenaHalfWidth) { pos.x = -arenaHalfWidth; horizontalDir = 1f; }
                    break;

                case BossAttackPattern.MechaBarrage:
                    float targetX = playerTransform != null
                        ? Mathf.Clamp(playerTransform.position.x, -arenaHalfWidth * 0.85f, arenaHalfWidth * 0.85f)
                        : 0f;
                    pos.x = Mathf.MoveTowards(pos.x, targetX, speed * 0.72f * Time.deltaTime);
                    pos.y = hoverBaseY + Mathf.Sin(movePhase * 1.1f) * 0.3f;
                    break;
            }

            transform.position = pos;
            if (sr != null && pattern != BossAttackPattern.StormPulseVolley)
            {
                sr.flipX = horizontalDir < 0f;
            }
        }

        private void UpdateAttacks()
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer > 0f) return;

            float baseInterval = config != null ? config.attackInterval : 1.65f;
            attackTimer = isEnraged ? baseInterval * 0.72f : baseInterval;

            BossAttackPattern pattern = config != null ? config.attackPattern : BossAttackPattern.CarpetDropSweep;
            switch (pattern)
            {
                case BossAttackPattern.CarpetDropSweep:
                    ExecuteCarpetDrop();
                    break;
                case BossAttackPattern.StormPulseVolley:
                    ExecuteStormVolley();
                    break;
                case BossAttackPattern.PinataChaosBounce:
                    ExecutePinataRain();
                    break;
                case BossAttackPattern.MechaBarrage:
                    ExecuteMechaBarrage();
                    break;
            }
        }

        private void ExecuteCarpetDrop()
        {
            if (hazardPrefab == null) return;
            int drops = isEnraged ? 3 : 2;
            float speed = config != null ? config.projectileSpeed : 5.8f;

            for (int i = 0; i < drops; i++)
            {
                float offsetX = (i - (drops - 1) * 0.5f) * 1.45f;
                Vector3 spawnPos = transform.position + new Vector3(offsetX, -0.7f, 0f);
                FallingHazard h = Instantiate(hazardPrefab, spawnPos, Quaternion.identity);
                h.Configure(speed, 10);
            }
        }

        private void ExecuteStormVolley()
        {
            if (bossProjectilePrefab == null) { ExecuteCarpetDrop(); return; }

            Vector2 toPlayer = playerTransform != null
                ? ((Vector2)(playerTransform.position - transform.position)).normalized
                : Vector2.down;

            int count = isEnraged ? 5 : 3;
            float spread = 18f;
            float speed = config != null ? config.projectileSpeed : 6.4f;
            Color tint = config != null ? config.projectileTint : new Color(0.8f, 0.25f, 1f);

            for (int i = 0; i < count; i++)
            {
                float angle = (i - (count - 1) * 0.5f) * spread;
                Vector2 dir = Quaternion.Euler(0f, 0f, angle) * toPlayer;
                BossProjectile2D proj = Instantiate(bossProjectilePrefab, transform.position + Vector3.down * 0.6f, Quaternion.identity);
                proj.Launch(dir, speed, tint);
            }
        }

        private void ExecutePinataRain()
        {
            // La Mega-Llama suelta peligros mezclados con algún billete bonus
            if (hazardPrefab != null)
            {
                int hazards = isEnraged ? 3 : 2;
                for (int i = 0; i < hazards; i++)
                {
                    Vector3 pos = transform.position + new Vector3(Random.Range(-1.6f, 1.6f), -0.6f, 0f);
                    FallingHazard h = Instantiate(hazardPrefab, pos, Quaternion.identity);
                    h.Configure((config != null ? config.projectileSpeed : 5.5f) * Random.Range(0.9f, 1.15f), 10);
                }
            }

            if (bonusBillPrefab != null && Random.value < 0.65f)
            {
                Vector3 billPos = transform.position + new Vector3(Random.Range(-1.2f, 1.2f), -0.5f, 0f);
                Collectible bill = Instantiate(bonusBillPrefab, billPos, Quaternion.identity);
                bill.Configure(3.2f, 15, 3);
            }
        }

        private void ExecuteMechaBarrage()
        {
            barrageCounter++;
            if (barrageCounter % 2 == 0)
            {
                ExecuteStormVolley();
            }
            else
            {
                ExecuteCarpetDrop();
            }
        }

        public void TakeDamage(int damage)
        {
            if (isEntering || currentHealth <= 0) return;

            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, damage));
            GameManager.Instance?.NotifyBossHealthChanged(config, currentHealth, maxHealth);

            SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.85f, 0.2f), 10, 4.8f, 0.35f);

            // Si es la Mega-Llama, suelta un billete extra al recibir golpes
            if (config != null && config.attackPattern == BossAttackPattern.PinataChaosBounce && bonusBillPrefab != null && Random.value < 0.45f)
            {
                Collectible bill = Instantiate(bonusBillPrefab, transform.position + Vector3.down * 0.4f, Quaternion.identity);
                bill.Configure(3.5f, 10, 2);
            }

            float enragePct = config != null ? config.enrageHealthPercent : 0.4f;
            if (!isEnraged && (float)currentHealth / Mathf.Max(1, maxHealth) <= enragePct && currentHealth > 0)
            {
                isEnraged = true;
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.2f, 0.35f), 20, 6f, 0.5f);
                if (CameraShake2D.Instance != null) CameraShake2D.Instance.Shake(0.25f, 0.22f);
            }

            if (hitFlashRoutine != null) StopCoroutine(hitFlashRoutine);
            if (gameObject.activeInHierarchy) hitFlashRoutine = StartCoroutine(HitFlashRoutine());

            if (currentHealth <= 0)
            {
                DefeatBoss();
            }
        }

        private IEnumerator HitFlashRoutine()
        {
            if (sr != null) sr.color = Color.white * 1.4f;
            yield return new WaitForSeconds(0.08f);
            if (sr != null)
            {
                Color baseCol = config != null ? (isEnraged ? config.enrageTint : config.bossTint) : Color.white;
                sr.color = baseCol;
            }
        }

        private void DefeatBoss()
        {
            SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.82f, 0.15f), 32, 7.2f, 0.7f);
            SimpleParticleBurst.Spawn(transform.position, new Color(0.95f, 0.25f, 0.65f), 24, 6.2f, 0.65f);
            if (CameraShake2D.Instance != null) CameraShake2D.Instance.Shake(0.4f, 0.35f);

            // Lluvia de billetes de celebración
            if (bonusBillPrefab != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 offset = new Vector3((i - 1.5f) * 1.1f, Random.Range(-0.3f, 0.4f), 0f);
                    Collectible bill = Instantiate(bonusBillPrefab, transform.position + offset, Quaternion.identity);
                    bill.Configure(3.2f, 15, 5);
                }
            }

            int scoreReward = config != null ? config.rewardScore : 200;
            int billsReward = config != null ? config.rewardBills : 25;
            GameManager.Instance?.HandleBossDefeated(config, scoreReward, billsReward);

            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                player.TakeDamage(1);
            }
        }
    }
}
