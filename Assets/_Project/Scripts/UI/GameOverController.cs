using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Arixu.Core;

namespace Arixu.UI
{
    /// <summary>
    /// Controlador de la escena GameOver: presenta puntuación final, récord persistente,
    /// insignia de nuevo récord y botones de Reintentar / Menú Principal.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        [Header("Referencias UI")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private TMP_Text levelReachedText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsMenuController settingsMenu;

        private void Start()
        {
            Time.timeScale = 1f;

            int finalScore = GameManager.Instance != null ? GameManager.Instance.CurrentScore : 0;
            int highScore = GameManager.Instance != null
                ? GameManager.Instance.HighScore
                : PlayerPrefs.GetInt(GameTagsAndLayers.PrefHighScore, 0);
            int runBills = GameManager.Instance != null ? GameManager.Instance.CurrentRunBills : 0;
            int totalBills = GameManager.Instance != null
                ? GameManager.Instance.TotalBankBills
                : PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);
            int levelReached = GameManager.Instance != null ? GameManager.Instance.DisplayLevelNumber : 1;
            bool isNewRecord = GameManager.Instance != null && GameManager.Instance.IsNewRecordThisRun;

            if (finalScoreText != null) finalScoreText.text = $"PUNTUACIÓN FINAL: {finalScore}  |  +$ {runBills}";
            if (highScoreText != null) highScoreText.text = $"RÉCORD: {highScore}  |  BANCO: ${totalBills}";
            if (levelReachedText != null) levelReachedText.text = $"NIVEL ALCANZADO: {levelReached}";
            if (newRecordBadge != null) newRecordBadge.SetActive(isNewRecord);

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(OnRetryClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() => settingsMenu?.Open());
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }

            if (settingsMenu != null)
            {
                settingsMenu.Close();
            }
        }

        private void OnRetryClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RetryRun();
            }
            else
            {
                SceneManager.LoadScene(GameTagsAndLayers.SceneGame);
            }
        }

        private void OnMainMenuClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GoToMainMenu();
            }
            else
            {
                SceneManager.LoadScene(GameTagsAndLayers.SceneMainMenu);
            }
        }
    }
}
