using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.UI
{
    /// <summary>
    /// Muestra una cuenta atrás animada ("3", "2", "1", "¡EMPIEZA!") al iniciar GameScene
    /// o al avanzar al siguiente nivel. Pausa jugador, Spawner y jefes hasta que termina "¡EMPIEZA!".
    /// </summary>
    public class CountdownController : MonoBehaviour
    {
        [Header("Referencias UI")]
        [SerializeField] private GameObject countdownRoot;
        [SerializeField] private Text countdownText;

        [Header("Duraciones (ajustables en el Inspector)")]
        [Tooltip("Segundos que permanece cada número (3, 2, 1).")]
        [SerializeField, Range(0.3f, 2f)] private float stepDuration = 0.85f;

        [Tooltip("Segundos que permanece el mensaje '¡EMPIEZA!' antes de liberar el control.")]
        [SerializeField, Range(0.25f, 1.5f)] private float goDisplayDuration = 0.65f;

        [Header("Estilo Visual")]
        [SerializeField] private Color numberColor = new Color(1f, 0.9f, 0.25f);
        [SerializeField] private Color goColor = new Color(0.32f, 0.98f, 0.62f);

        private Coroutine activeRoutine;
        private bool subscribed;

        private void Awake()
        {
            if (countdownRoot == null) countdownRoot = gameObject;
            if (countdownRoot != null) countdownRoot.SetActive(false);
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            if (GameManager.Instance != null && GameManager.Instance.IsGameActive && !GameManager.Instance.IsGameOver)
            {
                BeginCountdown();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed || GameManager.Instance == null) return;
            GameManager.Instance.OnLevelChanged += HandleLevelChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || GameManager.Instance == null) return;
            GameManager.Instance.OnLevelChanged -= HandleLevelChanged;
            subscribed = false;
        }

        private void HandleLevelChanged(int displayLevel, LevelConfig config)
        {
            BeginCountdown();
        }

        public void BeginCountdown()
        {
            if (!gameObject.activeInHierarchy) return;
            if (activeRoutine != null) StopCoroutine(activeRoutine);
            activeRoutine = StartCoroutine(CountdownRoutine());
        }

        private IEnumerator CountdownRoutine()
        {
            GameManager.Instance?.SetCountdownActive(true);
            if (countdownRoot != null) countdownRoot.SetActive(true);

            yield return PlayStep("3", numberColor, stepDuration);
            yield return PlayStep("2", numberColor, stepDuration);
            yield return PlayStep("1", numberColor, stepDuration);
            yield return PlayStep("¡EMPIEZA!", goColor, goDisplayDuration);

            if (countdownRoot != null) countdownRoot.SetActive(false);
            GameManager.Instance?.SetCountdownActive(false);
            activeRoutine = null;
        }

        private IEnumerator PlayStep(string label, Color baseColor, float duration)
        {
            if (countdownText == null)
            {
                yield return new WaitForSecondsRealtime(duration);
                yield break;
            }

            countdownText.text = label;
            RectTransform rt = countdownText.rectTransform;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                // Si el usuario abre la pausa durante la cuenta atrás, congelamos la animación
                if (GameManager.Instance != null && GameManager.Instance.IsPaused)
                {
                    yield return null;
                    continue;
                }

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));

                // Pop inicial de 1.35x -> 1.0x y desvanecimiento limpio al final
                float scale = t < 0.25f
                    ? Mathf.Lerp(1.38f, 1.0f, t / 0.25f)
                    : Mathf.Lerp(1.0f, 0.92f, (t - 0.25f) / 0.75f);
                rt.localScale = Vector3.one * scale;

                float alpha = t > 0.72f ? Mathf.Lerp(1f, 0f, (t - 0.72f) / 0.28f) : 1f;
                Color c = baseColor;
                c.a = alpha;
                countdownText.color = c;

                yield return null;
            }

            rt.localScale = Vector3.one;
        }
    }
}
