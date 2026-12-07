using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace PocketArcade.Editor
{
    // Batch-mode helper for the official Firebase Unity SDK 14.2.0 and EDM4U
    // 1.2.190 (Packages/GoogleUnityPackages, added 2026-12-03). It runs the
    // External Dependency Manager's own Android Resolver; nothing is generated
    // by hand. EDM is reached through reflection so the compile-only test
    // (Tests/Compile-WithoutEditor.ps1) still builds without the SDK DLLs.
    // Run: Unity -batchmode -buildTarget Android -executeMethod
    //      PocketArcade.Editor.FirebaseAndroidSetup.Resolve
    public static class FirebaseAndroidSetup
    {
        private static string Toolchain()
        {
            string root = Environment.GetEnvironmentVariable("POCKET_ARCADE_ANDROID_TOOLCHAIN");
            if (string.IsNullOrEmpty(root)) root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../analysis-input/tools/unity-android-build"));
            return root;
        }

        private static void UseToolchain()
        {
            string root = Toolchain();
            foreach (var part in new[] { "OpenJDK", "SDK", "NDK" })
                if (!Directory.Exists(Path.Combine(root, part))) throw new InvalidOperationException("Android toolchain part missing: " + part);
            AndroidExternalToolsSettings.jdkRootPath = Path.Combine(root, "OpenJDK");
            AndroidExternalToolsSettings.sdkRootPath = Path.Combine(root, "SDK");
            AndroidExternalToolsSettings.ndkRootPath = Path.Combine(root, "NDK");
        }

        public static void Resolve()
        {
            int code = 1;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new InvalidOperationException("Run with -buildTarget Android.");
                UseToolchain();
                if (!BuildPocketArcade.FirebaseSdkInstalled()) throw new InvalidOperationException("Firebase.Analytics assembly is not loaded.");
                var resolver = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("GooglePlayServices.PlayServicesResolver", false))
                    .FirstOrDefault(t => t != null);
                if (resolver == null) throw new InvalidOperationException("EDM4U Android Resolver (GooglePlayServices.PlayServicesResolver) is not loaded.");
                var resolve = resolver.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Where(m => m.Name == "ResolveSync" && m.ReturnType == typeof(bool) && m.GetParameters().All(p => p.ParameterType == typeof(bool)))
                    .OrderBy(m => m.GetParameters().Length).FirstOrDefault();
                if (resolve == null) throw new InvalidOperationException("EDM4U ResolveSync(bool forceResolution) not found.");
                bool ok = (bool)resolve.Invoke(null, resolve.GetParameters().Select(p => (object)true).ToArray());
                Debug.Log("PocketArcade Firebase: EDM4U Android dependency resolution " + (ok ? "SUCCEEDED" : "FAILED") + ".");
                foreach (var assembly in new[] { "Firebase.App", "Firebase.Analytics", "Firebase.TaskExtension", "Firebase.Platform", "Google.JarResolver" })
                    Debug.Log("PocketArcade Firebase: assembly " + assembly + " " +
                        (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name.StartsWith(assembly, StringComparison.Ordinal)) ? "loaded" : "MISSING"));
                code = ok ? 0 : 1;
            }
            catch (Exception error)
            {
                Debug.LogError("PocketArcade Firebase: resolution failed: " + error.Message);
            }
            EditorApplication.Exit(code);
        }

        // Development (debug) APK that proves the Firebase-enabled Android build:
        // IL2CPP compiles the bridge, Gradle fetches the resolved Firebase
        // libraries and merges google-services resources. Not a release build:
        // its own folder, a test version label, player settings restored after.
        public static void BuildTestApk()
        {
            int code = 1;
            string previousVersion = PlayerSettings.bundleVersion;
            int previousCode = PlayerSettings.Android.bundleVersionCode;
            var previousJdk = AndroidExternalToolsSettings.jdkRootPath;
            var previousSdk = AndroidExternalToolsSettings.sdkRootPath;
            var previousNdk = AndroidExternalToolsSettings.ndkRootPath;
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            var previousCompiler = PlayerSettings.GetIl2CppCompilerConfiguration(android);
            var previousCodeGen = PlayerSettings.GetIl2CppCodeGeneration(android);
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new InvalidOperationException("Run with -buildTarget Android.");
                // 2026-12-07: on this 7.7 GB machine clang ran out of memory twice.
                // A test APK does not need optimised native code: Debug compiler
                // configuration and size-oriented code generation need far less
                // memory. Both are restored below; release routes are unaffected.
                PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Debug);
                PlayerSettings.SetIl2CppCodeGeneration(android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
                UseToolchain();
                BuildPocketArcade.Configure();
                BuildPocketArcade.ValidateModels();
                var defines = BuildPocketArcade.AndroidDefines(false);
                if (Array.IndexOf(defines, BuildPocketArcade.FirebaseDefine) < 0) throw new InvalidOperationException("Firebase define was not enabled.");
                // 2026-12-07: with the AdMob plugin the test APK also carries ads
                // (Google test units only) and gets its own file, so the earlier
                // Firebase-only test APK is kept.
                bool ads = Array.IndexOf(defines, BuildPocketArcade.AdMobDefine) >= 0;
                if (Array.IndexOf(defines, BuildPocketArcade.AdsLiveDefine) >= 0) throw new InvalidOperationException("Test APKs never use live ad units.");
                PlayerSettings.bundleVersion = ads ? "0.6.1-ads-test" : "0.6.0-firebase-test";
                // Above release 1.0.0 (code 12) so it installs over it on a test
                // device and keeps the saved progress (Android refuses downgrades).
                PlayerSettings.Android.bundleVersionCode = 13;
                const string output = "Builds/AndroidFirebaseTest";
                Directory.CreateDirectory(output);
                var report = UnityEditor.BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/Main.unity" },
                    locationPathName = output + (ads ? "/PocketArcadeOffline-ads-test.apk" : "/PocketArcadeOffline-firebase-test.apk"),
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                    extraScriptingDefines = defines
                });
                Debug.Log("PocketArcade Firebase: test APK build " + report.summary.result + " in " + report.summary.totalTime +
                    ", " + report.summary.totalErrors + " errors, " + report.summary.totalSize + " bytes.");
                code = report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1;
            }
            catch (Exception error)
            {
                Debug.LogError("PocketArcade Firebase: test APK build failed: " + error.Message);
            }
            finally
            {
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.Android.bundleVersionCode = previousCode;
                AndroidExternalToolsSettings.jdkRootPath = previousJdk;
                AndroidExternalToolsSettings.sdkRootPath = previousSdk;
                AndroidExternalToolsSettings.ndkRootPath = previousNdk;
                PlayerSettings.SetIl2CppCompilerConfiguration(android, previousCompiler);
                PlayerSettings.SetIl2CppCodeGeneration(android, previousCodeGen);
                AssetDatabase.SaveAssets();
            }
            EditorApplication.Exit(code);
        }
    }
}
