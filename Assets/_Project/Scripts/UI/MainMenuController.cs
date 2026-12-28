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
        [SerializeField] private Button quitButton;

        private void Start()
        {
            Time.timeScale = 1f;

            int savedHighScore = PlayerPrefs.GetInt(GameTagsAndLayers.PrefHighScore, 0);
            int savedBestLevel = PlayerPrefs.GetInt(GameTagsAndLayers.PrefBestLevel, 1);

            if (highScoreText != null)
            {
                highScoreText.text = $"RÉCORD: {savedHighScore}  |  MEJOR NIVEL: {savedBestLevel}";
            }

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(OnPlayClicked);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveAllListeners();
                quitButton.onClick.AddListener(OnQuitClicked);
            }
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
