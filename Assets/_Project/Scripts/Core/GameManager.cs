using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Arixu.Data;

namespace Arixu.Core
{
    /// <summary>
    /// Controlador principal persistente de la partida (GameManager / RunController).
    /// Gestiona vidas (máx 3), nivel actual, puntuación, récord en PlayerPrefs,
    /// transición de niveles, pausa, Game Over y reinicios.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Reglas de la partida")]
        [SerializeField, Min(1)] private int maxLives = 3;
        [SerializeField] private bool loadGameOverSceneOnDeath = true;
        [SerializeField] private bool pauseOnLevelComplete = true;

        [Header("Progresión de niveles (3 Niveles Definidos)")]
        [Tooltip("Lista ordenada de los 3 niveles (Nivel 1, Nivel 2 y Nivel 3). Al derrotar al jefe del Nivel 3 se gana la partida.")]
        [SerializeField] private List<LevelConfig> levels = new List<LevelConfig>();

        // Estado actual de la partida
        public int MaxLives => maxLives;
        public int CurrentLives { get; private set; }
        public int CurrentScore { get; private set; }
        public int HighScore { get; private set; }
        public int CurrentRunBills { get; private set; }
        public int TotalBankBills { get; private set; }
        public bool IsNewRecordThisRun { get; private set; }
        public int CurrentLevelIndex { get; private set; }
        public int DisplayLevelNumber => CurrentLevelIndex + 1;
        public int TotalLevels => (levels != null && levels.Count > 0) ? levels.Count : 3;
        public bool IsFinalLevel => CurrentLevelIndex >= TotalLevels - 1;
        public float LevelElapsedTime { get; private set; }
        public bool IsGameActive { get; private set; }
        public bool IsCountdownActive { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsLevelCleared { get; private set; }
        public bool IsVictory { get; private set; }
        public bool IsBossFightActive { get; private set; }

        /// <summary>
        /// True cuando la jugabilidad (movimiento, ataques, spawner, jefes) puede ejecutarse.
        /// </summary>
        public bool IsGameplayRunning => IsGameActive && !IsCountdownActive && !IsPaused && !IsGameOver && !IsLevelCleared && !IsVictory;

        public float EndlessDifficultyMultiplier => 1f;

        public LevelConfig CurrentLevelConfig
        {
            get
            {
                if (levels == null || levels.Count == 0) return null;
                int safeIndex = Mathf.Clamp(CurrentLevelIndex, 0, levels.Count - 1);
                return levels[safeIndex];
            }
        }

        // Eventos para desacoplar HUD, Spawner y efectos
        public event Action<int, int> OnLivesChanged;             // (currentLives, maxLives)
        public event Action<int> OnScoreChanged;                  // (currentScore)
        public event Action<int> OnHighScoreChanged;              // (highScore)
        public event Action<int, int> OnBillsChanged;             // (currentRunBills, totalBankBills)
        public event Action<int, LevelConfig> OnLevelChanged;     // (displayLevelNumber, config)
        public event Action<int, LevelConfig> OnLevelCompleted;   // (displayLevelNumber, config)
        public event Action OnVictory;                            // Al derrotar al jefe del Nivel 3
        public event Action<bool> OnCountdownChanged;             // (isCountdownActive)
        public event Action<BossConfig> OnBossEncounterStarted;   // (bossConfig)
        public event Action<BossConfig, int, int> OnBossHealthChanged; // (boss, hp, maxHp)
        public event Action<BossConfig> OnBossDefeated;           // (bossConfig)
        public event Action<WeaponConfig> OnActiveWeaponChanged;  // (weapon)
        public event Action<CharacterSkinConfig> OnSkinChanged;   // (skin)
        public event Action<bool> OnPauseChanged;                 // (isPaused)
        public event Action OnGameOver;
        public event Action<float> OnAttackCooldownChanged;       // (normalizedRemaining 0..1)
        public event Action<string, Color> OnHudAnnouncement;     // (bannerText, accentColor)

        private int currentLevelStartScore;
        private int pendingStartLevelIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadPersistentProgress();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                Instance = null;
            }
        }

        private void Start()
        {
            // Si empezamos directamente en GameScene desde el Editor, inicializamos la run al instante.
            if (SceneManager.GetActiveScene().name == GameTagsAndLayers.SceneGame && !IsGameActive && !IsGameOver)
            {
                InitializeRunState();
            }
        }

        private void Update()
        {
            if (!IsGameActive || IsPaused || IsGameOver || IsLevelCleared || IsVictory) return;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
                return;
            }

            if (IsCountdownActive) return;

            LevelElapsedTime += Time.deltaTime;

            LevelConfig cfg = CurrentLevelConfig;
            if (cfg != null && cfg.useTimeGoal && !IsBossFightActive && LevelElapsedTime >= cfg.durationSeconds)
            {
                HandleLevelGoalReached();
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            IsPaused = false;

            if (scene.name == GameTagsAndLayers.SceneGame)
            {
                InitializeRunState();
            }
            else
            {
                IsGameActive = false;
            }
        }

        private void LoadPersistentProgress()
        {
            HighScore = PlayerPrefs.GetInt(GameTagsAndLayers.PrefHighScore, 0);
            TotalBankBills = PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);
        }

        private void SaveHighScoreIfNeeded()
        {
            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                IsNewRecordThisRun = true;
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefHighScore, HighScore);
                PlayerPrefs.Save();
                OnHighScoreChanged?.Invoke(HighScore);
            }

            int bestLevel = PlayerPrefs.GetInt(GameTagsAndLayers.PrefBestLevel, 1);
            if (DisplayLevelNumber > bestLevel)
            {
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefBestLevel, DisplayLevelNumber);
                PlayerPrefs.Save();
            }
        }

        private void InitializeRunState()
        {
            Time.timeScale = 1f;
            CurrentLives = maxLives;
            CurrentScore = 0;
            CurrentRunBills = 0;
            IsNewRecordThisRun = false;
            CurrentLevelIndex = Mathf.Clamp(pendingStartLevelIndex, 0, Mathf.Max(0, TotalLevels - 1));
            pendingStartLevelIndex = 0;
            currentLevelStartScore = 0;
            LevelElapsedTime = 0f;
            IsPaused = false;
            IsCountdownActive = false;
            IsGameOver = false;
            IsLevelCleared = false;
            IsVictory = false;
            IsBossFightActive = false;
            IsGameActive = true;

            BroadcastFullState();
        }

        public void SetCountdownActive(bool active)
        {
            IsCountdownActive = active;
            OnCountdownChanged?.Invoke(active);
        }

        public void BroadcastFullState()
        {
            OnLivesChanged?.Invoke(CurrentLives, maxLives);
            OnScoreChanged?.Invoke(CurrentScore);
            OnHighScoreChanged?.Invoke(HighScore);
            OnBillsChanged?.Invoke(CurrentRunBills, TotalBankBills);
            OnLevelChanged?.Invoke(DisplayLevelNumber, CurrentLevelConfig);
            OnPauseChanged?.Invoke(IsPaused);
        }

        public void StartNewRun()
        {
            StartRunAtLevel(0);
        }

        public void StartRunAtLevel(int levelIndexZeroBased)
        {
            pendingStartLevelIndex = Mathf.Clamp(levelIndexZeroBased, 0, Mathf.Max(0, TotalLevels - 1));
            Time.timeScale = 1f;
            SceneManager.LoadScene(GameTagsAndLayers.SceneGame);
        }

        public void RetryRun()
        {
            StartNewRun();
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            IsGameActive = false;
            SceneManager.LoadScene(GameTagsAndLayers.SceneMainMenu);
        }

        public void AddScore(int points)
        {
            if (!IsGameplayRunning || points <= 0) return;

            CurrentScore += points;
            OnScoreChanged?.Invoke(CurrentScore);
            SaveHighScoreIfNeeded();

            LevelConfig cfg = CurrentLevelConfig;
            if (cfg != null && !cfg.useTimeGoal && !IsBossFightActive)
            {
                int goalScore = GetCurrentLevelTargetScore();
                if (CurrentScore >= goalScore)
                {
                    HandleLevelGoalReached();
                }
            }
        }

        public void AddBills(int amount)
        {
            if (!IsGameActive || IsGameOver || amount <= 0) return;

            CurrentRunBills += amount;
            TotalBankBills += amount;
            PlayerPrefs.SetInt(GameTagsAndLayers.PrefTotalBills, TotalBankBills);
            PlayerPrefs.Save();
            OnBillsChanged?.Invoke(CurrentRunBills, TotalBankBills);
        }

        public bool TrySpendBills(int cost)
        {
            if (cost <= 0) return true;
            if (TotalBankBills < cost) return false;

            TotalBankBills -= cost;
            PlayerPrefs.SetInt(GameTagsAndLayers.PrefTotalBills, TotalBankBills);
            PlayerPrefs.Save();
            OnBillsChanged?.Invoke(CurrentRunBills, TotalBankBills);
            return true;
        }

        private void HandleLevelGoalReached()
        {
            LevelConfig cfg = CurrentLevelConfig;
            if (cfg != null && cfg.spawnBossAtLevelGoal && cfg.levelBoss != null && !IsBossFightActive)
            {
                StartBossEncounter(cfg.levelBoss);
            }
            else
            {
                CompleteCurrentLevel();
            }
        }

        public void StartBossEncounter(BossConfig bossConfig)
        {
            if (bossConfig == null || IsBossFightActive || IsGameOver || IsLevelCleared) return;

            IsBossFightActive = true;
            OnBossEncounterStarted?.Invoke(bossConfig);
        }

        public void TriggerBossNowForDebug()
        {
            if (IsBossFightActive || IsGameOver || IsLevelCleared) return;
            LevelConfig cfg = CurrentLevelConfig;
            if (cfg != null && cfg.levelBoss != null)
            {
                StartBossEncounter(cfg.levelBoss);
            }
        }

        public void NotifyBossHealthChanged(BossConfig boss, int currentHp, int maxHp)
        {
            OnBossHealthChanged?.Invoke(boss, currentHp, maxHp);
        }

        public void HandleBossDefeated(BossConfig boss, int bonusScore, int bonusBills)
        {
            IsBossFightActive = false;
            if (bonusBills > 0) AddBills(bonusBills);
            if (bonusScore > 0)
            {
                CurrentScore += bonusScore;
                OnScoreChanged?.Invoke(CurrentScore);
                SaveHighScoreIfNeeded();
            }

            OnBossDefeated?.Invoke(boss);
            CompleteCurrentLevel();
        }

        public void NotifyActiveWeaponChanged(WeaponConfig weapon)
        {
            OnActiveWeaponChanged?.Invoke(weapon);
        }

        public void NotifyHudAnnouncement(string message, Color color)
        {
            if (string.IsNullOrEmpty(message)) return;
            OnHudAnnouncement?.Invoke(message, color);
        }

        public void NotifySkinChanged(CharacterSkinConfig skin)
        {
            OnSkinChanged?.Invoke(skin);
        }

        /// <summary>
        /// Devuelve la meta de puntos para el nivel actual (escala automáticamente en niveles infinitos).
        /// </summary>
        public int GetCurrentLevelTargetScore()
        {
            LevelConfig cfg = CurrentLevelConfig;
            if (cfg == null) return (CurrentLevelIndex + 1) * 150;

            if (CurrentLevelIndex < levels.Count)
            {
                return cfg.targetScoreToAdvance;
            }

            // En niveles extra más allá del último LevelConfig, sumamos +350 puntos por nivel
            int extraLevels = CurrentLevelIndex - (levels.Count - 1);
            return cfg.targetScoreToAdvance + extraLevels * 350;
        }

        /// <summary>
        /// Progreso normalizado (0..1) hacia la meta del nivel actual para la barra del HUD.
        /// </summary>
        public float GetLevelProgressNormalized()
        {
            LevelConfig cfg = CurrentLevelConfig;
            if (cfg == null) return 0f;

            if (cfg.useTimeGoal)
            {
                return cfg.durationSeconds > 0f ? Mathf.Clamp01(LevelElapsedTime / cfg.durationSeconds) : 0f;
            }

            int target = GetCurrentLevelTargetScore();
            int span = Mathf.Max(1, target - currentLevelStartScore);
            return Mathf.Clamp01((float)(CurrentScore - currentLevelStartScore) / span);
        }

        public void ApplyPlayerDamage(int amount = 1)
        {
            if (!IsGameActive || IsGameOver || IsLevelCleared || amount <= 0) return;

            CurrentLives = Mathf.Max(0, CurrentLives - amount);
            OnLivesChanged?.Invoke(CurrentLives, maxLives);

            if (CurrentLives <= 0)
            {
                TriggerGameOver();
            }
        }

        public void HealPlayer(int amount = 1)
        {
            if (!IsGameActive || IsGameOver || amount <= 0) return;

            if (CurrentLives < maxLives)
            {
                CurrentLives = Mathf.Min(maxLives, CurrentLives + amount);
                OnLivesChanged?.Invoke(CurrentLives, maxLives);
            }
            else
            {
                // Si ya está al máximo de vidas, convertir curación en puntos extra
                AddScore(25);
            }
        }

        public void NotifyAttackCooldown(float normalizedRemaining)
        {
            OnAttackCooldownChanged?.Invoke(Mathf.Clamp01(normalizedRemaining));
        }

        public void TogglePause()
        {
            if (!IsGameActive || IsGameOver || IsLevelCleared) return;

            IsPaused = !IsPaused;
            Time.timeScale = IsPaused ? 0f : 1f;
            OnPauseChanged?.Invoke(IsPaused);
        }

        public void ResumeGame()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = 1f;
            OnPauseChanged?.Invoke(false);
        }

        private void CompleteCurrentLevel()
        {
            if (IsLevelCleared || IsVictory) return;

            SaveHighScoreIfNeeded();

            if (IsFinalLevel)
            {
                IsVictory = true;
                IsLevelCleared = true;
                IsGameActive = false;
                if (pauseOnLevelComplete) Time.timeScale = 0f;
                OnVictory?.Invoke();
                return;
            }

            IsLevelCleared = true;
            if (pauseOnLevelComplete)
            {
                Time.timeScale = 0f;
            }

            OnLevelCompleted?.Invoke(DisplayLevelNumber, CurrentLevelConfig);
        }

        public void AdvanceToNextLevel()
        {
            if (IsGameOver) return;

            if (IsVictory || IsFinalLevel)
            {
                RetryRun();
                return;
            }

            CurrentLevelIndex = Mathf.Min(CurrentLevelIndex + 1, TotalLevels - 1);
            currentLevelStartScore = CurrentScore;
            LevelElapsedTime = 0f;
            IsBossFightActive = false;
            IsLevelCleared = false;
            IsPaused = false;
            Time.timeScale = 1f;

            SaveHighScoreIfNeeded();
            OnLevelChanged?.Invoke(DisplayLevelNumber, CurrentLevelConfig);
        }

        private void TriggerGameOver()
        {
            if (IsGameOver) return;

            IsGameOver = true;
            IsGameActive = false;
            IsPaused = false;
            SaveHighScoreIfNeeded();
            OnGameOver?.Invoke();

            if (loadGameOverSceneOnDeath && Application.CanStreamedLevelBeLoaded(GameTagsAndLayers.SceneGameOver))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(GameTagsAndLayers.SceneGameOver);
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        public void SetLevels(List<LevelConfig> newLevels)
        {
            levels = newLevels ?? new List<LevelConfig>();
        }

        [ContextMenu("Resetear Récord (PlayerPrefs)")]
        public void ResetHighScore()
        {
            PlayerPrefs.DeleteKey(GameTagsAndLayers.PrefHighScore);
            PlayerPrefs.DeleteKey(GameTagsAndLayers.PrefBestLevel);
            PlayerPrefs.Save();
            HighScore = 0;
            OnHighScoreChanged?.Invoke(HighScore);
        }
    }
}
