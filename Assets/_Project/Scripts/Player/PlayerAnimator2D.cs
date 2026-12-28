using System.Collections.Generic;
using UnityEngine;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.Player
{
    /// <summary>
    /// Controla la vestimenta activa (CharacterSkinConfig) y las animaciones 2D de ImArixu:
    /// Idle (respiración suave), Caminar (ciclo de sprites + trote), Saltar, Agacharse y Atacar.
    /// Permite cambiar entre los distintos estilos con la tecla C o desde el Menú/Pausa.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    public class PlayerAnimator2D : MonoBehaviour
    {
        [Header("Estilos / Vestimentas Disponibles")]
        [SerializeField] private List<CharacterSkinConfig> availableSkins = new List<CharacterSkinConfig>();
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Ritmo de Animación")]
        [SerializeField] private float walkFramesPerSecond = 8.5f;
        [SerializeField] private float walkBounceAmplitude = 0.05f;
        [SerializeField] private float idleBreatheAmplitude = 0.025f;
        [SerializeField] private float idleBreatheSpeed = 3.2f;

        public int CurrentSkinIndex { get; private set; }
        public CharacterSkinConfig CurrentSkin =>
            (availableSkins != null && availableSkins.Count > 0)
                ? availableSkins[Mathf.Clamp(CurrentSkinIndex, 0, availableSkins.Count - 1)]
                : null;

        private PlayerController2D player;
        private float walkAnimTimer;
        private int walkFrameIndex;
        private Vector3 baseVisualLocalPos;
        private Vector3 baseVisualLocalScale;

        private void Awake()
        {
            player = GetComponent<PlayerController2D>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                baseVisualLocalPos = spriteRenderer.transform.localPosition;
                baseVisualLocalScale = spriteRenderer.transform.localScale;
            }
        }

        private void Start()
        {
            if (availableSkins != null && availableSkins.Count > 0)
            {
                int savedSkin = Mathf.Clamp(PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedSkin, 0), 0, availableSkins.Count - 1);
                if (!SkinUnlockManager.IsSkinUnlocked(availableSkins[savedSkin]))
                {
                    savedSkin = 0;
                }
                SelectSkin(savedSkin, savePref: false);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && (GameManager.Instance.IsPaused || GameManager.Instance.IsLevelCleared))
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                CycleSkin(1);
            }

            UpdateAnimationFrame();
        }

        public void CycleSkin(int step = 1)
        {
            if (availableSkins == null || availableSkins.Count <= 1) return;
            int count = availableSkins.Count;
            for (int attempt = 1; attempt <= count; attempt++)
            {
                int candidate = (CurrentSkinIndex + step * attempt + count * 4) % count;
                if (SkinUnlockManager.IsSkinUnlocked(availableSkins[candidate]))
                {
                    SelectSkin(candidate, savePref: true);
                    return;
                }
            }
        }

        public void SelectSkin(int index, bool savePref = true)
        {
            if (availableSkins == null || index < 0 || index >= availableSkins.Count) return;
            if (!SkinUnlockManager.IsSkinUnlocked(availableSkins[index])) return;

            CurrentSkinIndex = index;
            if (savePref)
            {
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedSkin, CurrentSkinIndex);
                PlayerPrefs.Save();
            }

            ApplySpriteSafe(CurrentSkin != null ? CurrentSkin.idleSprite : null);
            GameManager.Instance?.NotifySkinChanged(CurrentSkin);
        }

        private void UpdateAnimationFrame()
        {
            CharacterSkinConfig skin = CurrentSkin;
            if (skin == null || spriteRenderer == null || player == null) return;

            bool isDedicatedVisualChild = spriteRenderer.transform != transform;
            Vector3 visualScale = baseVisualLocalScale;
            Vector3 visualPos = baseVisualLocalPos;

            // 1. Agachada (Crouch / Duck)
            if (player.IsCrouching)
            {
                if (skin.crouchSprite != null)
                {
                    ApplySpriteSafe(skin.crouchSprite);
                }
                else
                {
                    ApplySpriteSafe(skin.idleSprite);
                    if (isDedicatedVisualChild)
                    {
                        visualScale = new Vector3(baseVisualLocalScale.x * 1.12f, baseVisualLocalScale.y * 0.72f, baseVisualLocalScale.z);
                        visualPos = baseVisualLocalPos + Vector3.down * 0.22f;
                    }
                }
            }
            // 2. Saltando / En el aire (Jump)
            else if (!player.IsGrounded)
            {
                ApplySpriteSafe(skin.jumpSprite != null ? skin.jumpSprite : skin.idleSprite);
            }
            // 3. Atacando / Lanzando arma
            else if (player.IsAttacking && skin.attackSprite != null)
            {
                ApplySpriteSafe(skin.attackSprite);
            }
            // 4. Caminando / Corriendo (Walk cycle)
            else if (player.IsMoving)
            {
                if (skin.walkSprites != null && skin.walkSprites.Length > 0)
                {
                    walkAnimTimer += Time.deltaTime * walkFramesPerSecond;
                    if (walkAnimTimer >= 1f)
                    {
                        walkAnimTimer -= 1f;
                        walkFrameIndex = (walkFrameIndex + 1) % skin.walkSprites.Length;
                    }
                    Sprite walkFrame = skin.walkSprites[walkFrameIndex];
                    ApplySpriteSafe(walkFrame != null ? walkFrame : skin.idleSprite);
                }
                else
                {
                    ApplySpriteSafe(skin.idleSprite);
                }

                if (isDedicatedVisualChild)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(Time.time * 14f)) * walkBounceAmplitude;
                    visualPos = baseVisualLocalPos + Vector3.up * bounce;
                }
            }
            // 5. Idle (respiración cartoon sutil)
            else
            {
                walkAnimTimer = 0f;
                walkFrameIndex = 0;
                ApplySpriteSafe(skin.idleSprite);

                if (isDedicatedVisualChild)
                {
                    float breathe = Mathf.Sin(Time.time * idleBreatheSpeed) * idleBreatheAmplitude;
                    visualScale = new Vector3(baseVisualLocalScale.x * (1f - breathe * 0.5f), baseVisualLocalScale.y * (1f + breathe), baseVisualLocalScale.z);
                }
            }

            if (isDedicatedVisualChild)
            {
                spriteRenderer.transform.localScale = Vector3.Lerp(spriteRenderer.transform.localScale, visualScale, Time.deltaTime * 18f);
                spriteRenderer.transform.localPosition = Vector3.Lerp(spriteRenderer.transform.localPosition, visualPos, Time.deltaTime * 18f);
            }
        }

        private void ApplySpriteSafe(Sprite target)
        {
            if (target != null && spriteRenderer != null && spriteRenderer.sprite != target)
            {
                spriteRenderer.sprite = target;
            }
        }
    }
}
