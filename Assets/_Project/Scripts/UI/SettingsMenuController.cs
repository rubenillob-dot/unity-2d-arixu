using UnityEngine;
using UnityEngine.UI;
using Arixu.Core;

namespace Arixu.UI
{
    /// <summary>
    /// Menú de Ajustes reutilizable (accesible desde MainMenu y desde el menú de Pausa en GameScene).
    /// Muestra los controles claros de PC y Android, slider de volumen maestro y botón Mute/Unmute
    /// guardados persistentemente con PlayerPrefs.
    /// </summary>
    public class SettingsMenuController : MonoBehaviour
    {
        [Header("Panel Raíz")]
        [SerializeField] private GameObject panelRoot;

        [Header("Controles de Audio (PlayerPrefs)")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Text volumeValueText;
        [SerializeField] private Button muteToggleButton;
        [SerializeField] private Text muteButtonLabel;
        [SerializeField] private Image muteButtonBackground;

        [Header("Guía de Controles y Cierre")]
        [SerializeField] private Text controlsExplanationText;
        [SerializeField] private Button closeButton;

        [Header("Colores Botón Mute")]
        [SerializeField] private Color unmutedColor = new Color(0.086f, 0.898f, 0.549f); // #16E58C
        [SerializeField] private Color mutedColor = new Color(1f, 0.2f, 0.333f);         // #FF3355

        public const string DefaultControlsExplanation =
            "CONTROLES EN PC:\n" +
            "• Mover a la izquierda: A  o  Flecha Izquierda (←)\n" +
            "• Mover a la derecha: D  o  Flecha Derecha (→)\n" +
            "• Saltar: Espacio  o  Flecha Arriba (↑)\n" +
            "• Agacharse (esquivar): S  o  Flecha Abajo (↓)\n" +
            "• Atacar / Lanzar arma: J, K, Z, X, Shift  o  Click\n" +
            "• Cambiar arma: Q / E  o  1-5   |   Cambiar estilo: C   |   Pausa: P / Esc\n\n" +
            "CONTROLES EN ANDROID (TÁCTIL):\n" +
            "• Izq / Der / Agachar (abajo-izq) · Saltar / Atacar / Arma (abajo-der) · Pausa (||)";

        private bool suppressSliderCallback;

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;

            AudioSettingsManager.LoadAndApply();

            if (controlsExplanationText != null && string.IsNullOrEmpty(controlsExplanationText.text))
            {
                controlsExplanationText.text = DefaultControlsExplanation;
            }

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.onValueChanged.RemoveAllListeners();
                volumeSlider.onValueChanged.AddListener(HandleVolumeSliderChanged);
            }

            if (muteToggleButton != null)
            {
                muteToggleButton.onClick.RemoveAllListeners();
                muteToggleButton.onClick.AddListener(HandleMuteClicked);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            RefreshAudioUI(AudioSettingsManager.MasterVolume, AudioSettingsManager.IsMuted);
        }

        private void OnEnable()
        {
            AudioSettingsManager.OnAudioSettingsChanged += RefreshAudioUI;
            RefreshAudioUI(AudioSettingsManager.MasterVolume, AudioSettingsManager.IsMuted);
        }

        private void OnDisable()
        {
            AudioSettingsManager.OnAudioSettingsChanged -= RefreshAudioUI;
        }

        public void Open()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshAudioUI(AudioSettingsManager.MasterVolume, AudioSettingsManager.IsMuted);
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void HandleVolumeSliderChanged(float value)
        {
            if (suppressSliderCallback) return;
            AudioSettingsManager.SetMasterVolume(value);
        }

        private void HandleMuteClicked()
        {
            AudioSettingsManager.ToggleMute();
        }

        private void RefreshAudioUI(float volume, bool muted)
        {
            if (volumeSlider != null)
            {
                suppressSliderCallback = true;
                volumeSlider.value = muted ? 0f : volume;
                suppressSliderCallback = false;
            }

            if (volumeValueText != null)
            {
                int pct = muted ? 0 : Mathf.RoundToInt(volume * 100f);
                volumeValueText.text = muted ? "VOLUMEN: 0% (SILENCIADO)" : $"VOLUMEN: {pct}%";
            }

            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = muted ? "DESMUTEAR SONIDO" : "MUTEAR SONIDO";
            }

            if (muteButtonBackground != null)
            {
                muteButtonBackground.color = muted ? mutedColor : unmutedColor;
            }
        }
    }
}
