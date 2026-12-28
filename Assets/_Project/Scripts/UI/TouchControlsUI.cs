using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Arixu.Core;
using Arixu.Player;

namespace Arixu.UI
{
    public enum TouchControlAction
    {
        MoveLeft,
        MoveRight,
        Jump,
        SpecialAttackBan,
        CycleWeapon,
        Crouch
    }

    /// <summary>
    /// Botón táctil sensible a pulsación inmediata (PointerDown / PointerUp / PointerExit)
    /// para controles arcade con cero latencia en Android y pruebas con ratón en el Editor.
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private TouchControlAction action = TouchControlAction.MoveLeft;
        [SerializeField] private float pressedScale = 0.9f;
        [SerializeField] private float normalAlpha = 0.82f;
        [SerializeField] private float pressedAlpha = 1f;

        private MobileInputBridge bridge;
        private Graphic targetGraphic;
        private Vector3 baseScale;
        private bool isPressed;

        public void Configure(TouchControlAction controlAction, MobileInputBridge inputBridge)
        {
            action = controlAction;
            bridge = inputBridge;
        }

        private void Awake()
        {
            baseScale = transform.localScale;
            targetGraphic = GetComponent<Graphic>();
            SetVisualState(false);
        }

        private void OnDisable()
        {
            if (isPressed)
            {
                ReleaseAction();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            EnsureBridge();
            isPressed = true;
            SetVisualState(true);

            if (bridge == null) return;

            switch (action)
            {
                case TouchControlAction.MoveLeft:
                    bridge.SetLeftHeld(true);
                    break;
                case TouchControlAction.MoveRight:
                    bridge.SetRightHeld(true);
                    break;
                case TouchControlAction.Jump:
                    bridge.TriggerJumpDown();
                    break;
                case TouchControlAction.SpecialAttackBan:
                    bridge.TriggerAttackDown();
                    break;
                case TouchControlAction.CycleWeapon:
                    bridge.TriggerCycleWeaponDown();
                    break;
                case TouchControlAction.Crouch:
                    bridge.SetCrouchHeld(true);
                    break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isPressed) ReleaseAction();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Para botones mantenidos (dirección y agacharse), soltar al deslizar el dedo fuera evita bloqueos
            if (isPressed && (action == TouchControlAction.MoveLeft || action == TouchControlAction.MoveRight || action == TouchControlAction.Crouch))
            {
                ReleaseAction();
            }
        }

        private void ReleaseAction()
        {
            EnsureBridge();
            isPressed = false;
            SetVisualState(false);

            if (bridge == null) return;

            switch (action)
            {
                case TouchControlAction.MoveLeft:
                    bridge.SetLeftHeld(false);
                    break;
                case TouchControlAction.MoveRight:
                    bridge.SetRightHeld(false);
                    break;
                case TouchControlAction.Crouch:
                    bridge.SetCrouchHeld(false);
                    break;
                case TouchControlAction.Jump:
                    bridge.TriggerJumpUp();
                    break;
            }
        }

        private void EnsureBridge()
        {
            if (bridge == null) bridge = MobileInputBridge.Instance;
        }

        private void SetVisualState(bool pressed)
        {
            transform.localScale = pressed ? baseScale * pressedScale : baseScale;
            if (targetGraphic != null)
            {
                Color c = targetGraphic.color;
                c.a = pressed ? pressedAlpha : normalAlpha;
                targetGraphic.color = c;
            }
        }
    }

    /// <summary>
    /// Gestiona el grupo completo de controles táctiles (Izquierda, Derecha, Saltar y BAN)
    /// en Android y permite visualizarlos en el Editor para pruebas rápidas.
    /// </summary>
    public class TouchControlsUI : MonoBehaviour
    {
        [Header("Visibilidad")]
        [Tooltip("Actívalo para ver y probar los botones táctiles con ratón o Device Simulator en el Editor.")]
        [SerializeField] private bool showInEditorForTesting = true;
        [SerializeField] private GameObject controlsRoot;

        [Header("Puente de Entrada")]
        [SerializeField] private MobileInputBridge inputBridge;

        [Header("Botones Táctiles")]
        [SerializeField] private TouchHoldButton leftButton;
        [SerializeField] private TouchHoldButton rightButton;
        [SerializeField] private TouchHoldButton crouchButton;
        [SerializeField] private TouchHoldButton jumpButton;
        [SerializeField] private TouchHoldButton banButton;
        [SerializeField] private TouchHoldButton cycleWeaponButton;
        [SerializeField] private Image banCooldownOverlay;

        private void Awake()
        {
            if (controlsRoot == null) controlsRoot = gameObject;
            if (inputBridge == null) inputBridge = GetComponent<MobileInputBridge>();
            if (inputBridge == null) inputBridge = gameObject.AddComponent<MobileInputBridge>();

            if (leftButton != null) leftButton.Configure(TouchControlAction.MoveLeft, inputBridge);
            if (rightButton != null) rightButton.Configure(TouchControlAction.MoveRight, inputBridge);
            if (crouchButton != null) crouchButton.Configure(TouchControlAction.Crouch, inputBridge);
            if (jumpButton != null) jumpButton.Configure(TouchControlAction.Jump, inputBridge);
            if (banButton != null) banButton.Configure(TouchControlAction.SpecialAttackBan, inputBridge);
            if (cycleWeaponButton != null) cycleWeaponButton.Configure(TouchControlAction.CycleWeapon, inputBridge);

            ApplyVisibility();
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAttackCooldownChanged += UpdateBanOverlay;
                GameManager.Instance.OnPauseChanged += HandlePauseChanged;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAttackCooldownChanged -= UpdateBanOverlay;
                GameManager.Instance.OnAttackCooldownChanged += UpdateBanOverlay;
                GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
                GameManager.Instance.OnPauseChanged += HandlePauseChanged;
            }

            UpdateBanOverlay(0f);
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAttackCooldownChanged -= UpdateBanOverlay;
                GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
            }

            inputBridge?.ResetInputs();
        }

        private void ApplyVisibility()
        {
            bool visible = Application.isMobilePlatform || showInEditorForTesting;
            if (controlsRoot != null)
            {
                controlsRoot.SetActive(visible);
            }
        }

        private void HandlePauseChanged(bool isPaused)
        {
            if (isPaused)
            {
                inputBridge?.ResetInputs();
            }
        }

        private void UpdateBanOverlay(float normalizedRemaining)
        {
            if (banCooldownOverlay != null)
            {
                banCooldownOverlay.fillAmount = Mathf.Clamp01(normalizedRemaining);
            }
        }

        public void SetVisibleInEditor(bool visible)
        {
            showInEditorForTesting = visible;
            ApplyVisibility();
        }
    }
}
