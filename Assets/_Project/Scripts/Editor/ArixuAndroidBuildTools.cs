#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Arixu.Data;

namespace Arixu.EditorTools
{
    /// <summary>
    /// Automatización de configuración y compilación Android (Debug APK y Release AAB)
    /// para Unity 2D Arixu. Compatible con Unity 2022.3 LTS y Unity 6.
    /// </summary>
    public static class ArixuAndroidBuildTools
    {
        public const string AndroidPackageId = "com.imarixu.unity2darixu";
        public const string BuildsAndroidFolder = "Builds/Android";

        [MenuItem("Tools/Arixu/Build/4. Configure Android Settings", false, 40)]
        public static void ConfigureAndroidSettingsMenu()
        {
            ConfigureAndroidSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Arixu Android] Ajustes de Android aplicados (Landscape, API 24+, Safe Area, Package ID).");
        }

        [MenuItem("Tools/Arixu/Build/5. Build Android Debug APK (QA + Touch)", false, 41)]
        public static void BuildAndroidDebugApk()
        {
            BuildAndroid(isReleaseAab: false);
        }

        [MenuItem("Tools/Arixu/Build/6. Build Android Release AAB (Google Play)", false, 42)]
        public static void BuildAndroidReleaseAab()
        {
            BuildAndroid(isReleaseAab: true);
        }

        /// <summary>
        /// Punto de entrada para compilación desatendida por línea de comandos (-executeMethod).
        /// </summary>
        public static void BuildDebugApkFromCommandLine()
        {
            ArixuProjectBuilder.BuildCompleteBaseProject();
            bool ok = BuildAndroid(isReleaseAab: false);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "ImArixu";
            PlayerSettings.productName = "Unity 2D Arixu";
            PlayerSettings.bundleVersion = "0.1.0";

            // Orientación horizontal fija para arcade 2D estilo Fernanfloo
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // El fondo ocupa pantalla completa y SafeAreaFitter protege HUD y controles táctiles
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);

#if UNITY_6000_0_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidPackageId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, AndroidPackageId);
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // Aplicar icono de app desde ArtRegistry si existe
            ArtAssetRegistry art = AssetDatabase.LoadAssetAtPath<ArtAssetRegistry>(ArixuIncomingArtImporter.RegistryAssetPath);
            if (art != null && art.appIcon != null && art.appIcon.texture != null)
            {
#if UNITY_6000_0_OR_NEWER
                PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { art.appIcon.texture }, IconKind.Any);
#else
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, new[] { art.appIcon.texture });
#endif
            }
        }

        private static bool BuildAndroid(bool isReleaseAab)
        {
            ConfigureAndroidSettings();

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && File.Exists(s.path))
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogWarning("[Arixu Android] No había escenas en Build Settings. Ejecutando Build Base Project primero...");
                ArixuProjectBuilder.BuildCompleteBaseProject();
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[Arixu Android] No se pudo cambiar al Build Target Android. Instala 'Android Build Support' (SDK & NDK Tools + OpenJDK) desde Unity Hub.");
                    return false;
                }
            }

            Directory.CreateDirectory(BuildsAndroidFolder);

            EditorUserBuildSettings.buildAppBundle = isReleaseAab;
            string extension = isReleaseAab ? "aab" : "apk";
            string suffix = isReleaseAab ? "Release" : "Debug";
            string outputPath = Path.Combine(BuildsAndroidFolder, $"Unity2DArixu_{suffix}.{extension}");

            BuildOptions options = isReleaseAab
                ? BuildOptions.None
                : (BuildOptions.Development | BuildOptions.AllowDebugging);

            if (!isReleaseAab)
            {
                // En Debug APK usamos Mono si se prefiere iteración más rápida, o IL2CPP ARM64 si está configurado
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            }
            else
            {
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            }

            var buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Arixu Android] Build completada con éxito ({report.summary.totalSize / (1024f * 1024f):0.0} MB): {Path.GetFullPath(outputPath)}");
                return true;
            }

            Debug.LogError($"[Arixu Android] Error al compilar ({report.summary.result}): revisa la Console y que Android SDK/NDK/JDK estén activos en Unity Hub.");
            return false;
        }
    }
}
#endif
