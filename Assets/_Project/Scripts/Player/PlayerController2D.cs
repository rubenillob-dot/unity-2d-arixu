using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using Arixu.Core;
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
        [SerializeField] private float moveSpeed = 8.5f;
        [SerializeField] private float acceleration = 70f;
        [SerializeField] private float deceleration = 80f;
        [SerializeField] private bool clampToCameraBounds = true;
        [SerializeField] private float horizontalMargin = 0.65f;

        [Header("Salto Arcade")]
        [SerializeField] private float jumpForce = 12.5f;
        [SerializeField] private float coyoteTime = 0.1f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.75f, 0.16f);
        [SerializeField] private LayerMask groundLayer;

        [Header("Ataque Especial (Lanzar BAN)")]
        [SerializeField] private BanProjectile2D banProjectilePrefab;
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private float attackCooldown = 1.15f;
        [SerializeField, Range(0f, 0.6f)] private float horizontalAimInfluence = 0.28f;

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

        public bool IsInvulnerable => isHitInvulnerable || debugGodMode;
        public int FacingDirection { get; private set; } = 1;

        private Rigidbody2D rb;
        private Camera mainCamera;
        private float moveInput;
        private bool isGrounded;
        private bool isHitInvulnerable;
        private bool debugGodMode;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private float attackCooldownTimer;
        private Coroutine invulnerabilityRoutine;
        private Vector3 baseScale;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (groundLayer.value == 0)
            {
                int layerIndex = LayerMask.NameToLayer(GameTagsAndLayers.LayerGround);
                if (layerIndex >= 0) groundLayer = 1 << layerIndex;
            }

            mainCamera = Camera.main;
            baseScale = transform.localScale;
        }

        private void Update()
        {
            if (GameManager.Instance != null && (!GameManager.Instance.IsGameActive || GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            ReadInputs();
            UpdateTimers();
            HandleJump();
            HandleSpecialAttack();
            UpdateFacing();
            RecoverScale();
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance != null && (!GameManager.Instance.IsGameActive || GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                SetVelocity(Vector2.zero);
                return;
            }

            CheckGround();
            ApplyHorizontalMovement();
            ClampPositionIfNeeded();
        }

        private void ReadInputs()
        {
            float keyboardX = Input.GetAxisRaw("Horizontal");
            float touchX = MobileInputBridge.Instance != null ? MobileInputBridge.Instance.HorizontalAxis : 0f;
            moveInput = Mathf.Clamp(keyboardX + touchX, -1f, 1f);

            bool jumpPressed = Input.GetButtonDown("Jump")
                || Input.GetKeyDown(KeyCode.W)
                || Input.GetKeyDown(KeyCode.UpArrow)
                || (MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeJumpDown());

            if (jumpPressed)
            {
                jumpBufferCounter = jumpBufferTime;
            }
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

            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer = Mathf.Max(0f, attackCooldownTimer - Time.deltaTime);
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.NotifyAttackCooldown(attackCooldown > 0f ? attackCooldownTimer / attackCooldown : 0f);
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
            float targetVx = moveInput * moveSpeed;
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

            // Altura variable al soltar salto antes de tiempo (teclado o táctil)
            bool jumpReleased = Input.GetButtonUp("Jump")
                || Input.GetKeyUp(KeyCode.W)
                || Input.GetKeyUp(KeyCode.UpArrow)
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
            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool desktopMouseAttack = !Application.isMobilePlatform && !pointerOverUi && Input.GetMouseButtonDown(0);
            bool touchAttack = MobileInputBridge.Instance != null && MobileInputBridge.Instance.ConsumeAttackDown();

            bool attackPressed = Input.GetKeyDown(KeyCode.J)
                || Input.GetKeyDown(KeyCode.K)
                || Input.GetKeyDown(KeyCode.Z)
                || Input.GetKeyDown(KeyCode.X)
                || Input.GetKeyDown(KeyCode.LeftShift)
                || desktopMouseAttack
                || touchAttack;

            if (!attackPressed || attackCooldownTimer > 0f) return;
            TriggerBanAttack();
        }

        public void TriggerBanAttack()
        {
            if (attackCooldownTimer > 0f || banProjectilePrefab == null) return;

            Vector3 spawnPos = attackOrigin != null
                ? attackOrigin.position
                : transform.position + Vector3.up * 0.85f;

            BanProjectile2D projectile = Instantiate(banProjectilePrefab, spawnPos, Quaternion.identity);
            Vector2 aimDir = new Vector2(moveInput * horizontalAimInfluence, 1f).normalized;
            projectile.Launch(aimDir);

            attackCooldownTimer = attackCooldown;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.NotifyAttackCooldown(1f);
            }

            transform.localScale = new Vector3(baseScale.x * 1.14f, baseScale.y * 0.9f, baseScale.z);
            SimpleParticleBurst.Spawn(spawnPos, new Color(0.95f, 0.25f, 0.45f), 6, 3.2f, 0.25f);
            PlaySfx(attackSfx);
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
