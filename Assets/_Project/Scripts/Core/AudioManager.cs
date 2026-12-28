using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Controlador de audio persistente entre escenas (DontDestroyOnLoad).
    /// Mantiene sincronizado el volumen maestro y el estado de mute guardado en PlayerPrefs
    /// al instante en MainMenu, GameScene y GameOver.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource sfxSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (sfxSource == null)
            {
                sfxSource = GetComponent<AudioSource>();
                if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
            }

            sfxSource.playOnAwake = false;
            sfxSource.loop = false;

            AudioSettingsManager.LoadAndApply();
            AudioSettingsManager.OnAudioSettingsChanged += HandleAudioSettingsChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                AudioSettingsManager.OnAudioSettingsChanged -= HandleAudioSettingsChanged;
                Instance = null;
            }
        }

        private void HandleAudioSettingsChanged(float masterVolume, bool isMuted)
        {
            AudioListener.volume = isMuted ? 0f : masterVolume;
        }

        public void PlayUiClick(AudioClip clip)
        {
            if (clip == null || sfxSource == null || AudioSettingsManager.IsMuted) return;
            sfxSource.PlayOneShot(clip, AudioSettingsManager.MasterVolume);
        }
    }
}
