using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Arixu.Core;
using Arixu.Data;
using Arixu.Gameplay;
using Arixu.Player;

namespace Arixu.UI
{
    [Serializable]
    public class PowerUpHudSlot
    {
        public PowerUpType powerUpType;
        public GameObject root;
        public Image iconImage;
        public Image timerFillBar;
        public TMP_Text labelText;
        public TMP_Text timerText;
    }

    /// <summary>
    /// Controla el HUD de GameScene: corazones de vida, nivel actual, puntuación, récord,
    /// barra de progreso del nivel, indicador de cooldown del ataque BAN, pluses temporales activos,
    /// avisos de nueva arma/power-up y paneles de Nivel Completado / Pausa / Game Over.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Vidas (Corazones)")]
        [SerializeField] private List<Image> heartImages = new List<Image>();
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;

        [Header("Textos Principales")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private TMP_Text billsText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text banStatusText;
        [SerializeField] private Image activeWeaponIcon;

        [Header("Barra de Jefe")]
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private TMP_Text bossNameText;
        [SerializeField] private Slider bossHealthSlider;

        [Header("Pluses / Power-Ups Activos y Banner de Avisos")]
        [SerializeField] private List<PowerUpHudSlot> powerUpSlots = new List<PowerUpHudSlot>();
        [SerializeField] private GameObject announcementBannerRoot;
        [SerializeField] private TMP_Text announcementBannerText;
        [SerializeField] private Image announcementBannerBg;
        [SerializeField] private float announcementDuration = 2.4f;

        [Header("Barras de Progreso y Botones HUD")]
        [SerializeField] private Slider levelProgressSlider;
        [SerializeField] private Image banCooldownFill;
        [SerializeField] private Button pauseHudButton;
        [SerializeField] private TouchControlsUI touchControlsUI;

        [Header("Panel: Nivel Superado / Victoria")]
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private TMP_Text levelCompleteTitleText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private TMP_Text nextLevelButtonLabel;
        [SerializeField] private Button levelCompleteMenuButton;

        [Header("Panel: Pausa y Ajustes")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseChangeSkinButton;
        [SerializeField] private TMP_Text pauseSkinButtonLabel;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseRetryButton;
        [SerializeField] private Button pauseMenuButton;
        [SerializeField] private SettingsMenuController settingsMenu;

        [Header("Panel: Game Over (Fallback en escena)")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverSummaryText;
        [SerializeField] private Button gameOverRetryButton;
        [SerializeField] private Button gameOverMenuButton;

        private bool subscribed;
        private bool subscribedPowerUps;
        private string currentWeaponName = "MARTILLO BAN";
        private float announcementTimer;

        private void Awake()
        {
            WireButtons();
            HideAllOverlays();
            HideAllPowerUpSlots();
            if (announcementBannerRoot != null) announcementBannerRoot.SetActive(false);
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
            if (!subscribedPowerUps) TrySubscribePowerUps();

            if (GameManager.Instance != null && levelProgressSlider != null)
            {
                levelProgressSlider.value = GameManager.Instance.GetLevelProgressNormalized();
            }

            if (announcementTimer > 0f)
            {
                announcementTimer -= Time.unscaledDeltaTime;
                if (announcementTimer <= 0f && announcementBannerRoot != null)
                {
                    announcementBannerRoot.SetActive(false);
                }
            }
        }

        private void WireButtons()
        {
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }

            if (levelCompleteMenuButton != null)
            {
                levelCompleteMenuButton.onClick.RemoveAllListeners();
                levelCompleteMenuButton.onClick.AddListener(OnMenuClicked);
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

            if (pauseSettingsButton != null)
            {
                pauseSettingsButton.onClick.RemoveAllListeners();
                pauseSettingsButton.onClick.AddListener(OnPauseSettingsClicked);
            }

            if (pauseChangeSkinButton != null)
            {
                pauseChangeSkinButton.onClick.RemoveAllListeners();
                pauseChangeSkinButton.onClick.AddListener(OnPauseChangeSkinClicked);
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
            gm.OnBillsChanged += UpdateBillsUI;
            gm.OnLevelChanged += UpdateLevelUI;
            gm.OnLevelCompleted += ShowLevelCompletePanel;
            gm.OnVictory += ShowVictoryPanel;
            gm.OnBossEncounterStarted += ShowBossBar;
            gm.OnBossHealthChanged += UpdateBossBar;
            gm.OnBossDefeated += HideBossBar;
            gm.OnActiveWeaponChanged += UpdateActiveWeaponUI;
            gm.OnSkinChanged += UpdateActiveSkinLabel;
            gm.OnPauseChanged += UpdatePausePanel;
            gm.OnGameOver += ShowGameOverFallbackPanel;
            gm.OnAttackCooldownChanged += UpdateBanCooldownUI;
            gm.OnHudAnnouncement += ShowAnnouncementBanner;
            subscribed = true;

            TrySubscribePowerUps();
        }

        private void TrySubscribePowerUps()
        {
            if (subscribedPowerUps || PowerUpManager.Instance == null) return;
            PowerUpManager.Instance.OnPowerUpActivated += HandlePowerUpActivated;
            PowerUpManager.Instance.OnPowerUpUpdated += HandlePowerUpUpdated;
            PowerUpManager.Instance.OnPowerUpExpired += HandlePowerUpExpired;
            subscribedPowerUps = true;
        }

        private void Unsubscribe()
        {
            if (subscribedPowerUps && PowerUpManager.Instance != null)
            {
                PowerUpManager.Instance.OnPowerUpActivated -= HandlePowerUpActivated;
                PowerUpManager.Instance.OnPowerUpUpdated -= HandlePowerUpUpdated;
                PowerUpManager.Instance.OnPowerUpExpired -= HandlePowerUpExpired;
                subscribedPowerUps = false;
            }

            if (!subscribed || GameManager.Instance == null) return;

            GameManager gm = GameManager.Instance;
            gm.OnLivesChanged -= UpdateLivesUI;
            gm.OnScoreChanged -= UpdateScoreUI;
            gm.OnHighScoreChanged -= UpdateHighScoreUI;
            gm.OnBillsChanged -= UpdateBillsUI;
            gm.OnLevelChanged -= UpdateLevelUI;
            gm.OnLevelCompleted -= ShowLevelCompletePanel;
            gm.OnVictory -= ShowVictoryPanel;
            gm.OnBossEncounterStarted -= ShowBossBar;
            gm.OnBossHealthChanged -= UpdateBossBar;
            gm.OnBossDefeated -= HideBossBar;
            gm.OnActiveWeaponChanged -= UpdateActiveWeaponUI;
            gm.OnSkinChanged -= UpdateActiveSkinLabel;
            gm.OnPauseChanged -= UpdatePausePanel;
            gm.OnGameOver -= ShowGameOverFallbackPanel;
            gm.OnAttackCooldownChanged -= UpdateBanCooldownUI;
            gm.OnHudAnnouncement -= ShowAnnouncementBanner;
            subscribed = false;
        }

        private void RefreshFromGameManager()
        {
            if (GameManager.Instance == null) return;
            GameManager gm = GameManager.Instance;
            UpdateLivesUI(gm.CurrentLives, gm.MaxLives);
            UpdateScoreUI(gm.CurrentScore);
            UpdateHighScoreUI(gm.HighScore);
            UpdateBillsUI(gm.CurrentRunBills, gm.TotalBankBills);
            UpdateLevelUI(gm.DisplayLevelNumber, gm.CurrentLevelConfig);
            UpdateBanCooldownUI(0f);
            if (bossBarRoot != null) bossBarRoot.SetActive(gm.IsBossFightActive);
        }

        private void HideAllOverlays()
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (settingsMenu != null) settingsMenu.Close();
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

        private void UpdateBillsUI(int runBills, int totalBankBills)
        {
            if (billsText != null)
            {
                billsText.text = $"$ {runBills} (BANCO: ${totalBankBills})";
            }
        }

        private void UpdateActiveWeaponUI(WeaponConfig weapon)
        {
            if (weapon == null) return;
            currentWeaponName = weapon.displayName.ToUpperInvariant();
            if (activeWeaponIcon != null && weapon.iconSprite != null)
            {
                activeWeaponIcon.sprite = weapon.iconSprite;
                activeWeaponIcon.enabled = true;
            }
            UpdateBanCooldownUI(0f);
        }

        private void ShowBossBar(BossConfig boss)
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(true);
            int maxHp = boss != null ? boss.maxHealth : 10;
            int lvl = GameManager.Instance != null ? GameManager.Instance.DisplayLevelNumber : 1;
            if (bossNameText != null && boss != null)
            {
                bossNameText.text = $"JEFE NIVEL {lvl} · {boss.bossName}  ({maxHp}/{maxHp})";
            }
            if (bossHealthSlider != null)
            {
                bossHealthSlider.minValue = 0f;
                bossHealthSlider.maxValue = 1f;
                bossHealthSlider.value = 1f;
            }
        }

        private void UpdateBossBar(BossConfig boss, int currentHp, int maxHp)
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(currentHp > 0);
            int lvl = GameManager.Instance != null ? GameManager.Instance.DisplayLevelNumber : 1;
            if (bossNameText != null && boss != null)
            {
                bossNameText.text = $"JEFE NIVEL {lvl} · {boss.bossName}  ({currentHp}/{maxHp})";
            }
            if (bossHealthSlider != null)
            {
                bossHealthSlider.value = maxHp > 0 ? (float)currentHp / maxHp : 0f;
            }
        }

        private void HideBossBar(BossConfig boss)
        {
            if (bossBarRoot != null) bossBarRoot.SetActive(false);
        }

        private void UpdateLevelUI(int displayLevel, LevelConfig config)
        {
            HideAllOverlays();
            if (bossBarRoot != null) bossBarRoot.SetActive(false);

            if (levelText != null)
            {
                int total = GameManager.Instance != null ? GameManager.Instance.TotalLevels : 3;
                string title = config != null && !string.IsNullOrEmpty(config.levelName)
                    ? config.levelName
                    : $"Nivel {displayLevel}";
                levelText.text = $"NIVEL {displayLevel}/{total} · {title}";
            }
        }

        private void HideAllPowerUpSlots()
        {
            if (powerUpSlots == null) return;
            for (int i = 0; i < powerUpSlots.Count; i++)
            {
                if (powerUpSlots[i] != null && powerUpSlots[i].root != null)
                {
                    powerUpSlots[i].root.SetActive(false);
                }
            }
        }

        private PowerUpHudSlot FindPowerUpSlot(PowerUpType type)
        {
            if (powerUpSlots == null) return null;
            for (int i = 0; i < powerUpSlots.Count; i++)
            {
                if (powerUpSlots[i] != null && powerUpSlots[i].powerUpType == type)
                {
                    return powerUpSlots[i];
                }
            }
            return null;
        }

        private void HandlePowerUpActivated(PowerUpData data, float duration)
        {
            if (data == null) return;
            PowerUpHudSlot slot = FindPowerUpSlot(data.powerUpType);
            if (slot == null) return;

            if (slot.root != null) slot.root.SetActive(true);
            if (slot.iconImage != null)
            {
                Sprite icon = data.hudIconSprite != null ? data.hudIconSprite : data.pickupSprite;
                if (icon != null) slot.iconImage.sprite = icon;
            }
            if (slot.labelText != null) slot.labelText.text = data.hudShortLabel;
            if (slot.timerFillBar != null)
            {
                slot.timerFillBar.color = data.accentColor;
                slot.timerFillBar.fillAmount = 1f;
            }
            if (slot.timerText != null) slot.timerText.text = $"{duration:0.0}s";
        }

        private void HandlePowerUpUpdated(PowerUpData data, float remaining, float duration)
        {
            if (data == null) return;
            PowerUpHudSlot slot = FindPowerUpSlot(data.powerUpType);
            if (slot == null) return;

            if (slot.root != null && !slot.root.activeSelf) slot.root.SetActive(true);
            if (slot.timerFillBar != null)
            {
                slot.timerFillBar.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
            }
            if (slot.timerText != null)
            {
                slot.timerText.text = $"{Mathf.Max(0f, remaining):0.0}s";
            }
        }

        private void HandlePowerUpExpired(PowerUpData data)
        {
            if (data == null) return;
            PowerUpHudSlot slot = FindPowerUpSlot(data.powerUpType);
            if (slot != null && slot.root != null)
            {
                slot.root.SetActive(false);
            }
        }

        private void ShowAnnouncementBanner(string message, Color accentColor)
        {
            if (announcementBannerRoot == null || announcementBannerText == null) return;

            announcementBannerRoot.SetActive(true);
            announcementBannerText.text = message;
            announcementBannerText.color = Color.white;
            if (announcementBannerBg != null)
            {
                announcementBannerBg.color = new Color(accentColor.r * 0.25f, accentColor.g * 0.25f, accentColor.b * 0.25f, 0.92f);
            }

            Outline border = announcementBannerRoot.GetComponent<Outline>();
            if (border != null) border.effectColor = accentColor;

            announcementTimer = announcementDuration;
        }

        private void UpdateBanCooldownUI(float normalizedRemaining)
        {
            float readyProgress = 1f - Mathf.Clamp01(normalizedRemaining);

            if (banCooldownFill != null)
            {
                banCooldownFill.fillAmount = readyProgress;
                banCooldownFill.color = readyProgress >= 0.99f
                    ? ArixuThemeColors.ElectricMagenta
                    : ArixuThemeColors.NeonPurple;
            }

            if (banStatusText != null)
            {
                banStatusText.text = readyProgress >= 0.99f
                    ? $"[ESPACIO] PALA · [B] {currentWeaponName}"
                    : $"[ESPACIO] PALA · [B] RECARGANDO...";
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
            if (nextLevelButtonLabel != null)
            {
                nextLevelButtonLabel.text = "SIGUIENTE NIVEL";
            }
        }

        private void ShowVictoryPanel()
        {
            if (levelCompletePanel == null) return;

            levelCompletePanel.SetActive(true);
            if (levelCompleteTitleText != null)
            {
                int score = GameManager.Instance != null ? GameManager.Instance.CurrentScore : 0;
                int bills = GameManager.Instance != null ? GameManager.Instance.CurrentRunBills : 0;
                levelCompleteTitleText.text = $"¡VICTORIA TOTAL!\n3 NIVELES COMPLETADOS\nPUNTOS: {score}  |  +$ {bills}";
            }
            if (nextLevelButtonLabel != null)
            {
                nextLevelButtonLabel.text = "JUGAR DE NUEVO";
            }
        }

        private void UpdatePausePanel(bool isPaused)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(isPaused);
            }
            if (!isPaused && settingsMenu != null)
            {
                settingsMenu.Close();
            }
        }

        private void OnPauseSettingsClicked()
        {
            settingsMenu?.Open();
        }

        private void OnPauseChangeSkinClicked()
        {
#if UNITY_6000_0_OR_NEWER
            PlayerAnimator2D anim = FindFirstObjectByType<PlayerAnimator2D>();
#else
            PlayerAnimator2D anim = FindObjectOfType<PlayerAnimator2D>();
#endif
            anim?.CycleSkin(1);
        }

        private void UpdateActiveSkinLabel(CharacterSkinConfig skin)
        {
            if (pauseSkinButtonLabel != null && skin != null)
            {
                pauseSkinButtonLabel.text = $"ESTILO: {skin.displayName.ToUpperInvariant()}";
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
