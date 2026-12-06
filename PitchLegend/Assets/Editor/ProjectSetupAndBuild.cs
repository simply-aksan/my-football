using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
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
        private const string ApkOutputPath = "Builds/PitchLegend-v8.1-2K.apk";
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
            cam.backgroundColor = new Color(0.035f, 0.055f, 0.047f, 1f);
            cam.orthographic = true;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();

            GameObject appGo = new GameObject("PitchLegendApp");
            appGo.AddComponent<GameAppController>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            // Global 2K Ultra-Crisp Rendering Pipeline Settings
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.globalTextureMipmapLimit = 0;

            PlayerSettings.companyName = "PitchLegend";
            PlayerSettings.productName = "Pitch Legend";
            PlayerSettings.bundleVersion = "8.1.0";
            PlayerSettings.runInBackground = true;

            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.pitchlegend.career");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.optimizedFramePacing = true;

            ConfigureCustomAppIcons();

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 486;
            PlayerSettings.defaultScreenHeight = 864;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);

            AssetDatabase.SaveAssets();
            Debug.Log("[PitchLegend] Main scene, Custom App Icons, 2K Graphics, Android & Windows 9:16 Preview v8.1 settings configured.");
        }

        private static void ConfigureCustomAppIcons()
        {
            if (Directory.Exists(Path.Combine(Application.dataPath, "AppIcons")))
            {
                AssetDatabase.ImportAsset("Assets/AppIcons", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }

            Texture2D legacyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcons/app_icon.png");
            Texture2D roundIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcons/app_icon_round.png") ?? legacyIcon;
            Texture2D adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcons/adaptive_bg.png");
            Texture2D adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcons/adaptive_fg.png");

            if (legacyIcon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacyIcon }, IconKind.Any);

                PlatformIcon[] legacyIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy);
                if (legacyIcons != null)
                {
                    for (int i = 0; i < legacyIcons.Length; i++) legacyIcons[i].SetTexture(legacyIcon);
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy, legacyIcons);
                }
            }

            if (roundIcon != null)
            {
                PlatformIcon[] roundIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round);
                if (roundIcons != null)
                {
                    for (int i = 0; i < roundIcons.Length; i++) roundIcons[i].SetTexture(roundIcon);
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round, roundIcons);
                }
            }

            if (adaptiveBg != null && adaptiveFg != null)
            {
                PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
                if (adaptiveIcons != null)
                {
                    for (int i = 0; i < adaptiveIcons.Length; i++)
                    {
                        adaptiveIcons[i].SetTexture(adaptiveBg, 0);
                        adaptiveIcons[i].SetTexture(adaptiveFg, 1);
                    }
                    PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveIcons);
                }
            }

            Debug.Log($"[PitchLegend] App Icons configured: legacy={legacyIcon != null}, round={roundIcon != null}, adaptiveBg={adaptiveBg != null}, adaptiveFg={adaptiveFg != null}");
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
            Debug.Log($"[PitchLegend] Windows 9:16 Mobile Preview v7.0 built successfully: {fullOutPath} ({fi.Length:N0} bytes)");
        }

        [MenuItem("PitchLegend/3. Build Android APK (2K v8.1)")]
        public static void BuildAndroidDebugApk()
        {
            SetupSceneAndSettings();
            AssetDatabase.ImportAsset("Assets/Resources/Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/Resources/UI", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset("Assets/AppIcons", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);

            string fullOutPath = Path.GetFullPath(ApkOutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutPath));

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            // Release-speed clean APK (auto debug-signed for instant phone install, zero red Development Build watermark!)
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = fullOutPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[PitchLegend] Android APK build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            FileInfo fi = new FileInfo(fullOutPath);
            Debug.Log($"[PitchLegend] Android 2K v8.1 APK built successfully: {fullOutPath} ({fi.Length:N0} bytes)");
        }
    }
}
