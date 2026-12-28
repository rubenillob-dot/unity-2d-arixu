using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Arixu.Core;

namespace Arixu.UI
{
    /// <summary>
    /// Controlador de la escena MainMenu: muestra el récord guardado en PlayerPrefs
    /// y gestiona el arranque de una nueva partida o salida.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Referencias UI")]
        [SerializeField] private Text highScoreText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsMenuController settingsMenu;

        private void Start()
        {
            Time.timeScale = 1f;

            int savedHighScore = PlayerPrefs.GetInt(GameTagsAndLayers.PrefHighScore, 0);
            int savedBestLevel = PlayerPrefs.GetInt(GameTagsAndLayers.PrefBestLevel, 1);
            int savedBills = PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);

            if (highScoreText != null)
            {
                highScoreText.text = $"RÉCORD: {savedHighScore}  |  MEJOR NIVEL: {savedBestLevel}  |  BILLETES: ${savedBills}";
            }

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(OnPlayClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(OnQuitClicked);
            }

            if (settingsMenu != null)
            {
                settingsMenu.Close();
            }
        }

        private void OnSettingsClicked()
        {
            settingsMenu?.Open();
        }

        private void OnPlayClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
            }
            else
            {
                SceneManager.LoadScene(GameTagsAndLayers.SceneGame);
            }
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
