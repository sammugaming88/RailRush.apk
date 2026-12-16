using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RailRush.EditorTools
{
    /// <summary>Menu-driven Android build: one APK for testing, one AAB for Play.</summary>
    public static class BuildAndroid
    {
        const string OutputFolder = "Builds";

        [MenuItem("RailRush/2. Build Android APK (ARM64)", priority = 2)]
        public static void BuildApk()
        {
            Build(false);
        }

        [MenuItem("RailRush/3. Build Android AAB for Play Store", priority = 3)]
        public static void BuildAab()
        {
            Build(true);
        }

        static void Build(bool appBundle)
        {
            if (!File.Exists(RailRushSetup.ScenePath))
            {
                Debug.Log("[RailRush] Scene missing - running setup first.");
                RailRushSetup.SetupAll();
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            Directory.CreateDirectory(OutputFolder);

            string fileName = appBundle ? "RailRush.aab" : "RailRush.apk";
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { RailRushSetup.ScenePath },
                locationPathName = Path.Combine(OutputFolder, fileName),
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            if (appBundle)
            {
                EditorUserBuildSettings.buildAppBundle = true;
            }
            else
            {
                EditorUserBuildSettings.buildAppBundle = false;
            }

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log(string.Format("[RailRush] Build succeeded: {0} ({1:0.0} MB) in {2:0} s",
                    summary.outputPath, summary.totalSize / (1024f * 1024f), summary.totalTime.TotalSeconds));

                if (!appBundle && !PlayerSettings.Android.useCustomKeystore)
                {
                    Debug.LogWarning("[RailRush] This APK is signed with the debug key - fine for testing on your phone, not for Play. Create a keystore and enable 'Custom Keystore' in Player Settings > Publishing Settings before uploading.");
                }
            }
            else
            {
                Debug.LogError("[RailRush] Build failed: " + summary.result + " (" + summary.totalErrors + " errors). See the Console for the first error.");
            }
        }
    }
}
