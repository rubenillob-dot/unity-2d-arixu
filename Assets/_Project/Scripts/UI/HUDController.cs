using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.UI
{
    /// <summary>
    /// Controla el HUD de GameScene: corazones de vida, nivel actual, puntuación, récord,
    /// barra de progreso del nivel, indicador de cooldown del ataque BAN y paneles de
    /// Nivel Completado / Pausa / Game Over.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Vidas (Corazones)")]
        [SerializeField] private List<Image> heartImages = new List<Image>();
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;

        [Header("Textos Principales")]
        [SerializeField] private Text scoreText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text banStatusText;

        [Header("Barras de Progreso y Botones HUD")]
        [SerializeField] private Slider levelProgressSlider;
        [SerializeField] private Image banCooldownFill;
        [SerializeField] private Button pauseHudButton;
        [SerializeField] private TouchControlsUI touchControlsUI;

        [Header("Panel: Nivel Superado")]
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private Text levelCompleteTitleText;
        [SerializeField] private Button nextLevelButton;

        [Header("Panel: Pausa")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRetryButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Panel: Game Over (Fallback en escena)")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text gameOverSummaryText;
        [SerializeField] private Button gameOverRetryButton;
        [SerializeField] private Button gameOverMenuButton;

        private bool subscribed;

        private void Awake()
        {
            WireButtons();
            HideAllOverlays();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshFromGameManager();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (GameManager.Instance != null && levelProgressSlider != null)
            {
                levelProgressSlider.value = GameManager.Instance.GetLevelProgressNormalized();
            }
        }

        private void WireButtons()
        {
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }

            if (pauseHudButton != null)
            {
                pauseHudButton.onClick.RemoveAllListeners();
                pauseHudButton.onClick.AddListener(OnPauseHudClicked);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(OnResumeClicked);
            }

            if (pauseRetryButton != null)
            {
                pauseRetryButton.onClick.RemoveAllListeners();
                pauseRetryButton.onClick.AddListener(OnRetryClicked);
            }

            if (pauseMenuButton != null)
            {
                pauseMenuButton.onClick.RemoveAllListeners();
                pauseMenuButton.onClick.AddListener(OnMenuClicked);
            }

            if (gameOverRetryButton != null)
            {
                gameOverRetryButton.onClick.RemoveAllListeners();
                gameOverRetryButton.onClick.AddListener(OnRetryClicked);
            }

            if (gameOverMenuButton != null)
            {
                gameOverMenuButton.onClick.RemoveAllListeners();
                gameOverMenuButton.onClick.AddListener(OnMenuClicked);
            }
        }

        private void TrySubscribe()
        {
            if (subscribed || GameManager.Instance == null) return;

            GameManager gm = GameManager.Instance;
            gm.OnLivesChanged += UpdateLivesUI;
            gm.OnScoreChanged += UpdateScoreUI;
            gm.OnHighScoreChanged += UpdateHighScoreUI;
            gm.OnLevelChanged += UpdateLevelUI;
            gm.OnLevelCompleted += ShowLevelCompletePanel;
            gm.OnPauseChanged += UpdatePausePanel;
            gm.OnGameOver += ShowGameOverFallbackPanel;
            gm.OnAttackCooldownChanged += UpdateBanCooldownUI;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || GameManager.Instance == null) return;

            GameManager gm = GameManager.Instance;
            gm.OnLivesChanged -= UpdateLivesUI;
            gm.OnScoreChanged -= UpdateScoreUI;
            gm.OnHighScoreChanged -= UpdateHighScoreUI;
            gm.OnLevelChanged -= UpdateLevelUI;
            gm.OnLevelCompleted -= ShowLevelCompletePanel;
            gm.OnPauseChanged -= UpdatePausePanel;
            gm.OnGameOver -= ShowGameOverFallbackPanel;
            gm.OnAttackCooldownChanged -= UpdateBanCooldownUI;
            subscribed = false;
        }

        private void RefreshFromGameManager()
        {
            if (GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;
            UpdateLivesUI(gm.CurrentLives, gm.MaxLives);
            UpdateScoreUI(gm.CurrentScore);
            UpdateHighScoreUI(gm.HighScore);
            UpdateLevelUI(gm.DisplayLevelNumber, gm.CurrentLevelConfig);
            UpdateBanCooldownUI(0f);
        }

        private void HideAllOverlays()
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        private void UpdateLivesUI(int currentLives, int maxLives)
        {
            for (int i = 0; i < heartImages.Count; i++)
            {
                Image img = heartImages[i];
                if (img == null) continue;

                img.gameObject.SetActive(i < maxLives);
                bool isFull = i < currentLives;

                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    img.sprite = isFull ? heartFullSprite : heartEmptySprite;
                    img.color = Color.white;
                }
                else
                {
                    img.color = isFull ? new Color(0.96f, 0.25f, 0.42f) : new Color(0.3f, 0.35f, 0.45f, 0.6f);
                }
            }
        }

        private void UpdateScoreUI(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"PUNTOS: {score}";
            }
        }

        private void UpdateHighScoreUI(int highScore)
        {
            if (highScoreText != null)
            {
                highScoreText.text = $"RÉCORD: {highScore}";
            }
        }

        private void UpdateLevelUI(int displayLevel, LevelConfig config)
        {
            HideAllOverlays();

            if (levelText != null)
            {
                string title = config != null && !string.IsNullOrEmpty(config.levelName)
                    ? config.levelName
                    : "Modo Infinito";
                levelText.text = $"NIVEL {displayLevel} · {title}";
            }
        }

        private void UpdateBanCooldownUI(float normalizedRemaining)
        {
            float readyProgress = 1f - Mathf.Clamp01(normalizedRemaining);

            if (banCooldownFill != null)
            {
                banCooldownFill.fillAmount = readyProgress;
                banCooldownFill.color = readyProgress >= 0.99f
                    ? new Color(0.93f, 0.27f, 0.48f)
                    : new Color(0.55f, 0.35f, 0.75f);
            }

            if (banStatusText != null)
            {
                banStatusText.text = readyProgress >= 0.99f ? "BAN LISTO [J / CLICK]" : "RECARGANDO BAN...";
            }
        }

        private void ShowLevelCompletePanel(int displayLevel, LevelConfig config)
        {
            if (levelCompletePanel == null) return;

            levelCompletePanel.SetActive(true);
            if (levelCompleteTitleText != null)
            {
                levelCompleteTitleText.text = $"¡NIVEL {displayLevel} SUPERADO!";
            }
        }

        private void UpdatePausePanel(bool isPaused)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(isPaused);
            }
        }

        private void ShowGameOverFallbackPanel()
        {
            if (gameOverPanel == null) return;

            gameOverPanel.SetActive(true);
            if (gameOverSummaryText != null && GameManager.Instance != null)
            {
                gameOverSummaryText.text =
                    $"PUNTUACIÓN: {GameManager.Instance.CurrentScore}\nRÉCORD: {GameManager.Instance.HighScore}";
            }
        }

        public void SetHeartSprites(Sprite fullSprite, Sprite emptySprite)
        {
            heartFullSprite = fullSprite;
            heartEmptySprite = emptySprite;
        }

        private void OnNextLevelClicked()
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            GameManager.Instance?.AdvanceToNextLevel();
        }

        private void OnPauseHudClicked()
        {
            GameManager.Instance?.TogglePause();
        }

        private void OnResumeClicked()
        {
            GameManager.Instance?.ResumeGame();
        }

        private void OnRetryClicked()
        {
            GameManager.Instance?.RetryRun();
        }

        private void OnMenuClicked()
        {
            GameManager.Instance?.GoToMainMenu();
        }
    }
}
