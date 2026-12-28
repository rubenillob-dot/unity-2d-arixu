using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Arixu.Core;
using Arixu.Data;

namespace Arixu.UI
{
    /// <summary>
    /// Controlador completo de la escena MainMenu (TextMeshPro SDF):
    /// - Botones principales grandes (PC y Android): PLAY, NIVELES, AUDIO, AJUSTES, RÉCORD/CRÉDITOS y SALIR.
    /// - Tienda y selector visual en vivo de las 3 vestimentas de ImArixu desbloqueables con billetes ($).
    /// - Paneles integrados de Selección de Nivel (1-3), Audio rápido y Récord/Créditos de la comunidad.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Encabezado y Botones Principales")]
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button audioButton;
        [SerializeField] private TMP_Text audioButtonLabel;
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
        [SerializeField] private TMP_Text quickVolumeText;
        [SerializeField] private Button quickMuteButton;
        [SerializeField] private TMP_Text quickMuteLabel;
        [SerializeField] private Image quickMuteBg;
        [SerializeField] private Button closeAudioButton;

        [Header("Panel: Récord y Créditos de la Comunidad")]
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private TMP_Text creditsSummaryText;
        [SerializeField] private Button closeCreditsButton;

        [Header("Tienda y Selector de Vestimenta / Estilos de ImArixu")]
        [SerializeField] private List<CharacterSkinConfig> availableSkins = new List<CharacterSkinConfig>();
        [SerializeField] private Image skinPreviewImage;
        [SerializeField] private TMP_Text skinNameText;
        [SerializeField] private Button prevSkinButton;
        [SerializeField] private Button nextSkinButton;
        [SerializeField] private Button skinActionButton;
        [SerializeField] private TMP_Text skinActionButtonLabel;
        [SerializeField] private Image skinActionButtonBg;
        [SerializeField] private TMP_Text skinFeedbackText;

        private int viewedSkinIndex;
        private int equippedSkinIndex;
        private bool suppressSliderCallback;
        private float feedbackTimer;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioSettingsManager.LoadAndApply();

            RefreshProgressTexts();
            WireButtons();
            CloseAllSubPanels();

