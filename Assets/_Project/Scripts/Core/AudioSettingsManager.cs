using System;
using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Gestiona el volumen maestro y el estado de silencio (mute) persistidos en PlayerPrefs.
    /// Se aplica automáticamente al arrancar el juego y notifica cambios a cualquier menú de Ajustes.
    /// </summary>
    public static class AudioSettingsManager
    {
        public static float MasterVolume { get; private set; } = 0.85f;
        public static bool IsMuted { get; private set; }

        public static event Action<float, bool> OnAudioSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnBoot()
        {
            LoadAndApply();
        }

        public static void LoadAndApply()
        {
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(GameTagsAndLayers.PrefMasterVolume, 0.85f));
            IsMuted = PlayerPrefs.GetInt(GameTagsAndLayers.PrefIsMuted, 0) == 1;
            ApplyToAudioListener();
        }

        public static void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            if (MasterVolume > 0.001f && IsMuted)
            {
                IsMuted = false;
                PlayerPrefs.SetInt(GameTagsAndLayers.PrefIsMuted, 0);
            }

            PlayerPrefs.SetFloat(GameTagsAndLayers.PrefMasterVolume, MasterVolume);
            PlayerPrefs.Save();

            ApplyToAudioListener();
            OnAudioSettingsChanged?.Invoke(MasterVolume, IsMuted);
        }

        public static void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(GameTagsAndLayers.PrefIsMuted, IsMuted ? 1 : 0);
            PlayerPrefs.Save();

            ApplyToAudioListener();
            OnAudioSettingsChanged?.Invoke(MasterVolume, IsMuted);
        }

        public static void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        private static void ApplyToAudioListener()
        {
            AudioListener.volume = IsMuted ? 0f : MasterVolume;
            AudioListener.pause = false;
        }
    }
}
