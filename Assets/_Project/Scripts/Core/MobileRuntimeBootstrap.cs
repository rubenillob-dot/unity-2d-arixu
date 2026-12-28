using UnityEngine;

namespace Arixu.Core
{
    /// <summary>
    /// Inicializa ajustes clave de rendimiento y tacto en dispositivos móviles (Android)
    /// automáticamente antes de cargar la primera escena.
    /// </summary>
    public static class MobileRuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureMobileRuntime()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Input.multiTouchEnabled = true;

            if (Application.isMobilePlatform)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
        }
    }
}
