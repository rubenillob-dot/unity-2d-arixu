using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Ajusta automáticamente el SpriteRenderer del fondo (Background) para cubrir el 100%
    /// del viewport de la Main Camera en 16:9 y en cualquier relación de aspecto móvil Android
    /// (19.5:9, 20:9, 21:9, 4:3) sin bordes negros ni huecos.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class BackgroundFitter2D : MonoBehaviour
    {
        [Header("Ajuste de Encuadre")]
        [SerializeField] private Camera targetCamera;
        [Tooltip("Margen extra de seguridad (1.03 = +3%) para absorber screen shake sin mostrar bordes.")]
        [SerializeField, Range(1f, 1.25f)] private float overscanMultiplier = 1.04f;
        [Tooltip("Alinea la base del fondo con el borde inferior visible de la cámara para encajar con el suelo.")]
        [SerializeField] private bool alignBottomToCamera = true;
        [SerializeField] private float verticalOffset = 0f;

        private SpriteRenderer sr;
        private Sprite lastSprite;
        private float lastOrthoSize;
        private float lastAspect;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            FitNow();
        }

        private void OnEnable()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            FitNow();
        }

        private void LateUpdate()
        {
            Camera cam = ResolveCamera();
            if (cam == null || sr == null || sr.sprite == null) return;

            if (sr.sprite != lastSprite
                || !Mathf.Approximately(cam.orthographicSize, lastOrthoSize)
                || !Mathf.Approximately(cam.aspect, lastAspect))
            {
                FitNow();
            }
        }

        public void FitNow()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            Camera cam = ResolveCamera();
            if (cam == null || sr == null || sr.sprite == null) return;

            Vector2 spriteSize = sr.sprite.bounds.size;
            if (spriteSize.x <= 0.0001f || spriteSize.y <= 0.0001f) return;

            float worldHeight = cam.orthographicSize * 2f;
            float worldWidth = worldHeight * cam.aspect;

            float scaleX = worldWidth / spriteSize.x;
            float scaleY = worldHeight / spriteSize.y;
            float coverScale = Mathf.Max(scaleX, scaleY) * overscanMultiplier;

            transform.localScale = new Vector3(coverScale, coverScale, 1f);

            Vector3 camPos = cam.transform.position;
            float targetY = camPos.y + verticalOffset;
            if (alignBottomToCamera)
            {
                float fittedHeight = spriteSize.y * coverScale;
                float camBottom = camPos.y - cam.orthographicSize;
                targetY = camBottom + fittedHeight * 0.5f + verticalOffset;
            }

            transform.position = new Vector3(camPos.x, targetY, transform.position.z);

            lastSprite = sr.sprite;
            lastOrthoSize = cam.orthographicSize;
            lastAspect = cam.aspect;
        }

        private Camera ResolveCamera()
        {
            if (targetCamera != null) return targetCamera;
            targetCamera = Camera.main;
            return targetCamera;
        }
    }
}
