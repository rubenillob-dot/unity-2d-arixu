using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;

namespace Arixu.Player
{
    /// <summary>
    /// Hitbox y efecto visual de arco/golpe de la pala de pádel (y armas de gimnasio) al pulsar ESPACIO.
    /// Detecta bombas/peligros golpeables (FallingHazard), proyectiles de jefe y enemigos cercanos,
    /// haciéndolos rebotar lejos del jugador con partículas y screen shake.
    /// </summary>
    public class PadelSwingHitbox2D : MonoBehaviour
    {
        [Header("Geometría del Golpe (Parry / Bateo)")]
        [SerializeField] private Vector2 swingOffset = new Vector2(0.72f, 0.35f);
        [SerializeField, Range(0.8f, 3.5f)] private float swingRadius = 1.90f;
        [SerializeField, Range(0.08f, 0.35f)] private float activeDuration = 0.20f;
        [SerializeField] private float parryLaunchSpeed = 16.5f;

        [Header("Visual de Arco Neón")]
        [SerializeField] private Color arcPrimaryColor = new Color(0f, 0.9f, 1f, 0.92f);      // #00E5FF
        [SerializeField] private Color arcHitFlashColor = new Color(1f, 0.18f, 0.58f, 1f);    // #FF2E93

        private static Sprite cachedArcSprite;
        private SpriteRenderer arcRenderer;
        private Coroutine swingRoutine;
        private int currentFacing = 1;
        private int currentMeleeDamage = 1;
        private float activeSwingRadius = 1.90f;
        private Color activeArcColor = new Color(0f, 0.9f, 1f, 0.92f);
        private bool isSwinging;
        private readonly HashSet<GameObject> hitTargetsThisSwing = new HashSet<GameObject>();

        public bool IsSwinging => isSwinging;

        private void Awake()
        {
            activeSwingRadius = swingRadius;
            activeArcColor = arcPrimaryColor;
            EnsureArcVisual();
            if (arcRenderer != null) arcRenderer.enabled = false;
        }

        public void ApplyWeaponProfile(WeaponConfig weapon)
        {
            float rangeMult = weapon != null ? Mathf.Clamp(weapon.meleeRangeMultiplier, 0.75f, 1.45f) : 1f;
            activeSwingRadius = swingRadius * rangeMult;
            activeArcColor = weapon != null
                ? Color.Lerp(arcPrimaryColor, weapon.burstColor, 0.45f)
                : arcPrimaryColor;
            activeArcColor.a = 0.92f;
        }

        public void ExecuteSwing(int facingDirection, PlayerController2D owner, int meleeDamage = 1)
        {
            currentFacing = facingDirection >= 0 ? 1 : -1;
            currentMeleeDamage = Mathf.Max(1, meleeDamage);
            hitTargetsThisSwing.Clear();
            if (swingRoutine != null) StopCoroutine(swingRoutine);
            swingRoutine = StartCoroutine(SwingRoutine(owner));
        }

        private IEnumerator SwingRoutine(PlayerController2D owner)
        {
            isSwinging = true;
            EnsureArcVisual();

            float elapsed = 0f;
            bool landedAnyParry = false;

            if (arcRenderer != null)
            {
                arcRenderer.enabled = true;
                arcRenderer.flipX = currentFacing < 0;
                arcRenderer.color = activeArcColor;
                arcRenderer.transform.localPosition = new Vector3(swingOffset.x * currentFacing, swingOffset.y, 0f);
                arcRenderer.transform.localScale = Vector3.one * (activeSwingRadius * 1.15f);
            }

            // Barrido inicial con partículas ligeras
            Vector3 initialCenter = GetWorldSwingCenter();
            SimpleParticleBurst.Spawn(initialCenter, activeArcColor, 5, 3.2f, 0.2f);

            while (elapsed < activeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, activeDuration));

                if (arcRenderer != null)
                {
                    float startAngle = currentFacing > 0 ? -55f : 55f;
                    float endAngle = currentFacing > 0 ? 68f : -68f;
                    arcRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, endAngle, t));
                    arcRenderer.transform.localPosition = new Vector3(swingOffset.x * currentFacing, swingOffset.y + Mathf.Sin(t * Mathf.PI) * 0.25f, 0f);

