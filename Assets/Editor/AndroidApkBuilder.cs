using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace NyawangSunda.Editor
{
    public static class AndroidApkBuilder
    {
        public const string DefaultApkOutputPath = @"E:\Dokumen\Tools_dan_Backup\NyawangSunda_Builds\NyawangSunda_AR.apk";

        [MenuItem("Nyawang Sunda/Build Android APK")]
        public static void BuildApkMenu()
        {
            string outPath = BuildApk(DefaultApkOutputPath);
            EditorUtility.RevealInFinder(outPath);
        }

        public static void BuildApkBatchmode()
        {
            string outPath = ResolveOutputPathFromArgs() ?? DefaultApkOutputPath;
            BuildApk(outPath);
        }

        public static string BuildApk(string apkOutputPath)
        {
            if (string.IsNullOrEmpty(apkOutputPath))
            {
                apkOutputPath = DefaultApkOutputPath;
            }

            string fullPath = Path.GetFullPath(apkOutputPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    throw new InvalidOperationException("Failed to switch active build target to Android.");
                }
            }

            ConfigureAndroidPlayerSettings();

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainApp.unity" },
                locationPathName = fullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            Debug.Log($"[AndroidApkBuilder] result={summary.result} size={summary.totalSize / (1024f * 1024f):F2} MB warnings={summary.totalWarnings} errors={summary.totalErrors} path={fullPath}");

            if (summary.result != BuildResult.Succeeded || !File.Exists(fullPath))
            {
                throw new InvalidOperationException($"Android APK build failed: result={summary.result}, errors={summary.totalErrors}");
            }

            return fullPath;
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "Nyawang Sunda";
            PlayerSettings.productName = "Nyawang Sunda AR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nyawangsunda.ar");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Keep Portrait-only manifest lock expected by NyawangEditModeTests while CameraAR allows runtime Sensor AutoRotation.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // OpenGLES3 ensures reliable Vuforia camera background + ReadPixels capture across mid-range Android GPUs.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            ConfigureAndroidAppIcons();

            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureAndroidAppIcons()
        {
            Texture2D legacyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon.png");
            Texture2D adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon_AdaptiveBg.png");
            Texture2D adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/AppIcon/Nyawang_AppIcon_AdaptiveFg.png");

            if (legacyIcon != null)
            {
                PlatformIcon[] legacySlots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy);
                for (int i = 0; i < legacySlots.Length; i++)
                {
                    legacySlots[i].SetTextures(legacyIcon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy, legacySlots);

                PlatformIcon[] roundSlots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round);
                for (int i = 0; i < roundSlots.Length; i++)
                {
                    roundSlots[i].SetTextures(legacyIcon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round, roundSlots);
            }

            if (adaptiveBg != null && adaptiveFg != null)
            {
                PlatformIcon[] adaptiveSlots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
                for (int i = 0; i < adaptiveSlots.Length; i++)
                {
                    adaptiveSlots[i].SetTextures(adaptiveBg, adaptiveFg);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveSlots);
            }
        }

        private static string ResolveOutputPathFromArgs()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("-apkPath=", StringComparison.OrdinalIgnoreCase))
                {
                    return args[i].Substring("-apkPath=".Length).Trim('"');
                }
            }
            return null;
        }
    }
}
