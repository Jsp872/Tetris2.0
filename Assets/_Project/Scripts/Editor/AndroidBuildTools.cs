using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Tetris.Editor {
    /// <summary>
    /// Menu Tetris/Android : réglages du Player pour le téléphone (portrait, IL2CPP, ARM64) et build d'un APK de test.
    /// Les réglages sont posés par l'API plutôt que dans ProjectSettings.asset : à lancer une fois, puis à versionner.
    /// </summary>
    public static class AndroidBuildTools {
        const string ApplicationId = "com.tetris2.game";
        const string ApkPath = "Builds/Android/Tetris2.apk";

        [MenuItem("Tetris/Android/Configurer le Player")]
        public static void ConfigurePlayer() {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ApplicationId);

            // Portrait uniquement (l'interface est conçue pour 540 px de large, voir ResponsiveUi).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            AssetDatabase.SaveAssets();
            Debug.Log("Player Android configuré : portrait, IL2CPP, ARM64, API 26+.");
        }

        [MenuItem("Tetris/Android/Construire l'APK")]
        public static void BuildApk() {
            ConfigurePlayer();

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));

            var options = new BuildPlayerOptions {
                scenes = scenes,
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded) {
                Debug.Log($"APK construit : {Path.GetFullPath(ApkPath)} ({report.summary.totalSize / (1024 * 1024)} Mo)");
            }
            else {
                Debug.LogError($"Build Android échoué : {report.summary.result}, {report.summary.totalErrors} erreur(s).");
            }
        }
    }
}
