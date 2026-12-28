using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;

namespace Arixu.Player
{
    /// <summary>
    /// Proyectil modular lanzado por ImArixu (Martillo BAN por defecto con 5 HP de daño,
    /// trayectoria moderada/lenta, giro continuo en el eje Z y arco parabólico ligero,
    /// además del resto de armas de pádel y gimnasio configurables por WeaponConfig).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BanProjectile2D : MonoBehaviour
    {
        [Header("Movimiento y Rotación")]
        [Tooltip("Velocidad inicial de lanzamiento en unidades/segundo (moderada/lenta para apreciar el recorrido).")]
        [SerializeField] private float speed = 7.8f;
        [Tooltip("Velocidad de giro continuo en el eje Z (grados/segundo, recomendado 360°–720°/s).")]
        [SerializeField, Range(0f, 1080f)] private float spinSpeed = 540f;
        [Tooltip("Tiempo máximo de vida antes de autodestruirse.")]
        [SerializeField] private float maxLifetime = 4.0f;
        [Tooltip("Gravedad ligera para crear un arco parabólico realista al lanzar el martillo (0 = línea recta).")]
        [SerializeField, Range(0f, 18f)] private float gravityPull = 3.2f;
        [Tooltip("Margen extra fuera de cámara antes de destruir el proyectil.")]
        [SerializeField] private float outOfBoundsMargin = 1.6f;

        [Header("Combate")]
        [SerializeField, Min(1)] private int damage = 5;
        [SerializeField] private bool destroyOnHit = true;

        [Header("Feedback Visual de Impacto")]
        [SerializeField] private Color burstColor = new Color(0.18f, 0.92f, 0.35f);
        [SerializeField] private Color impactFlashColor = new Color(1f, 0.92f, 0.25f);

        public float Speed => speed;
        public float SpinSpeed => spinSpeed;
        public float GravityPull => gravityPull;
        public int Damage => damage;

        private Vector2 velocity = Vector2.up * 7.8f;
        private float spinDirection = -1f;
        private float lifeTimer;
        private bool hasImpacted;
        private SpriteRenderer sr;
        private Camera mainCamera;

        private static Sprite cachedFlashRingSprite;

        private void Awake()
        {
            sr = GetComponentInChildren<SpriteRenderer>();
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            mainCamera = Camera.main;
        }

        public void Launch(Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            velocity = dir * speed;
            // Giro natural según la dirección horizontal del lanzamiento
            spinDirection = velocity.x < -0.15f ? 1f : -1f;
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
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            if (gravityPull > 0f)
            {
                velocity.y -= gravityPull * Time.deltaTime;
            }

            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, spinDirection * spinSpeed * Time.deltaTime);

            lifeTimer += Time.deltaTime;
            if (lifeTimer >= maxLifetime || IsOutsideCameraBounds())
            {
                Destroy(gameObject);
            }
        }

