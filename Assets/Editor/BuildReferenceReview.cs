using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Android;
using UnityEngine;

namespace PocketArcade.Editor
{
    public static class BuildReferenceReview
    {
        public static void Windows() { Build(false); }
        public static void WindowsSetup() { Build(false, true); }
        public static void Web() { Build(true); }
        public static void WebSetup() { Build(true, true); }

        // App icon: the user's own "EZY Gamers Studios" logo (HD re-render in Assets/AppIcon).
        // Legacy + round icons use the full logo; adaptive icons use a cyan background
        // layer and the logo inside the Android safe zone as foreground.
        private static void ApplyAppIcon()
        {
            const string dir = "Assets/AppIcon/";
            foreach (var name in new[] { "ezy-icon-square.png", "ezy-icon-round.png", "ezy-icon-foreground.png", "ezy-icon-background.png" })
            {
                var importer = AssetImporter.GetAtPath(dir + name) as TextureImporter;
                if (importer == null) { AssetDatabase.ImportAsset(dir + name, ImportAssetOptions.ForceSynchronousImport); importer = AssetImporter.GetAtPath(dir + name) as TextureImporter; }
                if (importer != null && (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.maxTextureSize < 2048))
                {
                    importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048;
                    importer.SaveAndReimport();
                }
            }
            var square = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "ezy-icon-square.png");
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "ezy-icon-round.png");
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "ezy-icon-foreground.png");
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "ezy-icon-background.png");
            if (square == null || round == null || foreground == null || background == null)
                throw new BuildFailedException("App icon textures are missing in " + dir);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { square }, IconKind.Any);
            var legacy = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy);
            foreach (var icon in legacy) icon.SetTexture(square);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy, legacy);
            var roundIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round);
            foreach (var icon in roundIcons) icon.SetTexture(round);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round, roundIcons);
            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(background, foreground);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptive);
            Debug.Log("PocketArcade app icon applied: EZY Gamers Studios (legacy " + legacy.Length + ", round " + roundIcons.Length + ", adaptive " + adaptive.Length + ")");
        }

        public static void Android()
        {
            string toolchain = Environment.GetEnvironmentVariable("POCKET_ARCADE_ANDROID_TOOLCHAIN");
            if (string.IsNullOrEmpty(toolchain)) throw new BuildFailedException("Verified Android toolchain path is required.");
            var previousJdk = AndroidExternalToolsSettings.jdkRootPath;
            var previousSdk = AndroidExternalToolsSettings.sdkRootPath;
            var previousNdk = AndroidExternalToolsSettings.ndkRootPath;
            try
            {
                AndroidExternalToolsSettings.jdkRootPath = Path.Combine(toolchain, "OpenJDK");
                AndroidExternalToolsSettings.sdkRootPath = Path.Combine(toolchain, "SDK");
                AndroidExternalToolsSettings.ndkRootPath = Path.Combine(toolchain, "NDK");
                BuildPocketArcade.Configure();
                BuildPocketArcade.ValidateModels();
                // Same Nuts mesh import step as the web setup build.
                ReferenceModelImporter.EnsureReadable();
                // Crisp UI art: ASTC 4x4 + mipmaps, no 1024 cap (quality-20261127).
                TextureQualityPolicy.EnsureAll();
                if (!Art.HasReferenceArtwork || Art.ReferenceMenuFont == null)
                    throw new BuildFailedException("Verified poster/font references are missing.");
                PlayerSettings.productName = "Pocket Arcade";
                PlayerSettings.bundleVersion = "1.0.0";   // launch version (user decision 2026-12-03)
                PlayerSettings.Android.bundleVersionCode = 12; // continues after the last review build (11)
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                // Device compatibility (quality-20261127): fill any phone, 21:9 or
                // foldable cover screen. The project uses the Native aspect mode and
                // a resizeable activity, so this cap only matters if Custom is chosen.
                PlayerSettings.Android.maxAspectRatio = 2.7f;
                PlayerSettings.Android.resizeableActivity = true;
                PlayerSettings.Android.renderOutsideSafeArea = true;   // safe area handled in PocketArcadeApp.BuildCanvas
                PlayerSettings.Android.optimizedFramePacing = true;    // Swappy pacing for 60/90/120 Hz displays
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
                PlayerSettings.stripEngineCode = false;
                ApplyAppIcon();
                const string output = "Builds/AndroidSetupReview";
                Directory.CreateDirectory(output);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/Main.unity" },
                    locationPathName = output + "/PocketArcadeOffline-1.0.0.apk",
                    extraScriptingDefines = BuildPocketArcade.AndroidDefines(Environment.GetEnvironmentVariable("POCKET_ARCADE_ADS_LIVE") == "1"),
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Reference APK failed: " + report.summary.result);
                File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new Summary
                {
                    result = report.summary.result.ToString(), finishedUtc = DateTime.UtcNow.ToString("O"),
                    target = "Android", sizeBytes = report.summary.totalSize.ToString(), unityVersion = Application.unityVersion
                }, true));
            }
            finally
            {
                AndroidExternalToolsSettings.jdkRootPath = previousJdk;
                AndroidExternalToolsSettings.sdkRootPath = previousSdk;
                AndroidExternalToolsSettings.ndkRootPath = previousNdk;
            }
        }

        private static void Build(bool web, bool setup = false)
        {
            BuildPocketArcade.Configure();
            BuildPocketArcade.ValidateModels();
            ReferenceModelImporter.EnsureReadable();
            TextureQualityPolicy.EnsureAll();
            if (!Art.HasReferenceArtwork || Art.ReferenceMenuFont == null)
                throw new BuildFailedException("Verified poster/font references are missing.");
            PlayerSettings.productName = "Pocket Arcade - Reference Review";
            PlayerSettings.companyName = "Pocket Arcade";
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1209;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.stripEngineCode = false;
            string output = web ? (setup ? "Builds/SetupNutsReviewWeb" : "Builds/ReferenceReviewWeb") : (setup ? "Builds/SetupNutsReviewWindows" : "Builds/ReferenceReviewWindows");
            if (setup) PlayerSettings.bundleVersion = "0.6.0-web-preview";
            // Optional staging folder; the caller swaps it in after success.
            string staging = Environment.GetEnvironmentVariable("POCKET_ARCADE_WEB_OUTPUT");
            if (web && setup && !string.IsNullOrEmpty(staging)) output = staging;
            Directory.CreateDirectory(output);
            if (web)
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.dataCaching = false;
                PlayerSettings.WebGL.template = "PROJECT:ReferenceReview";
            }
            else PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = web ? output : output + "/PocketArcadeReferenceReview.exe",
                target = web ? BuildTarget.WebGL : BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                // Same presentation paths as the APK: no video-only shortcut define.
                extraScriptingDefines = new[] { "POCKET_ARCADE_DEVELOPMENT_PREVIEW" }
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Reference review failed: " + report.summary.result);
            File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new Summary
            {
                result = report.summary.result.ToString(), finishedUtc = DateTime.UtcNow.ToString("O"),
                    target = web ? "WebGL" : "Windows", sizeBytes = report.summary.totalSize.ToString(), unityVersion = Application.unityVersion,
                    scope = setup ? "Web approval: 60 playable games with setup screens; 17 rebuilt or matched from APK data on 2026-11-30 with own art. Original parity is not claimed." : "20 original-reference posters; recorded launcher/settings; Water Sort and Maze Paint evidence-derived presentation"
            }, true));
        }

        [Serializable] private sealed class Summary
        {
            public string result, finishedUtc, target, sizeBytes, unityVersion;
            public string scope = "20 original-reference posters; recorded launcher/settings; Water Sort view-only motion";
            public bool originalParityVerified = false;
        }
    }
}
