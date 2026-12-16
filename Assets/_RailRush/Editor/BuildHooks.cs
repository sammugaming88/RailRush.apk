using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RailRush.EditorTools
{
    /// <summary>
    /// Runs before every build, including Unity Cloud Build where nobody can press
    /// a menu item. It makes sure the bootstrap scene is present and registered, and
    /// that the Android player settings (IL2CPP, ARM64, landscape, GLES3) are applied
    /// even if ProjectSettings.asset was never written by a local setup run.
    /// </summary>
    public class BuildHooks : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            RailRushSetup.EnsureScene();

            if (report.summary.platform == BuildTarget.Android)
            {
                RailRushSetup.ApplyAndroidPlayerSettings();
            }

            Debug.Log("[RailRush] Build preprocessor ran for " + report.summary.platform + ".");
        }
    }

    /// <summary>
    /// Optional entry point for the Cloud Build "custom build method" field:
    /// RailRush.EditorTools.CloudBuildEntry.BuildAndroidApk
    /// Only needed if your build target does not use the scene list from
    /// ProjectSettings/EditorBuildSettings.asset.
    /// </summary>
    public static class CloudBuildEntry
    {
        public static void BuildAndroidApk()
        {
            RailRushSetup.EnsureScene();
            RailRushSetup.ApplyAndroidPlayerSettings();

            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { RailRushSetup.ScenePath },
                locationPathName = "Builds/RailRush.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception("RailRush Android build failed: " + report.summary.result);
            }

            Debug.Log("[RailRush] Cloud Build APK written to Builds/RailRush.apk");
        }
    }
}
