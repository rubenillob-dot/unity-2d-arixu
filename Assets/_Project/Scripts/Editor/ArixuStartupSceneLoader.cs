#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Arixu.EditorTools
{
    /// <summary>
    /// Garantiza que, si Unity se abre en una escena vacía "Untitled", se abra automáticamente
    /// MainMenu.unity para que el flujo empiece siempre por el Menú Principal.
    /// </summary>
    [InitializeOnLoad]
    public static class ArixuStartupSceneLoader
    {
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        static ArixuStartupSceneLoader()
        {
            EditorApplication.delayCall += EnsureMainMenuOpenedIfUntitled;
        }

        private static void EnsureMainMenuOpenedIfUntitled()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.Application.isBatchMode) return;

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && System.IO.File.Exists(MainMenuPath))
            {
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }
        }
    }
}
#endif
