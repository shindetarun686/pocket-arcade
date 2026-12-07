using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PocketArcade.Editor
{
    public static class BuildVideoReview
    {
        public static void Web() { Build(true); }
        public static void Windows() { Build(false); }

        private static void Build(bool web)
        {
            BuildPocketArcade.ValidateModels();
            PlayerSettings.productName = "Pocket Arcade - Video UI Review";
            PlayerSettings.companyName = "Pocket Arcade Review";
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 1209;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.stripEngineCode = false;
            string output = web ? "Builds/VideoReviewWeb" : "Builds/VideoReviewWindows";
            Directory.CreateDirectory(output);
            if (web)
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.WebGL, ScriptingImplementation.IL2CPP);
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.template = "PROJECT:VideoReview";
            }
            else PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = web ? output : output + "/PocketArcadeVideoReview.exe",
                target = web ? BuildTarget.WebGL : BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "POCKET_ARCADE_VIDEO_REVIEW", "POCKET_ARCADE_DEVELOPMENT_PREVIEW" }
            });
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Video review build failed: " + report.summary.result);
            File.WriteAllText(output + "/build-summary.json", JsonUtility.ToJson(new Summary
            {
                result = report.summary.result.ToString(), finishedUtc = DateTime.UtcNow.ToString("O"),
                target = web ? "WebGL" : "Windows", sizeBytes = report.summary.totalSize.ToString(), unityVersion = Application.unityVersion
            }, true));
        }
        [Serializable] private sealed class Summary
        {
            public string result, finishedUtc, target, sizeBytes, unityVersion;
            public string reference = "Screen_Recording_20261120_114731.mp4";
            public string scope = "Video-based launcher, settings, Water Sort presentation; 20 existing games";
            public bool originalParityVerified = false;
        }
    }
}
