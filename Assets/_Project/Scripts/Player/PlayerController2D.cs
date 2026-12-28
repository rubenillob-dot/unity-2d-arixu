using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;

namespace Arixu.Player
{
    /// <summary>
    /// Controlador 2D de ImArixu para arcade de pantalla fija:
    /// - Movimiento horizontal ágil con giro automático de sprite.
    /// - Salto con coyote time y jump buffer para respuesta arcade inmediata.
    /// - Ataque especial ("Lanzar BAN") con cooldown y feedback visual.
    /// - Recepción de daño con invulnerabilidad temporal y parpadeo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Movimiento Horizontal")]
        [SerializeField] private float moveSpeed = 9.0f;
        [SerializeField] private float acceleration = 75f;
        [SerializeField] private float deceleration = 85f;
        [SerializeField] private bool clampToCameraBounds = true;
        [SerializeField] private float horizontalMargin = 0.85f;

        [Header("Salto y Agacharse (Crouch)")]
        [SerializeField] private float jumpForce = 13.0f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField, Range(0.25f, 0.9f)] private float crouchMoveMultiplier = 0.55f;
        [SerializeField, Range(0.4f, 0.85f)] private float crouchColliderHeightRatio = 0.55f;
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.75f, 0.16f);
        [SerializeField] private LayerMask groundLayer;

        [Header("Golpe de Pala / Parry de Bombas (ESPACIO)")]
        [SerializeField] private PadelSwingHitbox2D swingHitbox;
        [SerializeField, Range(0.2f, 1.5f)] private float swingCooldown = 0.42f;
        [SerializeField, Min(1)] private int meleeSwingDamage = 1;

        [Header("Arsenal Modular (Martillo BAN, Pala de Pádel y Gimnasio)")]
        [SerializeField] private BanProjectile2D banProjectilePrefab;
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private List<WeaponConfig> availableWeapons = new List<WeaponConfig>();
        [Tooltip("Si está activo, todas las armas están desbloqueadas para probarlas al instante; desactívalo para exigir billetes ($).")]
        [SerializeField] private bool unlockAllWeaponsForTesting = true;
        [SerializeField] private float attackCooldown = 1.15f;
        [Tooltip("Si está activo, el lanzamiento BAN apunta automáticamente hacia el Jefe activo o el enemigo volador más cercano con compensación de arco.")]
        [SerializeField] private bool autoAimBanAtTargets = true;
        [SerializeField, Range(0f, 0.6f)] private float horizontalAimInfluence = 0.28f;
        [SerializeField, Range(0f, 0.45f)] private float idleArcHorizontalTilt = 0.16f;

        [Header("Daño e Invulnerabilidad")]
        [SerializeField] private float invulnerabilityDuration = 1.5f;
        [SerializeField] private float blinkInterval = 0.1f;
        [SerializeField] private float hurtHopForce = 5.5f;

        [Header("Referencias Visuales y Audio (Opcionales)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip jumpSfx;
        [SerializeField] private AudioClip attackSfx;
        [SerializeField] private AudioClip hurtSfx;

        public bool IsInvulnerable => isHitInvulnerable || debugGodMode || parryGraceTimer > 0f;
        public int FacingDirection { get; private set; } = 1;
        public bool IsGrounded => isGrounded;
        public bool IsCrouching { get; private set; }
        public bool IsMoving => Mathf.Abs(moveInput) > 0.05f;
        public bool IsAttacking => attackAnimTimer > 0f || (swingHitbox != null && swingHitbox.IsSwinging);
        public float VerticalVelocity => rb != null ? GetVelocity().y : 0f;
        public int CurrentWeaponIndex { get; private set; }
        public WeaponConfig CurrentWeapon =>
            (availableWeapons != null && availableWeapons.Count > 0)
                ? availableWeapons[Mathf.Clamp(CurrentWeaponIndex, 0, availableWeapons.Count - 1)]
                : null;

        private Rigidbody2D rb;
        private BoxCollider2D boxCollider;
        private Vector2 standingColliderSize;
        private Vector2 standingColliderOffset;
        private Camera mainCamera;
        private float moveInput;
        private bool crouchInputHeld;
        private bool isGrounded;
        private bool isHitInvulnerable;
        private bool debugGodMode;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private float attackCooldownTimer;
        private float swingCooldownTimer;
        private float parryGraceTimer;
        private float attackAnimTimer;
        private float activeAttackCooldownDuration = 1.0f;
        private Coroutine invulnerabilityRoutine;
        private Vector3 baseScale;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null)
            {
                standingColliderSize = boxCollider.size;
                standingColliderOffset = boxCollider.offset;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (swingHitbox == null)
            {
                swingHitbox = GetComponentInChildren<PadelSwingHitbox2D>();
                if (swingHitbox == null) swingHitbox = gameObject.AddComponent<PadelSwingHitbox2D>();
            }

            if (groundLayer.value == 0)
            {
                int layerIndex = LayerMask.NameToLayer(GameTagsAndLayers.LayerGround);
                if (layerIndex >= 0) groundLayer = 1 << layerIndex;
            }

            mainCamera = Camera.main;
            baseScale = transform.localScale;
        }

        private void Start()
        {
            if (availableWeapons != null && availableWeapons.Count > 0)
            {
                int defaultIdx = FindDefaultBanWeaponIndex();
                int savedIdx = PlayerPrefs.HasKey(GameTagsAndLayers.PrefSelectedWeapon)
                    ? PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedWeapon, defaultIdx)
                    : defaultIdx;
                SelectWeapon(Mathf.Clamp(savedIdx, 0, availableWeapons.Count - 1), savePref: false);
            }
        }

        private int FindDefaultBanWeaponIndex()
        {
            if (availableWeapons == null) return 0;
            for (int i = 0; i < availableWeapons.Count; i++)
            {
                if (availableWeapons[i] != null && availableWeapons[i].weaponId == "ban_hammer")
                {
                    return i;
                }
            }
            return 0;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning)
            {
                moveInput = 0f;
                crouchInputHeld = false;
                return;
            }

            ReadInputs();
            UpdateTimers();
            UpdateCrouchState();
            HandleWeaponSwitchInput();
            HandleJump();
            HandleSpecialAttack();
            UpdateFacing();
            RecoverScale();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayRunning)
            {
                Vector2 vel = GetVelocity();
                vel.x = 0f;
                SetVelocity(vel);
                return;
            }

            CheckGround();
            ApplyHorizontalMovement();
            ClampPositionIfNeeded();
        }

        private void ReadInputs()
        {
            // Controles PC exactos: Izq (A / ←), Der (D / →), Saltar (↑ / W), Agacharse (S / ↓), Golpear/Parry bombas (ESPACIO)
            float keyboardX = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) keyboardX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) keyboardX += 1f;

            float touchX = MobileInputBridge.Instance != null ? MobileInputBridge.Instance.HorizontalAxis : 0f;
            moveInput = Mathf.Clamp(keyboardX + touchX, -1f, 1f);

            bool keyboardCrouch = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool touchCrouch = MobileInputBridge.Instance != null && MobileInputBridge.Instance.IsCrouchHeld;
            crouchInputHeld = keyboardCrouch || touchCrouch;

            bool jumpPressed = Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.W)
                || (MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeJumpDown());

            if (jumpPressed)
            {
                jumpBufferCounter = jumpBufferTime;
            }
        }

        private void UpdateCrouchState()
        {
            bool shouldCrouch = isGrounded && crouchInputHeld;
            if (shouldCrouch == IsCrouching) return;

            IsCrouching = shouldCrouch;
            if (boxCollider != null)
            {
                if (IsCrouching)
                {
                    float newHeight = standingColliderSize.y * crouchColliderHeightRatio;
                    float heightDelta = standingColliderSize.y - newHeight;
                    boxCollider.size = new Vector2(standingColliderSize.x, newHeight);
                    boxCollider.offset = new Vector2(standingColliderOffset.x, standingColliderOffset.y - heightDelta * 0.5f);
                }
                else
                {
                    boxCollider.size = standingColliderSize;
                    boxCollider.offset = standingColliderOffset;
                }
            }
        }

        private void HandleWeaponSwitchInput()
        {
            if (availableWeapons == null || availableWeapons.Count <= 1) return;

            if (Input.GetKeyDown(KeyCode.E) || (MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeCycleWeaponDown()))
            {
                CycleWeapon(1);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Q))
            {
                CycleWeapon(-1);
                return;
            }

            for (int i = 0; i < Mathf.Min(availableWeapons.Count, 5); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectWeapon(i, savePref: true);
                    return;
                }
            }
        }

        public void CycleWeapon(int step)
        {
            if (availableWeapons == null || availableWeapons.Count == 0) return;
            int count = availableWeapons.Count;
            for (int attempt = 1; attempt <= count; attempt++)
            {
                int candidate = (CurrentWeaponIndex + step * attempt + count * 4) % count;
                if (IsWeaponUnlocked(availableWeapons[candidate]))
                {
                    SelectWeapon(candidate, savePref: true);
                    return;
                }
            }
        }

        public bool SelectWeapon(int index, bool savePref = true)
        {
            if (availableWeapons == null || index < 0 || index >= availableWeapons.Count) return false;
            WeaponConfig candidate = availableWeapons[index];
            if (!IsWeaponUnlocked(candidate)) return false;

            CurrentWeaponIndex = index;
            if (savePref)
            {
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedWeapon, CurrentWeaponIndex);
                PlayerPrefs.Save();
            }

            GameManager.Instance?.NotifyActiveWeaponChanged(candidate);
            return true;
        }

        public bool IsWeaponUnlocked(WeaponConfig weapon)
        {
            if (weapon == null) return false;
            if (unlockAllWeaponsForTesting || weapon.unlockCostBills <= 0) return true;
            int bank = GameManager.Instance != null
                ? GameManager.Instance.TotalBankBills
                : PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);
            return bank >= weapon.unlockCostBills;
        }

        private void UpdateTimers()
        {
            if (isGrounded)
            {
                coyoteCounter = coyoteTime;
            }
            else
            {
                coyoteCounter -= Time.deltaTime;
            }

            if (jumpBufferCounter > 0f)
            {
                jumpBufferCounter -= Time.deltaTime;
            }

            if (attackAnimTimer > 0f)
            {
                attackAnimTimer = Mathf.Max(0f, attackAnimTimer - Time.deltaTime);
            }

            if (swingCooldownTimer > 0f)
            {
                swingCooldownTimer = Mathf.Max(0f, swingCooldownTimer - Time.deltaTime);
            }

            if (parryGraceTimer > 0f)
            {
                parryGraceTimer = Mathf.Max(0f, parryGraceTimer - Time.deltaTime);
            }

            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - Time.deltaTime);
                if (GameManager.Instance != null)
                {
                    float denom = Mathf.Max(0.05f, activeAttackCooldownDuration);
                    GameManager.Instance.NotifyAttackCooldown(attackCooldownTimer / denom);
                }
            }
        }

        private void CheckGround()
        {
            Vector2 origin = groundCheckPoint != null
                ? (Vector2)groundCheckPoint.position
                : (Vector2)transform.position + Vector2.down * 0.65f;

            isGrounded = Physics2D.OverlapBox(origin, groundCheckSize, 0f, groundLayer) != null;
        }

        private void ApplyHorizontalMovement()
        {
            Vector2 vel = GetVelocity();
            float speedCap = IsCrouching ? moveSpeed * crouchMoveMultiplier : moveSpeed;
            float targetVx = moveInput * speedCap;
            float rate = Mathf.Abs(targetVx) > 0.01f ? acceleration : deceleration;
            vel.x = Mathf.MoveTowards(vel.x, targetVx, rate * Time.fixedDeltaTime);
            SetVelocity(vel);
        }

        private void HandleJump()
        {
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                Vector2 vel = GetVelocity();
                vel.y = jumpForce;
                SetVelocity(vel);

                jumpBufferCounter = 0f;
                coyoteCounter = 0f;

                // Pequeño efecto squash & stretch arcade
                transform.localScale = new Vector3(baseScale.x * 0.88f, baseScale.y * 1.15f, baseScale.z);
                PlaySfx(jumpSfx);
            }

            // Altura variable al soltar salto antes de tiempo (teclado Flecha Arriba / W o táctil)
            bool jumpReleased = Input.GetKeyUp(KeyCode.UpArrow)
                || Input.GetKeyUp(KeyCode.W)
                || (MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeJumpUp());

            if (jumpReleased && GetVelocity().y > 0f)
            {
                Vector2 vel = GetVelocity();
                vel.y *= 0.55f;
                SetVelocity(vel);
            }
        }

        private void HandleSpecialAttack()
        {
            // 1. Golpe / Parry cuerpo a cuerpo con pala de pádel o arma de gym (ESPACIO en PC)
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TriggerMeleeSwing();
            }

            // 2. Lanzar BAN / Arma a distancia (tecla B en PC o botón táctil BAN! en Android)
            bool touchAttack = MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeAttackDown();
            if (touchAttack)
            {
                // En Android el botón táctil BAN! también ejecuta barrido parry si hay bombas o jefe cerca
                TriggerMeleeSwing();
            }

            bool banPressed = Input.GetKeyDown(KeyCode.B) || touchAttack;
            if (!banPressed || attackCooldownTimer > 0f) return;
            TriggerBanAttack();
        }

        public void TriggerMeleeSwing()
        {
            if (swingCooldownTimer > 0f) return;

            swingCooldownTimer = swingCooldown;
            attackAnimTimer = 0.24f;

            // Impulso visual de bateo / swing arcade
            transform.localScale = new Vector3(baseScale.x * 1.18f, baseScale.y * 0.9f, baseScale.z);

            int meleeDmg = Mathf.Max(1, meleeSwingDamage);
            if (swingHitbox != null)
            {
                swingHitbox.ExecuteSwing(FacingDirection, this, meleeDmg);
            }

            PlaySfx(attackSfx);
        }

        public void GrantBriefParryGrace(float duration)
        {
            parryGraceTimer = Mathf.Max(parryGraceTimer, duration);
        }

        public void TriggerBanAttack()
        {
            if (attackCooldownTimer > 0f || banProjectilePrefab == null) return;

            WeaponConfig weapon = CurrentWeapon;
            Vector3 spawnPos = attackOrigin != null
                ? attackOrigin.position
                : transform.position + Vector3.up * 0.85f;

            float projSpeed = weapon != null ? weapon.projectileSpeed : banProjectilePrefab.Speed;
            float projGravity = weapon != null ? weapon.gravityPull : banProjectilePrefab.GravityPull;
            Vector2 baseAimDir = ComputeBanAimDirection(spawnPos, projSpeed, projGravity);

            int count = weapon != null ? Mathf.Max(1, weapon.projectileCount) : 1;
            float spread = weapon != null ? weapon.spreadAngle : 14f;

            for (int i = 0; i < count; i++)
            {
                float angleOffset = count > 1 ? (i - (count - 1) * 0.5f) * spread : 0f;
                Vector2 dir = Quaternion.Euler(0f, 0f, angleOffset) * baseAimDir;
                BanProjectile2D projectile = Instantiate(banProjectilePrefab, spawnPos, Quaternion.identity);
                if (weapon != null)
                {
                    projectile.Configure(weapon, dir);
                }
                else
                {
                    projectile.Launch(dir);
                }
            }

            activeAttackCooldownDuration = weapon != null ? weapon.cooldown : attackCooldown;
            attackCooldownTimer = activeAttackCooldownDuration;
            attackAnimTimer = 0.24f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.NotifyAttackCooldown(1f);
            }

            transform.localScale = new Vector3(baseScale.x * 1.14f, baseScale.y * 0.9f, baseScale.z);
            Color fxCol = weapon != null ? weapon.burstColor : new Color(0.18f, 0.92f, 0.35f);
            SimpleParticleBurst.Spawn(spawnPos, fxCol, 8, 3.4f, 0.26f);
            PlaySfx(weapon != null && weapon.throwSfx != null ? weapon.throwSfx : attackSfx);
        }

        private Vector2 ComputeBanAimDirection(Vector3 spawnPos, float projectileSpeed, float gravity)
        {
            if (autoAimBanAtTargets)
            {
                Transform target = FindBestAerialTarget(spawnPos);
                if (target != null)
                {
                    Vector2 toTarget = (Vector2)(target.position - spawnPos);
                    float dist = toTarget.magnitude;
                    float safeSpeed = Mathf.Max(2.5f, projectileSpeed);
                    float flightTime = Mathf.Clamp(dist / safeSpeed, 0.15f, 1.35f);

                    // Compensación parabólica ligera para que el martillo trace un arco limpio hasta el objetivo
                    Vector2 compensated = toTarget + Vector2.up * (0.5f * gravity * flightTime * flightTime);
                    Vector2 dir = compensated.sqrMagnitude > 0.001f ? compensated.normalized : Vector2.up;
                    dir.y = Mathf.Max(dir.y, 0.28f);
                    return dir.normalized;
                }
            }

            float aimX = Mathf.Abs(moveInput) > 0.05f
                ? moveInput * horizontalAimInfluence
                : FacingDirection * idleArcHorizontalTilt;
            return new Vector2(aimX, 1f).normalized;
        }

        private Transform FindBestAerialTarget(Vector3 spawnPos)
        {
            if (mainCamera == null) mainCamera = Camera.main;
            float halfHeight = mainCamera != null ? mainCamera.orthographicSize : 4.4f;
            float halfWidth = mainCamera != null ? halfHeight * mainCamera.aspect : 7.82f;
            Vector3 camPos = mainCamera != null ? mainCamera.transform.position : Vector3.zero;

            // 1. Prioridad máxima: Jefe activo en pantalla
            BossController2D activeBoss = BossController2D.ActiveBoss;
            if (activeBoss != null && activeBoss.CurrentHealth > 0)
            {
                Vector3 bPos = activeBoss.transform.position;
                if (Mathf.Abs(bPos.x - camPos.x) <= halfWidth + 1.5f)
                {
                    return activeBoss.transform;
                }
            }

            // 2. Enemigo volador (helicóptero) más cercano dentro de pantalla
#if UNITY_6000_0_OR_NEWER
            FlyingEnemy[] enemies = FindObjectsByType<FlyingEnemy>(FindObjectsSortMode.None);
#else
            FlyingEnemy[] enemies = FindObjectsOfType<FlyingEnemy>();
#endif
            Transform best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < enemies.Length; i++)
            {
                FlyingEnemy enemy = enemies[i];
                if (enemy == null) continue;
                Vector3 ePos = enemy.transform.position;
                if (Mathf.Abs(ePos.x - camPos.x) > halfWidth + 0.8f) continue;

                float dSq = (ePos - spawnPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = enemy.transform;
                }
            }

            return best;
        }

        private void UpdateFacing()
        {
            if (Mathf.Abs(moveInput) > 0.05f)
            {
                FacingDirection = moveInput > 0f ? 1 : -1;
                if (spriteRenderer != null)
                {
                    spriteRenderer.flipX = FacingDirection < 0;
                }
            }
        }

        private void RecoverScale()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.deltaTime * 12f);
        }

        private void ClampPositionIfNeeded()
        {
            if (!clampToCameraBounds) return;
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            float halfHeight = mainCamera.orthographicSize;
            float halfWidth = halfHeight * mainCamera.aspect;
            float minX = mainCamera.transform.position.x - halfWidth + horizontalMargin;
            float maxX = mainCamera.transform.position.x + halfWidth - horizontalMargin;

            Vector3 pos = transform.position;
            float clampedX = Mathf.Clamp(pos.x, minX, maxX);
            if (!Mathf.Approximately(pos.x, clampedX))
            {
                pos.x = clampedX;
                transform.position = pos;
                Vector2 vel = GetVelocity();
                vel.x = 0f;
                SetVelocity(vel);
            }
        }

        public void TakeDamage(int amount = 1)
        {
            if (IsInvulnerable) return;
            if (GameManager.Instance != null && (!GameManager.Instance.IsGameActive || GameManager.Instance.IsGameOver)) return;

            // Retroceso visual y feedback inmediato
            Vector2 vel = GetVelocity();
            vel.y = Mathf.Max(vel.y, hurtHopForce);
            SetVelocity(vel);

            SimpleParticleBurst.Spawn(transform.position, new Color(1f, 0.2f, 0.2f), 14, 5.0f, 0.45f);
            if (CameraShake2D.Instance != null)
            {
                CameraShake2D.Instance.Shake(0.22f, 0.25f);
            }

            PlaySfx(hurtSfx);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ApplyPlayerDamage(amount);
            }

            if (gameObject.activeInHierarchy && (GameManager.Instance == null || !GameManager.Instance.IsGameOver))
            {
                if (invulnerabilityRoutine != null) StopCoroutine(invulnerabilityRoutine);
                invulnerabilityRoutine = StartCoroutine(InvulnerabilityBlinkRoutine());
            }
        }

        public void SetDebugInvulnerability(bool enabled)
        {
            debugGodMode = enabled;
        }

        private IEnumerator InvulnerabilityBlinkRoutine()
        {
            isHitInvulnerable = true;
            float elapsed = 0f;
            bool visible = true;

            while (elapsed < invulnerabilityDuration)
            {
                visible = !visible;
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = visible ? 1f : 0.28f;
                    spriteRenderer.color = c;
                }

                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            isHitInvulnerable = false;
            invulnerabilityRoutine = null;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
            }
        }

        private Vector2 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        private void SetVelocity(Vector2 value)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = value;
#else
            rb.velocity = value;
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 origin = groundCheckPoint != null
                ? (Vector2)groundCheckPoint.position
                : (Vector2)transform.position + Vector2.down * 0.65f;

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(origin, groundCheckSize);
        }
    }
}
