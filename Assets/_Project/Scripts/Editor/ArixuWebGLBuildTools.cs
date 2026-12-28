#if UNITY_EDITOR
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Arixu.EditorTools
{
    /// <summary>
    /// Pipeline de exportación WebGL independiente para compartir avances en web (Unity Play / itch.io)
    /// en Builds/WebGL/ sin mezclar carpetas ni alterar la configuración principal de Android.
    /// </summary>
    public static class ArixuWebGLBuildTools
    {
        public const string BuildsWebGLFolder = "Builds/WebGL";
        public const string BuildsWebGLSiteFolder = "Builds/WebGL/Site";
        public const string BuildsWebGLZipPath = "Builds/WebGL/Unity2DArixu_WebGL.zip";

        [MenuItem("Tools/Arixu/Build/7. Build WebGL Preview (Builds/WebGL - Sin tocar Android)", false, 43)]
        public static void BuildWebGLPreviewMenu()
        {
            BuildWebGLPreview(restorePreviousTarget: true);
        }

        /// <summary>
        /// Punto de entrada CLI (-executeMethod) para generar un avance WebGL en Builds/WebGL/.
        /// </summary>
        public static void BuildWebGLPreviewFromCommandLine()
        {
            bool ok = BuildWebGLPreview(restorePreviousTarget: false);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static bool BuildWebGLPreview(bool restorePreviousTarget)
        {
            BuildTarget previousTarget = EditorUserBuildSettings.activeBuildTarget;
            BuildTargetGroup previousGroup = BuildPipeline.GetBuildTargetGroup(previousTarget);

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogWarning("[Arixu WebGL] No había escenas en Build Settings. Ejecutando Build Base Project primero...");
                ArixuProjectBuilder.BuildCompleteBaseProject();
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
                if (!switched)
                {
                    Debug.LogError("[Arixu WebGL] No se pudo cambiar al target WebGL. Instala 'WebGL Build Support' en Unity Hub.");
                    return false;
                }
            }

            // Ajustes seguros para Unity Play y servidores estáticos (sin tocar PlayerSettings.Android)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            if (Directory.Exists(BuildsWebGLSiteFolder))
            {
                Directory.Delete(BuildsWebGLSiteFolder, true);
            }
            Directory.CreateDirectory(BuildsWebGLSiteFolder);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = BuildsWebGLSiteFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;

            if (succeeded)
            {
                TryCreateUploadZip();
                Debug.Log($"[Arixu WebGL] Avance WebGL generado en: {Path.GetFullPath(BuildsWebGLSiteFolder)} (ZIP listo: {Path.GetFullPath(BuildsWebGLZipPath)})");
            }
            else
            {
                Debug.LogError($"[Arixu WebGL] Error al compilar WebGL ({report.summary.result}).");
            }

            // Devolver automáticamente el target principal a Android (o al target previo) para no romper tu flujo móvil
            if (restorePreviousTarget && previousTarget != BuildTarget.WebGL && previousGroup != BuildTargetGroup.Unknown)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(previousGroup, previousTarget);
                Debug.Log($"[Arixu WebGL] Target principal restaurado a: {previousTarget}");
            }

            return succeeded;
        }

        private static void TryCreateUploadZip()
        {
            try
            {
                if (File.Exists(BuildsWebGLZipPath))
                {
                    File.Delete(BuildsWebGLZipPath);
                }

                ZipFile.CreateFromDirectory(BuildsWebGLSiteFolder, BuildsWebGLZipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[Arixu WebGL] Build creada correctamente, pero no se pudo empaquetar el ZIP automáticamente: {ex.Message}");
            }
        }
    }
}
#endif
