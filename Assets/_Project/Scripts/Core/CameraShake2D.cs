using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Efecto ligero de sacudida de cámara (Screen Shake) para cámara 2D fija.
    /// Restaura siempre la posición original exacta al terminar.
    /// </summary>
    public class CameraShake2D : MonoBehaviour
    {
        public static CameraShake2D Instance { get; private set; }

        [Header("Ajustes por defecto")]
        [SerializeField] private float defaultDuration = 0.16f;
        [SerializeField] private float defaultMagnitude = 0.18f;

        private Vector3 baseLocalPosition;
        private float remainingDuration;
        private float currentMagnitude;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            baseLocalPosition = transform.localPosition;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            if (remainingDuration > 0f)
            {
                remainingDuration -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * currentMagnitude;
                transform.localPosition = baseLocalPosition + new Vector3(offset.x, offset.y, 0f);

                if (remainingDuration <= 0f)
                {
                    transform.localPosition = baseLocalPosition;
                }
            }
        }

        public void Shake()
        {
            Shake(defaultDuration, defaultMagnitude);
        }

        public void Shake(float duration, float magnitude)
        {
            remainingDuration = Mathf.Max(remainingDuration, duration);
            currentMagnitude = Mathf.Max(currentMagnitude, magnitude);
        }
    }
}
