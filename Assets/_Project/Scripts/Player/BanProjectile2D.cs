using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;

namespace Arixu.Player
{
    /// <summary>
    /// Proyectil modular lanzado por ImArixu (Pala de Pádel, Mancuerna, Pesa Rusa,
    /// Disco Olímpico 20kg o Martillo BAN).
    /// Se configura al vuelo desde un WeaponConfig y puede dañar helicópteros, peligros y jefes.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BanProjectile2D : MonoBehaviour
    {
        [Header("Movimiento")]
        [SerializeField] private float speed = 13f;
        [SerializeField] private float spinSpeed = 540f;
        [SerializeField] private float maxLifetime = 2.4f;
        [SerializeField] private float gravityPull = 0f;

        [Header("Combate")]
        [SerializeField] private int damage = 1;
        [SerializeField] private bool destroyOnHit = true;

        private Vector2 velocity = Vector2.up * 13f;
        private Color burstColor = new Color(1f, 0.25f, 0.35f);
        private float lifeTimer;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        public void Launch(Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            velocity = dir * speed;
        }

        public void Configure(WeaponConfig weapon, Vector2 direction)
        {
            if (weapon != null)
            {
                speed = weapon.projectileSpeed;
                spinSpeed = weapon.spinSpeed;
                damage = Mathf.Max(1, weapon.damage);
                destroyOnHit = !weapon.piercing;
                gravityPull = weapon.gravityPull;
                burstColor = weapon.burstColor;

                if (sr != null)
                {
                    if (weapon.projectileSprite != null) sr.sprite = weapon.projectileSprite;
                    sr.color = weapon.projectileTint;

                    if (sr.sprite != null && sr.sprite.bounds.size.sqrMagnitude > 0.001f)
                    {
                        float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                        float scale = weapon.projectileScale / maxDim;
                        transform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
            }

            Launch(direction);
        }

        private void Update()
        {
            if (gravityPull > 0f)
            {
                velocity.y -= gravityPull * Time.deltaTime;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime || transform.position.y > 7.5f || transform.position.y < -6.5f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 1. Impacto contra Jefe Modular
            BossController2D boss = other.GetComponent<BossController2D>();
            if (boss != null)
            {
                boss.TakeDamage(damage);
                SimpleParticleBurst.Spawn(transform.position, burstColor, 14, 5.4f, 0.35f);
                Destroy(gameObject); // Contra jefes siempre impacta una vez para evitar multi-hit por frame
                return;
            }

            // 2. Impacto contra enemigo volador (helicóptero)
            FlyingEnemy flyingEnemy = other.GetComponent<FlyingEnemy>();
            if (flyingEnemy != null)
            {
                flyingEnemy.TakeHit(damage);
                SimpleParticleBurst.Spawn(transform.position, burstColor, 14, 5.2f);
                if (destroyOnHit) Destroy(gameObject);
                return;
            }

            // 3. Impacto contra peligro cayendo
            FallingHazard hazard = other.GetComponent<FallingHazard>();
            if (hazard != null && hazard.CanBeDestroyedByAttack)
            {
                hazard.DestroyByPlayerAttack();
                SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.65f, 0.15f), 12, 4.6f);
                if (destroyOnHit) Destroy(gameObject);
            }
        }
    }
}
