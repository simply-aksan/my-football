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
        private const string ApkOutputPath = "Builds/PitchLegend-v3.0-m1-debug.apk";
        private const string WinPreviewOutputPath = "Builds/WinPreview/PitchLegend-Preview.exe";

        [MenuItem("PitchLegend/1. Setup Main Scene & Project Settings")]
        public static void SetupSceneAndSettings()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.059f, 0.110f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();

            GameObject appGo = new GameObject("PitchLegendApp");
            appGo.AddComponent<GameAppController>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            PlayerSettings.companyName = "PitchLegend";
            PlayerSettings.productName = "Pitch Legend";
            PlayerSettings.bundleVersion = "3.0.0-m1";
            PlayerSettings.runInBackground = true;

            // Android defaults
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.pitchlegend.career");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.bundleVersionCode = 4;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            // Windows 9:16 Portrait Mobile Preview defaults
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 486;
            PlayerSettings.defaultScreenHeight = 864;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

            AssetDatabase.SaveAssets();
            Debug.Log("[PitchLegend] Main scene, Android & Windows 9:16 Preview settings configured.");
        }

        [MenuItem("PitchLegend/2. Build Windows 9:16 Mobile Preview (.exe)")]
        public static void BuildWindowsPortraitPreview()
        {
            SetupSceneAndSettings();

            string fullOutPath = Path.GetFullPath(WinPreviewOutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutPath));

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 486;
            PlayerSettings.defaultScreenHeight = 864;
            PlayerSettings.resizableWindow = true;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = fullOutPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[PitchLegend] Windows Preview build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            FileInfo fi = new FileInfo(fullOutPath);
            Debug.Log($"[PitchLegend] Windows 9:16 Mobile Preview built successfully: {fullOutPath} ({fi.Length:N0} bytes)");
        }

        [MenuItem("PitchLegend/3. Build Debug Android APK")]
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
