using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Peligro que cae desde la parte superior de la pantalla.
    /// Daña al jugador al tocarlo, se destruye al tocar el suelo y opcionalmente
    /// puede ser destruido con el ataque BAN para ganar puntos extra.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class FallingHazard : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float fallSpeed = 4.5f;
        [SerializeField] private float spinSpeed = 160f;
        [SerializeField] private float destroyBelowY = -6.8f;

        [Header("Daño, Combate y Parry con Pala")]
        [SerializeField] private int damage = 1;
        [SerializeField] private bool canBeDestroyedByAttack = true;
        [SerializeField] private bool canBeParriedWithSwing = true;
        [SerializeField] private int pointsOnDestroy = 15;
        [SerializeField] private int parryPoints = 25;
        [SerializeField] private int parryBills = 5;

        [Header("Audio (Opcional)")]
        [SerializeField] private AudioClip destroySfx;

        private bool isParried;
        private bool isBossAttack;
        private Vector2 parriedVelocity;
        private float parriedTimer;
        private SpriteRenderer sr;

        public bool CanBeDestroyedByAttack => canBeDestroyedByAttack && !isParried;
        public bool CanBeParried => canBeParriedWithSwing && !isParried;

        public void Configure(float speed, int destroyPoints)
        {
            fallSpeed = Mathf.Max(0.5f, speed);
            pointsOnDestroy = Mathf.Max(1, destroyPoints);
        }

        public void MarkAsBossAttack()
        {
            isBossAttack = true;
        }

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            if (isParried)
            {
                transform.position += (Vector3)(parriedVelocity * Time.deltaTime);
                transform.Rotate(0f, 0f, -920f * Time.deltaTime);
                parriedTimer += Time.deltaTime;
                if (parriedTimer >= 1.45f || transform.position.y > 8.5f || Mathf.Abs(transform.position.x) > 15f)
                {
                    SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.84f, 0.04f), 14, 5.2f, 0.35f);
                    Destroy(gameObject);
                }
                return;
            }

            transform.position += Vector3.down * (fallSpeed * Time.deltaTime);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

            if (transform.position.y < destroyBelowY)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Llamado al batear/desviar la bomba con ESPACIO (pala de pádel o arma de gimnasio).
        /// Suma puntos + billetes y hace rebotar la bomba lejos del jugador (pudiendo dañar enemigos/jefes).
        /// </summary>
        public void DeflectBySwing(Vector2 launchVelocity)
        {
            if (isParried) return;
            isParried = true;
            parriedVelocity = launchVelocity;
            parriedTimer = 0f;

            if (sr != null)
            {
                sr.color = new Color(0f, 0.92f, 1f); // Destello neón cian al ser bateada
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(parryPoints);
                GameManager.Instance.AddBills(parryBills);
            }

            SimpleParticleBurst.Spawn(transform.position, new Color(0f, 0.9f, 1f), 12, 5.4f, 0.38f);
            SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.84f, 0.04f), 8, 4.6f, 0.34f);

            if (CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.11f, 0.13f);
            }

            if (destroySfx != null)
            {
                AudioSource.PlayClipAtPoint(destroySfx, transform.position, 0.8f);
            }
        }

        public void DestroyByPlayerAttack()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(pointsOnDestroy);
            }

            if (CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.08f, 0.09f);
            }

            if (destroySfx != null)
            {
                AudioSource.PlayClipAtPoint(destroySfx, transform.position, 0.7f);
            }

            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Si fue bateada por la pala, puede golpear jefes o helicópteros al salir despedida
            if (isParried)
            {
                BossController2D boss = other.GetComponent<BossController2D>();
                if (boss != null)
                {
                    boss.TakeDamage(2);
                    SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.18f, 0.58f), 18, 6f, 0.45f);
                    Destroy(gameObject);
                    return;
                }

                FlyingEnemy enemy = other.GetComponent<FlyingEnemy>();
                if (enemy != null)
                {
                    enemy.TakeHit(2);
                    SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.84f, 0.04f), 16, 5.5f, 0.4f);
                    Destroy(gameObject);
                }
                return;
            }

            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                DamageSourceKind src = isBossAttack ? DamageSourceKind.BossAttack : DamageSourceKind.NormalHazard;
                if (PowerUpManager.Instance != null && PowerUpManager.Instance.ShouldIgnoreDamage(src))
                {
                    SimpleParticleBurst.Spawn(transform.position, new Color(0.68f, 0.45f, 1f), 6, 3.2f, 0.25f);
                    return;
                }

                player.TakeDamage(damage, src);
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.45f, 0.1f), 10, 4f);
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagGround))
            {
                SimpleParticleBurst.Spawn(transform.position, new Color(0.85f, 0.55f, 0.25f), 6, 2.5f, 0.3f);
                Destroy(gameObject);
            }
        }
    }
}
