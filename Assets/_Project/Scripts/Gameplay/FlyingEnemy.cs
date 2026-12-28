using System;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Enemigo volador tipo helicóptero que cruza la pantalla de lado a lado con vaivén vertical.
    /// Puede recibir impactos del ataque BAN y, en niveles avanzados, soltar un peligro al pasar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FlyingEnemy : MonoBehaviour
    {
        public static int ActiveCount { get; private set; }

        [Header("Movimiento")]
        [SerializeField] private float moveSpeed = 3.8f;
        [SerializeField] private float bobAmplitude = 0.45f;
        [SerializeField] private float bobFrequency = 3.2f;
        [SerializeField] private float despawnMarginX = 2.5f;

        [Header("Combate")]
        [SerializeField] private int maxHealth = 1;
        [SerializeField] private int contactDamage = 1;
        [SerializeField] private int killPoints = 30;

        [Header("Soltar Peligro (Opcional)")]
        [SerializeField] private bool canDropHazard = false;
        [SerializeField] private FallingHazard hazardToDropPrefab;
        [SerializeField] private float droppedHazardSpeed = 4.5f;

        [Header("Audio (Opcional)")]
        [SerializeField] private AudioClip defeatSfx;

        private int currentHealth;
        private int moveDirection = 1; // +1 izquierda->derecha, -1 derecha->izquierda
        private float baseY;
        private float spawnTime;
        private float despawnBoundX = 12f;
        private float dropTriggerX;
        private bool hasDroppedHazard;
        private SpriteRenderer sr;

        public void Configure(
            int direction,
            float speed,
            int points,
            float cameraHalfWidth,
            bool enableDrop,
            FallingHazard dropPrefab,
            float dropSpeed)
        {
            moveDirection = direction >= 0 ? 1 : -1;
            moveSpeed = Mathf.Max(1f, speed);
            killPoints = Mathf.Max(1, points);
            despawnBoundX = cameraHalfWidth + despawnMarginX;
            canDropHazard = enableDrop && dropPrefab != null;
            hazardToDropPrefab = dropPrefab;
            droppedHazardSpeed = dropSpeed;
            dropTriggerX = UnityEngine.Random.Range(-cameraHalfWidth * 0.6f, cameraHalfWidth * 0.6f);

            if (sr != null)
            {
                sr.flipX = moveDirection < 0;
            }
        }

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            currentHealth = maxHealth;
        }

        private void OnEnable()
        {
            ActiveCount++;
        }

        private void OnDisable()
        {
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }

        private void Start()
        {
            baseY = transform.position.y;
            spawnTime = Time.time;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            float nextX = transform.position.x + moveDirection * moveSpeed * Time.deltaTime;
            float nextY = baseY + Mathf.Sin((Time.time - spawnTime) * bobFrequency) * bobAmplitude;
            transform.position = new Vector3(nextX, nextY, transform.position.z);

            TryDropHazard();

            if ((moveDirection > 0 && nextX > despawnBoundX) || (moveDirection < 0 && nextX < -despawnBoundX))
            {
                Destroy(gameObject);
            }
        }

        private void TryDropHazard()
        {
            if (!canDropHazard || hasDroppedHazard || hazardToDropPrefab == null) return;

            bool crossed = (moveDirection > 0 && transform.position.x >= dropTriggerX)
                        || (moveDirection < 0 && transform.position.x <= dropTriggerX);

            if (crossed)
            {
                hasDroppedHazard = true;
                FallingHazard dropped = Instantiate(hazardToDropPrefab, transform.position + Vector3.down * 0.5f, Quaternion.identity);
                dropped.Configure(droppedHazardSpeed, 15);
            }
        }

        public void TakeHit(int damage)
        {
            currentHealth -= damage;
            if (currentHealth <= 0)
            {
                Defeat();
            }
            else if (sr != null)
            {
                sr.color = Color.red;
            }
        }

        private void Defeat()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(killPoints);
            }

            if (CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.16f, 0.2f);
            }

            SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.35f, 0.2f), 18, 5.8f, 0.5f);

            if (defeatSfx != null)
            {
                AudioSource.PlayClipAtPoint(defeatSfx, transform.position, 0.85f);
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                if (PowerUpManager.Instance != null && PowerUpManager.Instance.ShouldIgnoreDamage(DamageSourceKind.FlyingEnemy))
                {
                    SimpleParticleBurst.Spawn(transform.position, new Color(0.68f, 0.45f, 1f), 6, 3.2f, 0.25f);
                    return;
                }
                player.TakeDamage(contactDamage, DamageSourceKind.FlyingEnemy);
                SimpleParticleBurst.Spawn(transform.position, Color.red, 12, 4.5f);
            }
        }
    }
}
