using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Mantiene un encuadre limpio 16:9 (1920x1080) para el juego 2D de pantalla fija.
    /// Ajusta el tamaño ortográfico si la ventana es más estrecha que 16:9 para que
    /// nunca se recorten los límites laterales del escenario.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class AspectRatioCamera2D : MonoBehaviour
    {
        [Header("Resolución de referencia")]
        [SerializeField] private float targetAspectWidth = 16f;
        [SerializeField] private float targetAspectHeight = 9f;
        [SerializeField] private float baseOrthographicSize = 4.4f;

        private Camera cam;
        private int lastScreenWidth;
        private int lastScreenHeight;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            ApplyFraming();
        }

        private void Update()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            {
                ApplyFraming();
            }
        }

        private void ApplyFraming()
        {
            if (cam == null || Screen.height <= 0) return;

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            float targetAspect = targetAspectWidth / targetAspectHeight;
            float currentAspect = (float)Screen.width / Screen.height;

            // Si la pantalla es más estrecha que 16:9, ampliamos orthographicSize para mantener el ancho jugable completo.
            if (currentAspect < targetAspect)
            {
                cam.orthographicSize = baseOrthographicSize * (targetAspect / currentAspect);
            }
            else
            {
                cam.orthographicSize = baseOrthographicSize;
            }
        }
    }
}
