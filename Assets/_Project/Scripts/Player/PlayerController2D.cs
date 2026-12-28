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
        [SerializeField] private float moveSpeed = 9.4f;
        [SerializeField] private float acceleration = 78f;
        [SerializeField] private float deceleration = 88f;
        [SerializeField] private bool clampToCameraBounds = true;
        [SerializeField] private float horizontalMargin = 0.75f;

        [Header("Salto y Agacharse (Crouch)")]
        [SerializeField] private float jumpForce = 14.2f;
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
        [Tooltip("Si está activo, Q/E y el botón táctil ARMA alternan solo entre el Martillo BAN inicial y las armas recogidas en esta partida.")]
        [SerializeField] private bool restrictCyclingToCollectedInRun = true;
        [Tooltip("Si está activo, todas las armas están desbloqueadas para probarlas al instante; desactívalo para exigir billetes ($).")]
        [SerializeField] private bool unlockAllWeaponsForTesting = true;
        [SerializeField] private float attackCooldown = 1.15f;
        [Tooltip("Muestra el sprite del arma equipada junto a AttackOrigin para ver el cambio de arma al instante.")]
        [SerializeField] private bool showEquippedWeaponAtOrigin = true;
        [SerializeField] private Vector2 originWeaponVisualOffset = new Vector2(0.62f, -0.34f);
        [SerializeField] private float originWeaponVisualScale = 0.58f;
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
        private float activeAttackCooldownDuration = 1.15f;
        private Coroutine invulnerabilityRoutine;
        private bool hitBlinkVisible = true;
        private float speedTrailTimer;
        private Vector3 baseScale;
        private SpriteRenderer originWeaponRenderer;
        private readonly HashSet<WeaponConfig> collectedWeaponsInRun = new HashSet<WeaponConfig>();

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
            EnsureOriginWeaponVisual();

            if (availableWeapons != null && availableWeapons.Count > 0)
            {
                int defaultIdx = FindDefaultBanWeaponIndex();
                WeaponConfig starter = availableWeapons[defaultIdx];
                if (starter != null) collectedWeaponsInRun.Add(starter);

                int targetIdx = defaultIdx;
                if (!restrictCyclingToCollectedInRun && PlayerPrefs.HasKey(GameTagsAndLayers.PrefSelectedWeapon))
                {
                    targetIdx = Mathf.Clamp(PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedWeapon, defaultIdx), 0, availableWeapons.Count - 1);
                }

                SelectWeapon(targetIdx, savePref: false);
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
            UpdateOriginWeaponVisualTransform();
            UpdatePowerUpVisuals();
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
                if (CanEquipWeaponInRun(availableWeapons[candidate]))
                {
                    SelectWeapon(candidate, savePref: !restrictCyclingToCollectedInRun);
                    return;
                }
            }
        }

        public bool SelectWeapon(int index, bool savePref = true)
        {
            if (availableWeapons == null || index < 0 || index >= availableWeapons.Count) return false;
            WeaponConfig candidate = availableWeapons[index];
            if (!CanEquipWeaponInRun(candidate)) return false;

            CurrentWeaponIndex = index;
            if (savePref)
            {
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedWeapon, CurrentWeaponIndex);
                PlayerPrefs.Save();
            }

            ApplyEquippedWeaponProfile(candidate);
            GameManager.Instance?.NotifyActiveWeaponChanged(candidate);
            return true;
        }

        /// <summary>
        /// Llamado por WeaponDropPickup al recoger una cápsula de arma en partida:
        /// añade el arma al inventario de la run y la equipa de forma inmediata.
        /// </summary>
        public void EquipWeaponFromDrop(WeaponConfig weapon)
        {
            if (weapon == null) return;
            if (availableWeapons == null) availableWeapons = new List<WeaponConfig>();

            int index = availableWeapons.IndexOf(weapon);
            if (index < 0)
            {
                availableWeapons.Add(weapon);
                index = availableWeapons.Count - 1;
            }

            collectedWeaponsInRun.Add(weapon);
            CurrentWeaponIndex = index;

            // Permite probar el arma nueva casi de inmediato respetando una breve ventana anti-spam
            if (attackCooldownTimer > 0.15f)
            {
                attackCooldownTimer = 0.15f;
                GameManager.Instance?.NotifyAttackCooldown(0.15f / Mathf.Max(0.05f, activeAttackCooldownDuration));
            }

            ApplyEquippedWeaponProfile(weapon);
            transform.localScale = new Vector3(baseScale.x * 1.15f, baseScale.y * 1.12f, baseScale.z);
            GameManager.Instance?.NotifyActiveWeaponChanged(weapon);
        }

        private bool CanEquipWeaponInRun(WeaponConfig weapon)
        {
            if (weapon == null) return false;
            if (restrictCyclingToCollectedInRun)
            {
                return collectedWeaponsInRun.Contains(weapon);
            }
            return IsWeaponUnlocked(weapon);
        }

        private void ApplyEquippedWeaponProfile(WeaponConfig weapon)
        {
            if (swingHitbox != null)
            {
                swingHitbox.ApplyWeaponProfile(weapon);
            }

            if (!showEquippedWeaponAtOrigin) return;
            EnsureOriginWeaponVisual();
            if (originWeaponRenderer == null) return;

            Sprite icon = weapon != null ? (weapon.iconSprite != null ? weapon.iconSprite : weapon.projectileSprite) : null;
            originWeaponRenderer.sprite = icon;
            originWeaponRenderer.enabled = icon != null;
            if (icon != null && icon.bounds.size.sqrMagnitude > 0.001f)
            {
                float maxDim = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
                float normalized = originWeaponVisualScale / maxDim;
                originWeaponRenderer.transform.localScale = new Vector3(normalized, normalized, 1f);
            }
        }

        private void EnsureOriginWeaponVisual()
        {
            if (!showEquippedWeaponAtOrigin || originWeaponRenderer != null) return;

            Transform parent = attackOrigin != null ? attackOrigin : transform;
            Transform existing = parent.Find("EquippedWeaponVisual");
            GameObject obj = existing != null ? existing.gameObject : new GameObject("EquippedWeaponVisual");
            obj.transform.SetParent(parent, false);

            originWeaponRenderer = obj.GetComponent<SpriteRenderer>();
            if (originWeaponRenderer == null) originWeaponRenderer = obj.AddComponent<SpriteRenderer>();
            originWeaponRenderer.sortingLayerName = GameTagsAndLayers.SortingPlayer;
            originWeaponRenderer.sortingOrder = 11;
        }

        private void UpdateOriginWeaponVisualTransform()
        {
            if (originWeaponRenderer == null || !originWeaponRenderer.enabled) return;

            float bob = Mathf.Sin(Time.time * 4.5f) * 0.04f;
            float crouchY = IsCrouching ? -0.35f : 0f;
            originWeaponRenderer.transform.localPosition = new Vector3(
                originWeaponVisualOffset.x * FacingDirection,
                originWeaponVisualOffset.y + bob + crouchY,
                0f);
            originWeaponRenderer.flipX = FacingDirection < 0;
        }

        private void UpdatePowerUpVisuals()
        {
            if (spriteRenderer == null) return;

            PowerUpManager pm = PowerUpManager.Instance;
            bool invisible = pm != null && pm.IsInvisible;
            float speedMult = pm != null ? pm.SpeedMultiplier : 1f;

            float baseAlpha = 1f;
            Color targetColor = Color.white;

            if (invisible)
            {
                float ghostPulse = Mathf.Sin(Time.time * 7.5f) * 0.06f;
                baseAlpha = Mathf.Clamp(pm.InvisibilityAlpha + ghostPulse, 0.22f, 0.55f);
                targetColor = new Color(0.80f, 0.90f, 1f, baseAlpha);
            }

            if (isHitInvulnerable && !hitBlinkVisible)
            {
                targetColor.a = Mathf.Min(baseAlpha, 0.22f);
            }

            spriteRenderer.color = targetColor;

            if (originWeaponRenderer != null && originWeaponRenderer.enabled)
            {
                Color wCol = originWeaponRenderer.color;
                wCol.a = targetColor.a;
                originWeaponRenderer.color = wCol;
            }

            if (speedMult > 1.05f && IsMoving)
            {
                speedTrailTimer -= Time.deltaTime;
                if (speedTrailTimer <= 0f)
                {
                    speedTrailTimer = 0.09f;
                    SimpleParticleBurst.Spawn(transform.position + Vector3.down * 0.45f, new Color(1f, 0.84f, 0.1f), 2, 1.8f, 0.22f);
                }
            }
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
            float speedBoost = PowerUpManager.Instance != null ? PowerUpManager.Instance.SpeedMultiplier : 1f;
            float speedCap = (IsCrouching ? moveSpeed * crouchMoveMultiplier : moveSpeed) * speedBoost;
            float targetVx = moveInput * speedCap;
            float rate = (Mathf.Abs(targetVx) > 0.01f ? acceleration : deceleration) * Mathf.Max(1f, speedBoost);
            vel.x = Mathf.MoveTowards(vel.x, targetVx, rate * Time.fixedDeltaTime);
            SetVelocity(vel);
        }

        private void HandleJump()
        {
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                float jumpBoost = PowerUpManager.Instance != null ? PowerUpManager.Instance.JumpMultiplier : 1f;
                Vector2 vel = GetVelocity();
                vel.y = jumpForce * jumpBoost;
                SetVelocity(vel);

                jumpBufferCounter = 0f;
                coyoteCounter = 0f;

                // Pequeño efecto squash & stretch arcade (+ chispa extra si Súper Salto está activo)
                transform.localScale = new Vector3(baseScale.x * 0.88f, baseScale.y * 1.15f, baseScale.z);
                if (jumpBoost > 1.05f)
                {
                    SimpleParticleBurst.Spawn(transform.position + Vector3.down * 0.7f, new Color(0f, 0.9f, 1f), 8, 3.6f, 0.28f);
                }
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

            int meleeDmg = CurrentWeapon != null
                ? Mathf.Max(1, CurrentWeapon.meleeDamage)
                : Mathf.Max(1, meleeSwingDamage);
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

        public void TakeDamage(int amount = 1, DamageSourceKind damageSource = DamageSourceKind.NormalHazard)
        {
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.ShouldIgnoreDamage(damageSource))
            {
                SimpleParticleBurst.Spawn(transform.position, new Color(0.68f, 0.45f, 1f), 6, 3.0f, 0.25f);
                return;
            }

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
            hitBlinkVisible = true;

            while (elapsed < invulnerabilityDuration)
            {
                hitBlinkVisible = !hitBlinkVisible;
                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            hitBlinkVisible = true;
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
