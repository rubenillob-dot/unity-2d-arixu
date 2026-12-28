using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Player;

namespace Arixu.Gameplay
{
    /// <summary>
    /// Proyectil energético disparado por los jefes modulares (rayos de tormenta, misiles mecha, etc.).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BossProjectile2D : MonoBehaviour
    {
        [SerializeField] private float speed = 6.5f;
        [SerializeField] private int damage = 1;
        [SerializeField] private float maxLifetime = 5f;

        private Vector2 moveDirection = Vector2.down;
        private float lifeTimer;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        public void Launch(Vector2 direction, float projectileSpeed, Color tint)
        {
            moveDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.down;
            speed = Mathf.Max(2f, projectileSpeed);
            if (sr != null) sr.color = tint;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            transform.position += (Vector3)(moveDirection * (speed * Time.deltaTime));
            transform.Rotate(0f, 0f, 320f * Time.deltaTime);

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime || transform.position.y < -6.8f || Mathf.Abs(transform.position.x) > 15f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player != null)
            {
                if (PowerUpManager.Instance != null && PowerUpManager.Instance.ShouldIgnoreDamage(DamageSourceKind.BossAttack))
                {
                    SimpleParticleBurst.Spawn(transform.position, new Color(0.68f, 0.45f, 1f), 6, 3.2f, 0.25f);
                    return;
                }
                player.TakeDamage(damage, DamageSourceKind.BossAttack);
                SimpleParticleBurst.Spawn(transform.position, new Color(0.95f, 0.22f, 0.85f), 10, 4.2f, 0.35f);
                Destroy(gameObject);
                return;
            }

            if (other.CompareTag(GameTagsAndLayers.TagGround))
            {
                SimpleParticleBurst.Spawn(transform.position, new Color(0.75f, 0.35f, 1f), 6, 2.5f, 0.25f);
                Destroy(gameObject);
            }
        }

        public void ParryBySwing()
        {
            GameManager.Instance?.AddScore(15);
            SimpleParticleBurst.Spawn(transform.position, new Color(0f, 0.9f, 1f), 12, 5f, 0.35f);
            if (CameraShake2D.Instance != null) CameraShake2D.Instance.Shake(0.08f, 0.1f);
            Destroy(gameObject);
        }
    }
}
