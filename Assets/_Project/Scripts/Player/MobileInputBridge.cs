using UnityEngine;

namespace Arixu.Player
{
    /// <summary>
    /// Puente desacoplado entre los botones táctiles en pantalla (TouchControlsUI)
    /// y PlayerController2D. Permite multi-touch (moverse + saltar/atacar a la vez)
    /// manteniendo total compatibilidad simultánea con teclado en el Editor.
    /// </summary>
    public class MobileInputBridge : MonoBehaviour
    {
        public static MobileInputBridge Instance { get; private set; }

        private bool leftHeld;
        private bool rightHeld;
        private bool crouchHeld;
        private bool jumpDownQueued;
        private bool jumpUpQueued;
        private bool attackDownQueued;
        private bool cycleWeaponDownQueued;

        public bool IsCrouchHeld => crouchHeld;

        public float HorizontalAxis
        {
            get
            {
                float axis = 0f;
                if (leftHeld) axis -= 1f;
                if (rightHeld) axis += 1f;
                return axis;
            }
        }

        public bool IsAnyTouchDirectionHeld => leftHeld || rightHeld;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDisable()
        {
            ResetInputs();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ResetInputs();
        }

        public void SetLeftHeld(bool held)
        {
            leftHeld = held;
        }

        public void SetRightHeld(bool held)
        {
            rightHeld = held;
        }

        public void SetCrouchHeld(bool held)
        {
            crouchHeld = held;
        }

        public void TriggerJumpDown()
        {
            jumpDownQueued = true;
        }

        public void TriggerJumpUp()
        {
            jumpUpQueued = true;
        }

        public void TriggerAttackDown()
        {
            attackDownQueued = true;
        }

        public void TriggerCycleWeaponDown()
        {
            cycleWeaponDownQueued = true;
        }

        public bool ConsumeJumpDown()
        {
            if (!jumpDownQueued) return false;
            jumpDownQueued = false;
            return true;
        }

        public bool ConsumeJumpUp()
        {
            if (!jumpUpQueued) return false;
            jumpUpQueued = false;
            return true;
        }

        public bool ConsumeAttackDown()
        {
            if (!attackDownQueued) return false;
            attackDownQueued = false;
            return true;
        }

        public bool ConsumeCycleWeaponDown()
        {
            if (!cycleWeaponDownQueued) return false;
            cycleWeaponDownQueued = false;
            return true;
        }

        public void ResetInputs()
        {
            leftHeld = false;
            rightHeld = false;
            crouchHeld = false;
            jumpDownQueued = false;
            jumpUpQueued = false;
            attackDownQueued = false;
            cycleWeaponDownQueued = false;
        }
    }
}