            equippedSkinIndex = PlayerPrefs.GetInt(GameTagsAndLayers.PrefSelectedSkin, 0);
            if (availableSkins != null && availableSkins.Count > 0)
            {
                equippedSkinIndex = Mathf.Clamp(equippedSkinIndex, 0, availableSkins.Count - 1);
                if (!SkinUnlockManager.IsSkinUnlocked(availableSkins[equippedSkinIndex]))
                {
                    equippedSkinIndex = 0;
                    PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedSkin, 0);
                    PlayerPrefs.Save();
                }
            }

            viewedSkinIndex = equippedSkinIndex;
            if (skinFeedbackText != null) skinFeedbackText.text = string.Empty;
            RefreshSkinPreview();
            RefreshAudioUI(AudioSettingsManager.MasterVolume, AudioSettingsManager.IsMuted);
        }

        private void Update()
        {
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.unscaledDeltaTime;
                if (feedbackTimer <= 0f && skinFeedbackText != null)
                {
                    skinFeedbackText.text = string.Empty;
                }
            }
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

            // Selector y tienda de vestimenta
            Bind(prevSkinButton, () => BrowseSkin(-1));
            Bind(nextSkinButton, () => BrowseSkin(1));
            Bind(skinActionButton, OnSkinActionClicked);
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
            int savedBills = SkinUnlockManager.GetBankBills();

            if (highScoreText != null)
            {
                highScoreText.text = $"RÉCORD: {savedHighScore}   |   MEJOR NIVEL: {savedBestLevel}/3   |   BANCO: ${savedBills}";
            }

            if (creditsSummaryText != null)
            {
                creditsSummaryText.text =
                    $"TU RÉCORD ACTUAL: {savedHighScore} PTS\n" +
                    $"MEJOR NIVEL ALCANZADO: {savedBestLevel} / 3   |   BANCO: ${savedBills}\n\n" +
                    "CRÉDITOS DE LA COMUNIDAD:\n" +
                    "• Protagonistas: ImArixu & Simba\n" +
                    "• Proyecto Arcade 2D hecho con cariño para la comunidad de Ari\n" +
                    "• Motor: Unity 6 (2D URP + TextMeshPro) · Android y PC";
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

        private void BrowseSkin(int delta)
        {
            if (availableSkins == null || availableSkins.Count == 0) return;
            viewedSkinIndex = (viewedSkinIndex + delta + availableSkins.Count * 4) % availableSkins.Count;
            RefreshSkinPreview();
        }

        private void OnSkinActionClicked()
        {
            if (availableSkins == null || availableSkins.Count == 0) return;
            CharacterSkinConfig skin = availableSkins[Mathf.Clamp(viewedSkinIndex, 0, availableSkins.Count - 1)];
            if (skin == null) return;

            if (SkinUnlockManager.IsSkinUnlocked(skin))
            {
                equippedSkinIndex = viewedSkinIndex;
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedSkin, equippedSkinIndex);
                PlayerPrefs.Save();
                ShowSkinFeedback($"¡{skin.displayName.ToUpperInvariant()} EQUIPADO!", ArixuThemeColors.ViceGreen);
                RefreshSkinPreview();
                return;
            }

            if (SkinUnlockManager.TryUnlockSkin(skin, out int missingBills))
            {
                equippedSkinIndex = viewedSkinIndex;
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefSelectedSkin, equippedSkinIndex);
                PlayerPrefs.Save();
                RefreshProgressTexts();
                ShowSkinFeedback($"¡DESBLOQUEADO Y EQUIPADO! (-${skin.unlockCostBills})", ArixuThemeColors.ArcadeGold);
                RefreshSkinPreview();
            }
            else
            {
                ShowSkinFeedback($"¡FALTAN ${missingBills} BILLETES EN TU BANCO!", ArixuThemeColors.DangerCrimson);
            }
        }

        private void ShowSkinFeedback(string msg, Color color)
        {
            if (skinFeedbackText == null) return;
            skinFeedbackText.text = msg;
            skinFeedbackText.color = color;
            feedbackTimer = 2.6f;
        }

        private void RefreshSkinPreview()
        {
            if (availableSkins == null || availableSkins.Count == 0) return;
            viewedSkinIndex = Mathf.Clamp(viewedSkinIndex, 0, availableSkins.Count - 1);
            CharacterSkinConfig skin = availableSkins[viewedSkinIndex];
            if (skin == null) return;

            bool unlocked = SkinUnlockManager.IsSkinUnlocked(skin);
            bool equipped = unlocked && (viewedSkinIndex == equippedSkinIndex);

            if (skinPreviewImage != null)
            {
                Sprite s = skin.previewSprite != null ? skin.previewSprite : skin.idleSprite;
                if (s != null) skinPreviewImage.sprite = s;
                skinPreviewImage.color = unlocked ? Color.white : new Color(0.45f, 0.48f, 0.62f, 0.85f);
            }

            if (skinNameText != null)
            {
                string lockTag = unlocked ? string.Empty : $"  [BLOQUEADO · ${skin.unlockCostBills}]";
                skinNameText.text = $"ESTILO {viewedSkinIndex + 1}/{availableSkins.Count}: {skin.displayName.ToUpperInvariant()}{lockTag}";
                skinNameText.color = unlocked ? ArixuThemeColors.NeonCyan : ArixuThemeColors.ArcadeGold;
            }

            if (skinActionButtonLabel != null && skinActionButtonBg != null)
            {
                if (!unlocked)
                {
                    skinActionButtonLabel.text = $"DESBLOQUEAR (${skin.unlockCostBills})";
                    skinActionButtonLabel.color = ArixuThemeColors.PanelBase;
                    skinActionButtonBg.color = ArixuThemeColors.ArcadeGold;
                }
                else if (equipped)
                {
                    skinActionButtonLabel.text = "EQUIPADO";
                    skinActionButtonLabel.color = ArixuThemeColors.PanelBase;
                    skinActionButtonBg.color = ArixuThemeColors.ViceGreen;
                }
                else
                {
                    skinActionButtonLabel.text = "EQUIPAR";
                    skinActionButtonLabel.color = ArixuThemeColors.PanelBase;
                    skinActionButtonBg.color = ArixuThemeColors.NeonCyan;
                }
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
