using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PitchLegend.UI;

namespace PitchLegend.Editor
{
    public static class ProjectSetupAndBuild
    {
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string ApkOutputPath = "Builds/PitchLegend-v2.1-debug.apk";

        [MenuItem("PitchLegend/1. Setup Main Scene & Android Settings")]
        public static void SetupSceneAndSettings()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.043f, 0.071f, 0.125f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            GameObject appGo = new GameObject("PitchLegendApp");
            appGo.AddComponent<GameAppController>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            PlayerSettings.companyName = "PitchLegend";
            PlayerSettings.productName = "Pitch Legend";
            PlayerSettings.bundleVersion = "2.1.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.pitchlegend.career");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PitchLegend] Main scene and Android PlayerSettings configured successfully.");
        }

        [MenuItem("PitchLegend/2. Build Debug Android APK")]
        public static void BuildAndroidDebugApk()
        {
            SetupSceneAndSettings();

            string fullOutPath = Path.GetFullPath(ApkOutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutPath));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            EditorUserBuildSettings.development = true;
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = fullOutPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[PitchLegend] Android APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            FileInfo fi = new FileInfo(fullOutPath);
            Debug.Log($"[PitchLegend] Android APK built successfully: {fullOutPath} ({fi.Length:N0} bytes)");
        }
    }
}
