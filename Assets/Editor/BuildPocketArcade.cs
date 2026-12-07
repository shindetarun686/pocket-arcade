using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Android;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PocketArcade.Editor
{
    public static class BuildPocketArcade
    {
        public static void BuildWindowsDemo()
        {
            BuildWindows(false);
        }

        public static void BuildWindowsPreview()
        {
            BuildWindows(true);
        }

        public static void BuildWebPreview()
        {
            Configure();
            ValidateModels();
            EnsureMainScene();
            PlayerSettings.productName = "Pocket Arcade Offline - Development Preview";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            // Always load the latest build; the demo server already disables HTTP caching.
            PlayerSettings.WebGL.dataCaching = false;
            // Keep runtime-created UI types available in this development preview.
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.WebGL.template = "PROJECT:PocketArcadePreview";
            PlayerSettings.defaultScreenWidth = 480;
            PlayerSettings.defaultScreenHeight = 854;
            const string output = "Builds/WebPreview";
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "POCKET_ARCADE_DEVELOPMENT_PREVIEW" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Web preview build failed: {report.summary.result}");
            File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new BuildSummary
            {
                app = Application.productName,
                packageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                unityVersion = Application.unityVersion,
                result = report.summary.result.ToString(),
                developmentPreview = true,
                originalParityVerified = false,
                sizeBytes = report.summary.totalSize.ToString(),
                finishedUtc = System.DateTime.UtcNow.ToString("O")
            }, true));
        }

        private static void BuildWindows(bool preview)
        {
            Configure();
            ValidateModels();
            EnsureMainScene();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.defaultScreenWidth = preview ? 480 : 540;
            PlayerSettings.defaultScreenHeight = preview ? 854 : 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = !preview;
            if (preview) PlayerSettings.productName = "Pocket Arcade Offline - Development Preview";
            var output = preview ? "Builds/WindowsPreview/PocketArcadeOfflinePreview" : "Builds/Windows/PocketArcadeOffline";
            Directory.CreateDirectory(output);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output + (preview ? "/PocketArcadeOfflinePreview.exe" : "/PocketArcadeOffline.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = preview ? BuildOptions.Development : BuildOptions.None,
                extraScriptingDefines = preview ? new[] { "POCKET_ARCADE_DEVELOPMENT_PREVIEW" } : new string[0]
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows demo build failed: {report.summary.result}");
            File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new BuildSummary
            {
                app = Application.productName,
                packageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                unityVersion = Application.unityVersion,
                result = report.summary.result.ToString(),
                developmentPreview = preview,
                originalParityVerified = false,
                sizeBytes = report.summary.totalSize.ToString(),
                finishedUtc = System.DateTime.UtcNow.ToString("O")
            }, true));
        }

        public static void BuildAndroidPreview()
        {
            var root = System.Environment.GetEnvironmentVariable("POCKET_ARCADE_ANDROID_TOOLCHAIN");
            if (string.IsNullOrEmpty(root)) throw new BuildFailedException("Set POCKET_ARCADE_ANDROID_TOOLCHAIN to the verified local toolchain.");
            var oldJdk = AndroidExternalToolsSettings.jdkRootPath;
            var oldSdk = AndroidExternalToolsSettings.sdkRootPath;
            var oldNdk = AndroidExternalToolsSettings.ndkRootPath;
            try
            {
                AndroidExternalToolsSettings.jdkRootPath = Path.Combine(root, "OpenJDK");
                AndroidExternalToolsSettings.sdkRootPath = Path.Combine(root, "SDK");
                AndroidExternalToolsSettings.ndkRootPath = Path.Combine(root, "NDK");
                Configure();
                ValidateModels();
                EnsureMainScene();
                PlayerSettings.productName = "Pocket Arcade";
                // Broadest reach Unity 6 allows: Android 6.0+, ARM 32/64-bit and x86_64.
                PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)23;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
                PlayerSettings.Android.buildApkPerCpuArchitecture = false;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3, UnityEngine.Rendering.GraphicsDeviceType.Vulkan });
                PlayerSettings.stripEngineCode = false;
                const string output = "Builds/AndroidPreview";
                Directory.CreateDirectory(output);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/Main.unity" },
                    locationPathName = output + "/PocketArcadeOffline-Preview-universal.apk",
                    extraScriptingDefines = AndroidDefines(false),
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Android preview failed: {report.summary.result}");
                File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new BuildSummary
                {
                    app = Application.productName,
                    packageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                    unityVersion = Application.unityVersion,
                    result = report.summary.result.ToString(),
                    developmentPreview = false,
                    originalParityVerified = false,
                    sizeBytes = report.summary.totalSize.ToString(),
                    finishedUtc = System.DateTime.UtcNow.ToString("O")
                }, true));
            }
            finally
            {
                AndroidExternalToolsSettings.jdkRootPath = oldJdk;
                AndroidExternalToolsSettings.sdkRootPath = oldSdk;
                AndroidExternalToolsSettings.ndkRootPath = oldNdk;
            }
        }

        public static void BuildAndroid()
        {
            Configure();
            ValidateModels();
            EnsureMainScene();
            Directory.CreateDirectory("Builds/Android");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = "Builds/Android/PocketArcadeOffline.apk",
                extraScriptingDefines = AndroidDefines(false),
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Android build failed: {report.summary.result}");
            File.WriteAllText("Builds/Android/build-summary.json", JsonUtility.ToJson(new BuildSummary
            {
                app = Application.productName,
                packageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                unityVersion = Application.unityVersion,
                result = report.summary.result.ToString(),
                sizeBytes = report.summary.totalSize.ToString(),
                finishedUtc = System.DateTime.UtcNow.ToString("O")
            }, true));
        }

        private static void EnsureMainScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            if (!File.Exists("Assets/Scenes/Main.unity"))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        }

        [System.Serializable]
        private sealed class BuildSummary
        {
            public string app;
            public string packageId;
            public string unityVersion;
            public string result;
            public bool developmentPreview;
            public bool originalParityVerified;
            public string sizeBytes;
            public string finishedUtc;
        }

        public static void ValidateModels()
        {
            for (var seed = 1; seed <= 100; seed++)
            {
                var sums = new NumberSumsPuzzle(seed);
                if (sums.IsSolved()) throw new BuildFailedException("Empty Number Sums puzzle was solved.");
                for (var row = 0; row < NumberSumsPuzzle.Size; row++)
                for (var column = 0; column < NumberSumsPuzzle.Size; column++)
                    sums.Marks[row, column] = sums.Solution[row, column] ? 1 : 2;
                if (!sums.IsSolved()) throw new BuildFailedException("Generated Number Sums solution was rejected.");
            }
            var match = new MatchingNumbersBoard(1);
            match.Restore(new[] { 1, 9, 0, 0, 4, 4 }, 0);
            if (!match.TryMatch(0, 1) || match.Score != 20 || !match.Undo() || match.Score != 0)
                throw new BuildFailedException("Matching Numbers score/undo check failed.");
            Debug.Log("Pocket Arcade model validation passed.");
        }

        // Firebase Analytics (2026-12-03). PocketArcadeApp.Firebase.cs is compiled
        // into Android players only with this define, which every Android build
        // route sets once the official Firebase Unity SDK (Firebase.Analytics
        // assembly) is installed. Without the SDK the APK keeps the discarding
        // sink, as before. With the SDK, Assets/google-services.json must exist
        // and be registered for this app's package, or the build stops.
        public const string FirebaseDefine = "POCKET_ARCADE_FIREBASE";

        public static bool FirebaseSdkInstalled()
        {
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetName().Name == "Firebase.Analytics") return true;
            return false;
        }

        public static string[] FirebaseAndroidDefines()
        {
            if (!FirebaseSdkInstalled())
            {
                Debug.LogWarning("Firebase Unity SDK is not installed: this Android build sends no analytics.");
                return new string[0];
            }
            const string config = "Assets/google-services.json";
            if (!File.Exists(config)) throw new BuildFailedException("Firebase SDK is installed but " + config + " is missing.");
            string package = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (!System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(config), "\"package_name\"\\s*:\\s*\"" + System.Text.RegularExpressions.Regex.Escape(package) + "\""))
                throw new BuildFailedException(config + " is not registered for " + package + ".");
            Debug.Log("Firebase Analytics enabled for " + package + ".");
            return new[] { FirebaseDefine };
        }

        // Google Mobile Ads (2026-12-04). PocketArcadeApp.AdMob.cs is compiled into
        // Android players only with POCKET_ARCADE_ADMOB, set here once the official
        // plugin (GoogleMobileAds assembly) is installed. The plugin's settings
        // asset must hold a real AdMob app ID: the SDK stops the app without one.
        // Ad units are Google's test units unless liveAds adds POCKET_ARCADE_ADS_LIVE
        // (release route only, on request: set POCKET_ARCADE_ADS_LIVE=1).
        public const string AdMobDefine = "POCKET_ARCADE_ADMOB";
        public const string AdsLiveDefine = "POCKET_ARCADE_ADS_LIVE";
        private const string AdMobSettings = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        public static bool AdMobSdkInstalled()
        {
            foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetName().Name == "GoogleMobileAds") return true;
            return false;
        }

        public static string[] AdMobAndroidDefines(bool liveAds)
        {
            if (!AdMobSdkInstalled())
            {
                Debug.LogWarning("Google Mobile Ads plugin is not installed: this Android build shows no ads.");
                return new string[0];
            }
            if (!File.Exists(AdMobSettings)) throw new BuildFailedException(AdMobSettings + " is missing.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(AdMobSettings), @"adMobAndroidAppId:\s*ca-app-pub-\d{16}~\d{10}\b"))
                throw new BuildFailedException(AdMobSettings + " has no valid AdMob Android app ID.");
            Debug.Log("AdMob enabled with " + (liveAds ? "LIVE" : "Google test") + " ad units.");
            return liveAds ? new[] { AdMobDefine, AdsLiveDefine } : new[] { AdMobDefine };
        }

        // Every Android route: Firebase Analytics and AdMob defines together.
        public static string[] AndroidDefines(bool liveAds)
        {
            var defines = new System.Collections.Generic.List<string>(FirebaseAndroidDefines());
            defines.AddRange(AdMobAndroidDefines(liveAds));
            return defines.ToArray();
        }

        public static void Configure()
        {
            PlayerSettings.companyName = "Pocket Arcade Studio";
            PlayerSettings.productName = "Pocket Arcade Offline";
            PlayerSettings.bundleVersion = "0.4.1";
            PlayerSettings.Android.bundleVersionCode = 6;
            // Official package (2026-12-03). Builds up to 0.5.9 used com.pocketarcade.offlinegames.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ezygamers.offlinegame");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;
            PocketArcadeIcon.Configure();
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settingsAssets.Length > 0)
            {
                var settings = new SerializedObject(settingsAssets[0]);
                var inputHandler = settings.FindProperty("activeInputHandler");
                if (inputHandler != null)
                {
                    inputHandler.intValue = 0;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            EditorUserBuildSettings.buildAppBundle = false;
            AssetDatabase.SaveAssets();
        }
    }
}