                    Color col = landedAnyParry ? arcHitFlashColor : activeArcColor;
                    col.a = Mathf.Lerp(0.95f, 0f, t * t);
                    arcRenderer.color = col;
                }

                if (CheckHitsInSwingArc(owner))
                {
                    landedAnyParry = true;
                }

                yield return null;
            }

            if (arcRenderer != null)
            {
                arcRenderer.enabled = false;
            }

            isSwinging = false;
            swingRoutine = null;
        }

        private bool CheckHitsInSwingArc(PlayerController2D owner)
        {
            Vector2 center = GetWorldSwingCenter();
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, activeSwingRadius);
            bool hitSomething = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                GameObject targetGo = col.gameObject;

                // 1. Bombas / Peligros golpeables (FallingHazard) — si hay Jefe activo, ¡rebota apuntando directo al Jefe!
                FallingHazard hazard = col.GetComponent<FallingHazard>();
                if (hazard != null && hazard.CanBeParried)
                {
                    Vector2 launchDir;
                    if (BossController2D.ActiveBoss != null)
                    {
                        launchDir = ((Vector2)(BossController2D.ActiveBoss.transform.position - hazard.transform.position)).normalized;
                    }
                    else
                    {
                        Vector2 away = (Vector2)hazard.transform.position - (Vector2)transform.position;
                        if (away.sqrMagnitude < 0.01f) away = new Vector2(currentFacing, 1f);
                        launchDir = new Vector2(Mathf.Sign(currentFacing) * 0.65f + away.normalized.x * 0.35f, 1.15f).normalized;
                    }

                    hazard.DeflectBySwing(launchDir * parryLaunchSpeed);
                    owner?.GrantBriefParryGrace(0.2f);
                    hitSomething = true;
                    continue;
                }

                // 2. Golpe directo con pala / arma de gimnasio contra el Jefe (Bus / Tormenta / Llama)
                BossController2D boss = col.GetComponent<BossController2D>();
                if (boss != null && hitTargetsThisSwing.Add(targetGo))
                {
                    boss.TakeDamage(currentMeleeDamage);
                    owner?.GrantBriefParryGrace(0.22f);
                    hitSomething = true;
                    continue;
                }

                // 3. Proyectiles de Jefes
                BossProjectile2D bossProj = col.GetComponent<BossProjectile2D>();
                if (bossProj != null)
                {
                    bossProj.ParryBySwing();
                    owner?.GrantBriefParryGrace(0.15f);
                    hitSomething = true;
                    continue;
                }

                // 4. Enemigos voladores muy cerca en el aire
                FlyingEnemy heli = col.GetComponent<FlyingEnemy>();
                if (heli != null && hitTargetsThisSwing.Add(targetGo))
                {
                    heli.TakeHit(currentMeleeDamage);
                    owner?.GrantBriefParryGrace(0.18f);
                    hitSomething = true;
                }
            }

            return hitSomething;
        }

        private Vector3 GetWorldSwingCenter()
        {
            return transform.position + new Vector3(swingOffset.x * currentFacing, swingOffset.y, 0f);
        }

        private void EnsureArcVisual()
        {
            if (arcRenderer != null) return;

            Transform existing = transform.Find("SwingArcVisual");
            GameObject visualObj = existing != null ? existing.gameObject : new GameObject("SwingArcVisual");
            visualObj.transform.SetParent(transform, false);

            arcRenderer = visualObj.GetComponent<SpriteRenderer>();
            if (arcRenderer == null) arcRenderer = visualObj.AddComponent<SpriteRenderer>();
            arcRenderer.sprite = GetOrCreateCrescentArcSprite();
            arcRenderer.sortingLayerName = GameTagsAndLayers.SortingFX;
            arcRenderer.sortingOrder = 15;
        }

        private static Sprite GetOrCreateCrescentArcSprite()
        {
            if (cachedArcSprite != null) return cachedArcSprite;

            const int size = 128;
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
                    // Arco semicircular grueso en el lado derecho (x > -0.15)
                    bool inRing = r >= 0.54f && r <= 0.96f && nx >= -0.1f;
                    if (inRing)
                    {
                        float radialFade = 1f - Mathf.Abs((r - 0.75f) / 0.21f);
                        float edgeFade = Mathf.Clamp01((nx + 0.1f) * 2.2f);
                        float alpha = Mathf.Clamp01(radialFade * edgeFade * 1.4f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            cachedArcSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return cachedArcSprite;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.65f);
            Gizmos.DrawWireSphere(transform.position + new Vector3(swingOffset.x, swingOffset.y, 0f), swingRadius);
        }
    }
}