        private bool IsOutsideCameraBounds()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return transform.position.y > 7.5f || transform.position.y < -6.5f || Mathf.Abs(transform.position.x) > 13f;
            }

            float halfHeight = mainCamera.orthographicSize;
            float halfWidth = halfHeight * mainCamera.aspect;
            Vector3 camPos = mainCamera.transform.position;
            Vector3 pos = transform.position;

            return pos.y > camPos.y + halfHeight + outOfBoundsMargin
                || pos.y < camPos.y - halfHeight - outOfBoundsMargin
                || pos.x > camPos.x + halfWidth + outOfBoundsMargin
                || pos.x < camPos.x - halfWidth - outOfBoundsMargin;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasImpacted) return;

            // 1. Impacto contra Jefe Modular (siempre destruye el martillo para garantizar exactamente `damage` HP por golpe)
            BossController2D boss = other.GetComponent<BossController2D>() ?? other.GetComponentInParent<BossController2D>();
            if (boss != null)
            {
                hasImpacted = true;
                boss.TakeDamage(damage);
                SpawnImpactFeedback(transform.position, isHeavyImpact: true);
                Destroy(gameObject);
                return;
            }

            // 2. Impacto contra enemigo volador (helicóptero)
            FlyingEnemy flyingEnemy = other.GetComponent<FlyingEnemy>() ?? other.GetComponentInParent<FlyingEnemy>();
            if (flyingEnemy != null)
            {
                if (destroyOnHit) hasImpacted = true;
                flyingEnemy.TakeHit(damage);
                SpawnImpactFeedback(transform.position, isHeavyImpact: true);
                if (destroyOnHit) Destroy(gameObject);
                return;
            }

            // 3. Impacto contra peligro cayendo
            FallingHazard hazard = other.GetComponent<FallingHazard>() ?? other.GetComponentInParent<FallingHazard>();
            if (hazard != null && hazard.CanBeDestroyedByAttack)
            {
                if (destroyOnHit) hasImpacted = true;
                hazard.DestroyByPlayerAttack();
                SpawnImpactFeedback(transform.position, isHeavyImpact: false);
                if (destroyOnHit) Destroy(gameObject);
            }
        }

        private void SpawnImpactFeedback(Vector3 hitPosition, bool isHeavyImpact)
        {
            int primaryCount = isHeavyImpact ? 16 : 10;
            float primarySpeed = isHeavyImpact ? 5.6f : 4.4f;
            SimpleParticleBurst.Spawn(hitPosition, burstColor, primaryCount, primarySpeed, 0.36f);
            SimpleParticleBurst.Spawn(hitPosition, impactFlashColor, isHeavyImpact ? 10 : 6, primarySpeed * 0.85f, 0.28f);

            SpawnImpactFlash(hitPosition, isHeavyImpact ? 1.55f : 1.05f);

            if (isHeavyImpact && CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.12f, 0.14f);
            }
        }

        private void SpawnImpactFlash(Vector3 position, float maxScale)
        {
            GameObject flashObj = new GameObject("FX_BanImpactFlash");
            flashObj.transform.position = position;

            SpriteRenderer flashSr = flashObj.AddComponent<SpriteRenderer>();
            flashSr.sprite = GetOrCreateFlashRingSprite();
            flashSr.color = impactFlashColor;
            flashSr.sortingLayerName = GameTagsAndLayers.SortingFX;
            flashSr.sortingOrder = 25;

            ImpactFlashRunner runner = flashObj.AddComponent<ImpactFlashRunner>();
            runner.Initialize(impactFlashColor, maxScale, 0.15f);
        }

        private static Sprite GetOrCreateFlashRingSprite()
        {
            if (cachedFlashRingSprite != null) return cachedFlashRingSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r <= 1f)
                    {
                        // Centro brillante + anillo exterior nítido
                        float core = Mathf.Clamp01(1f - r * 1.6f);
                        float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.76f) / 0.22f);
                        float alpha = Mathf.Clamp01(Mathf.Max(core * 0.9f, ring));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            cachedFlashRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return cachedFlashRingSprite;
        }

        private sealed class ImpactFlashRunner : MonoBehaviour
        {
            private SpriteRenderer sr;
            private Color baseColor;
            private float targetScale;
            private float duration;
            private float elapsed;

            public void Initialize(Color color, float maxScale, float life)
            {
                sr = GetComponent<SpriteRenderer>();
                baseColor = color;
                targetScale = maxScale;
                duration = Mathf.Max(0.05f, life);
                transform.localScale = Vector3.one * 0.25f;
            }

            private void Update()
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - t) * (1f - t);

                transform.localScale = Vector3.one * Mathf.Lerp(0.25f, targetScale, eased);
                if (sr != null)
                {
                    Color c = Color.Lerp(Color.white, baseColor, t);
                    c.a = 1f - t;
                    sr.color = c;
                }

                if (elapsed >= duration)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
