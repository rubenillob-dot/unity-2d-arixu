using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.UI
{
    /// <summary>
    /// Controlador completo de la escena MainMenu:
    /// - Botones principales grandes (PC y Android): PLAY, NIVELES, AUDIO, AJUSTES, RÉCORD/CRÉDITOS y SALIR.
    /// - Selector visual en vivo de las 3 vestimentas de ImArixu.
    /// - Paneles integrados de Selección de Nivel (1-3), Audio rápido y Récord/Créditos de la comunidad.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Encabezado y Botones Principales")]
        [SerializeField] private Text highScoreText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button audioButton;
        [SerializeField] private Text audioButtonLabel;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        [Header("Panel: Ajustes Completos")]
        [SerializeField] private SettingsMenuController settingsMenu;

        [Header("Panel: Selección Rápida de Niveles (1–3)")]
        [SerializeField] private GameObject levelsPanel;
        [SerializeField] private Button level1Button;
        [SerializeField] private Button level2Button;
        [SerializeField] private Button level3Button;
        [SerializeField] private Button closeLevelsButton;

        [Header("Panel: Audio Rápido")]
        [SerializeField] private GameObject quickAudioPanel;
        [SerializeField] private Slider quickVolumeSlider;
        [SerializeField] private Text quickVolumeText;
        [SerializeField] private Button quickMuteButton;
        [SerializeField] private Text quickMuteLabel;
        [SerializeField] private Image quickMuteBg;
        [SerializeField] private Button closeAudioButton;

        [Header("Panel: Récord y Créditos de la Comunidad")]
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Text creditsSummaryText;
        [SerializeField] private Button closeCreditsButton;

        [Header("Selector de Vestimenta / Estilos de ImArixu")]
        [SerializeField] private List<CharacterSkinConfig> availableSkins = new List<CharacterSkinConfig>();
        [SerializeField] private Image skinPreviewImage;
        [SerializeField] private Text skinNameText;
        [SerializeField] private Button prevSkinButton;
        [SerializeField] private Button nextSkinButton;

        private int selectedSkinIndex;
        private bool suppressSliderCallback;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioSettingsManager.LoadAndApply();

            RefreshProgressTexts();
            WireButtons();
            CloseAllSubPanels();

            selectedSkinIndex = PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedSkin, 0);
            RefreshSkinPreview();
            RefreshAudioUI(AudioSettingsManager.MasterVolume, AudioSettingsManager.IsMuted);
        }

        private void OnEnable()
        {
            AudioSettingsManager.OnAudioSettingsChanged += RefreshAudioUI;
        }

        private void OnDisable()
        {
            AudioSettingsManager.OnAudioSettingsChanged -= RefreshAudioUI;
        }

        private void WireButtons()
        {
            Bind(playButton, () => StartLevel(0));
            Bind(levelsButton, () => OpenOnly(levelsPanel));
            Bind(audioButton, () => OpenOnly(quickAudioPanel));
            Bind(settingsButton, () =>
            {
                CloseAllSubPanels();
                settingsMenu?.Open();
            });
            Bind(creditsButton, () =>
            {
                RefreshProgressTexts();
                OpenOnly(creditsPanel);
            });
            Bind(quitButton, OnQuitClicked);

            // Niveles 1–3
            Bind(level1Button, () => StartLevel(0));
            Bind(level2Button, () => StartLevel(1));
            Bind(level3Button, () => StartLevel(2));
            Bind(closeLevelsButton, CloseAllSubPanels);

            // Audio rápido
            if (quickVolumeSlider != null)
            {
                quickVolumeSlider.minValue = 0f;
                quickVolumeSlider.maxValue = 1f;
                quickVolumeSlider.onValueChanged.RemoveAllListeners();
                quickVolumeSlider.onValueChanged.AddListener(v =>
                {
                    if (!suppressSliderCallback) AudioSettingsManager.SetMasterVolume(v);
                });
            }
            Bind(quickMuteButton, AudioSettingsManager.ToggleMute);
            Bind(closeAudioButton, CloseAllSubPanels);

            // Créditos
            Bind(closeCreditsButton, CloseAllSubPanels);

            // Selector de vestimenta
            Bind(prevSkinButton, () => ChangeSkin(-1));
            Bind(nextSkinButton, () => ChangeSkin(1));
        }

        private static void Bind(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private void OpenOnly(GameObject targetPanel)
        {
            CloseAllSubPanels();
            if (targetPanel != null) targetPanel.SetActive(true);
        }

        private void CloseAllSubPanels()
        {
            if (levelsPanel != null) levelsPanel.SetActive(false);
            if (quickAudioPanel != null) quickAudioPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (settingsMenu != null) settingsMenu.Close();
        }

        private void RefreshProgressTexts()
        {
            int savedHighScore = PlayerPrefs.GetInt(GameTagsAndLayers.PrefHighScore, 0);
            int savedBestLevel = PlayerPrefs.GetInt(GameTagsAndLayers.PrefBestLevel, 1);
            int savedBills = PlayerPrefs.GetInt(GameTagsAndLayers.PrefTotalBills, 0);

            if (highScoreText != null)
            {
                highScoreText.text = $"RÉCORD: {savedHighScore}   |   MEJOR NIVEL: {savedBestLevel}/3   |   BANCO: ${savedBills}";
            }

            if (creditsSummaryText != null)
            {
                creditsSummaryText.text =
                    $"TU RÉCORD ACTUAL: {savedHighScore} PTS\n" +
                    $"MEJOR NIVEL ALCANZADO: {savedBestLevel} / 3   |   BILLETES GUARDADOS: ${savedBills}\n\n" +
                    "CRÉDITOS DE LA COMUNIDAD:\n" +
                    "• Protagonistas: ImArixu & Simba\n" +
                    "• Proyecto Arcade 2D hecho con cariño para la comunidad de Ari\n" +
                    "• Motor: Unity 6 (2D URP) · Compatible con Android y PC";
            }
        }

        private void RefreshAudioUI(float volume, bool muted)
        {
            int pct = muted ? 0 : Mathf.RoundToInt(volume * 100f);

            if (audioButtonLabel != null)
            {
                audioButtonLabel.text = muted ? "AUDIO: MUTE" : $"AUDIO: {pct}%";
            }

            if (quickVolumeSlider != null)
            {
                suppressSliderCallback = true;
                quickVolumeSlider.value = muted ? 0f : volume;
                suppressSliderCallback = false;
            }

            if (quickVolumeText != null)
            {
                quickVolumeText.text = muted ? "VOLUMEN: 0% (SILENCIADO)" : $"VOLUMEN: {pct}%";
            }

            if (quickMuteLabel != null)
            {
                quickMuteLabel.text = muted ? "ACTIVAR SONIDO" : "MUTEAR SONIDO";
            }

            if (quickMuteBg != null)
            {
                quickMuteBg.color = muted ? ArixuThemeColors.DangerCrimson : ArixuThemeColors.ViceGreen;
            }
        }

        private void StartLevel(int levelIndexZeroBased)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartRunAtLevel(levelIndexZeroBased);
            }
            else
            {
                SceneManager.LoadScene(GameTagsAndLayers.SceneGame);
            }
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
