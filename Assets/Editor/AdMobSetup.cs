using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PocketArcade.Editor
{
    // Batch-mode import of the official Google Mobile Ads Unity plugin 11.7.0
    // (GoogleMobileAds-v11.7.0.unitypackage from github.com/googleads/
    // googleads-mobile-unity releases; added 2026-12-04).
    //
    // Firebase 14.2.0 needs Google's EDM 1.2.190 (com.google.external-dependency-manager),
    // while this plugin's first-import installer would add Unity's EDM 2.1.1
    // (com.unity.external-dependency-manager). Both ship Google.JarResolver /
    // Google.VersionHandler assemblies and cannot coexist. The plugin supports
    // opting out of its EDM installer (GoogleMobileAdsSettings
    // .enableExternalDependencyManager = false) and then resolves its
    // dependencies with whichever EDM is present, found by reflection. The
    // settings asset is written in the same import, before the plugin's editor
    // code ever runs, so Unity's EDM is never added.
    //
    // Until the real AdMob IDs are supplied, the Android App ID is Google's
    // public sample App ID, which only serves test ads.
    //
    // Run: Unity -batchmode -buildTarget Android -executeMethod
    //      PocketArcade.Editor.AdMobSetup.Import
    public static class AdMobSetup
    {
        public const string SettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        // GUID of Assets/GoogleMobileAds/Editor/GoogleMobileAdsSettings.cs in the 11.7.0 package.
        private const string SettingsScriptGuid = "a187246822bbb47529482707f3e0eff8";
        public const string GoogleSampleAndroidAppId = "ca-app-pub-3940256099942544~3347511713";

        private static string PackagePath()
        {
            string path = Environment.GetEnvironmentVariable("POCKET_ARCADE_ADMOB_UNITYPACKAGE");
            if (string.IsNullOrEmpty(path))
                path = Path.GetFullPath(Path.Combine(Application.dataPath, "../../backups/pre-admob-2026-12-04/GoogleMobileAds-v11.7.0.unitypackage"));
            return path;
        }

        private const string PendingKey = "PocketArcade.AdMobImport.Pending";

        // ImportPackage is asynchronous in batch mode: finish from the import
        // callback, or after the domain reload that the imported scripts cause.
        public static void Import()
        {
            try
            {
                string package = PackagePath();
                if (!File.Exists(package)) throw new FileNotFoundException("Google Mobile Ads unitypackage not found", package);
                if (Directory.Exists("Assets/ExternalDependencyManager"))
                    throw new InvalidOperationException("A second EDM copy exists in Assets/ExternalDependencyManager; remove it first.");
                if (ManifestDeclaresUnityEdm()) throw new InvalidOperationException("Unity's EDM is already declared in Packages/manifest.json.");
                // The opt-out must exist before the plugin's editor code first runs.
                WriteSettings();
                AssetDatabase.ImportAsset(SettingsPath, ImportAssetOptions.ForceUpdate);
                SessionState.SetBool(PendingKey, true);
                AssetDatabase.importPackageCompleted += name => Finish();
                AssetDatabase.importPackageFailed += (name, message) => Fail("import failed: " + message);
                AssetDatabase.importPackageCancelled += name => Fail("import cancelled");
                AssetDatabase.ImportPackage(package, false);
            }
            catch (Exception error) { Fail(error.Message); }
        }

        [InitializeOnLoadMethod]
        private static void ResumeAfterReload()
        {
            if (Application.isBatchMode && SessionState.GetBool(PendingKey, false))
                EditorApplication.delayCall += Finish;
        }

        private static void Finish()
        {
            if (!SessionState.GetBool(PendingKey, false)) return;
            SessionState.SetBool(PendingKey, false);
            int code = 1;
            try
            {
                AssetDatabase.SaveAssets();
                if (!File.Exists("Assets/Plugins/Android/googlemobileads-unity.aar")) throw new InvalidOperationException("Plugin Android library was not imported.");
                if (!File.Exists("Assets/GoogleMobileAds/GoogleMobileAds.dll")) throw new InvalidOperationException("Plugin assemblies were not imported.");
                if (Directory.Exists("Assets/ExternalDependencyManager")) throw new InvalidOperationException("The package added a second EDM copy.");
                if (ManifestDeclaresUnityEdm()) throw new InvalidOperationException("Unity's EDM was added to Packages/manifest.json.");
                if (!File.ReadAllText(SettingsPath).Contains("enableExternalDependencyManager: 0")) throw new InvalidOperationException("EDM opt-out missing from the settings asset.");
                Debug.Log("PocketArcade AdMob: Google Mobile Ads 11.7.0 imported; EDM installer opted out; Android App ID = Google sample (test ads).");
                code = 0;
            }
            catch (Exception error) { Debug.LogError("PocketArcade AdMob: import check failed: " + error.Message); }
            EditorApplication.Exit(code);
        }

        private static void Fail(string message)
        {
            SessionState.SetBool(PendingKey, false);
            Debug.LogError("PocketArcade AdMob: " + message);
            EditorApplication.Exit(1);
        }

        private static bool ManifestDeclaresUnityEdm()
        {
            return File.ReadAllText("Packages/manifest.json").Contains("\"com.unity.external-dependency-manager\"");
        }

        // Same fields the plugin's own settings asset holds. Only the EDM
        // opt-out and the Android App ID differ from the plugin defaults.
        private static void WriteSettings()
        {
            if (File.Exists(SettingsPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
            File.WriteAllText(SettingsPath,
                "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n" +
                "  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n" +
                "  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n" +
                "  m_Script: {fileID: 11500000, guid: " + SettingsScriptGuid + ", type: 3}\n" +
                "  m_Name: GoogleMobileAdsSettings\n  m_EditorClassIdentifier: \n" +
                "  adMobAndroidAppId: " + GoogleSampleAndroidAppId + "\n  adMobIOSAppId: \n" +
                "  enableKotlinXCoroutinesPackagingOption: 1\n  enableGradleBuildPreProcessor: 1\n" +
                "  disableOptimizeInitialization: 0\n  disableOptimizeAdLoading: 0\n" +
                "  userTrackingUsageDescription: \n  userLanguage: en\n" +
                "  overrideDefaultGmaAndroidSdk: 0\n  selectedGmaAndroidSdk: 0\n" +
                "  enableExternalDependencyManager: 0\n  edmPackageDetected: 0\n  addedEdmVersion: \n" +
                "  debugGeography: 0\n  testDeviceHashedIds: []\n");
        }
    }
}
