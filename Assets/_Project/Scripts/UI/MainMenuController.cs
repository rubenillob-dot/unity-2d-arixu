using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Arixu.Core;
using Arixu.Data;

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

        [Header("Selector de Vestimenta / Estilos de ImArixu")]
        [SerializeField] private List<CharacterSkinConfig> availableSkins = new List<CharacterSkinConfig>();
        [SerializeField] private Image skinPreviewImage;
        [SerializeField] private Text skinNameText;
        [SerializeField] private Button prevSkinButton;
        [SerializeField] private Button nextSkinButton;

        private int selectedSkinIndex;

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

            if (prevSkinButton != null)
            {
                prevSkinButton.onClick.RemoveAllListeners();
                prevSkinButton.onClick.AddListener(() => ChangeSkin(-1));
            }

            if (nextSkinButton != null)
            {
                nextSkinButton.onClick.RemoveAllListeners();
                nextSkinButton.onClick.AddListener(() => ChangeSkin(1));
            }

            selectedSkinIndex = PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedSkin, 0);
            RefreshSkinPreview();
        }

        private void ChangeSkin(int delta)
        {
            if (availableSkins == null || availableSkins.Count == 0) return;
            selectedSkinIndex = (selectedSkinIndex + delta + availableSkins.Count * 4) % availableSkins.Count;
            PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedSkin, selectedSkinIndex);
            PlayerPrefs.Save();
            RefreshSkinPreview();
        }

        private void RefreshSkinPreview()
        {
            if (availableSkins == null || availableSkins.Count == 0) return;
            selectedSkinIndex = Mathf.Clamp(selectedSkinIndex, 0, availableSkins.Count - 1);
            CharacterSkinConfig skin = availableSkins[selectedSkinIndex];
            if (skin == null) return;

            if (skinPreviewImage != null)
            {
                Sprite s = skin.previewSprite != null ? skin.previewSprite : skin.idleSprite;
                if (s != null) skinPreviewImage.sprite = s;
            }

            if (skinNameText != null)
            {
                skinNameText.text = $"ESTILO {selectedSkinIndex + 1}/{availableSkins.Count}: {skin.displayName.ToUpperInvariant()}";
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
