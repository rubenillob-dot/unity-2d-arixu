using UnityEngine;

namespace Arixu.UI
{
    /// <summary>
    /// Animación arcade sutil de flotación y respiración para el logo oficial y la vista
    /// previa de ImArixu en el MainMenu. Usa tiempo no escalado para funcionar siempre fluido.
    /// </summary>
    public class ArixuMenuCharacterFloat : MonoBehaviour
    {
        [SerializeField] private float floatAmplitude = 9f;
        [SerializeField] private float floatSpeed = 2.2f;
        [SerializeField] private float breatheScaleAmplitude = 0.03f;
        [SerializeField] private float phaseOffset = 0f;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPosition;
        private Vector3 baseScale;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                baseAnchoredPosition = rectTransform.anchoredPosition;
            }
            baseScale = transform.localScale;
        }

        private void Update()
        {
            float t = Time.unscaledTime * floatSpeed + phaseOffset;
            float offsetY = Mathf.Sin(t) * floatAmplitude;
            float scaleDelta = Mathf.Sin(t * 1.15f) * breatheScaleAmplitude;

            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = baseAnchoredPosition + new Vector2(0f, offsetY);
            }

            transform.localScale = baseScale * (1f + scaleDelta);
        }
    }
}
