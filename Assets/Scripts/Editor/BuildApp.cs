#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ClaudeCode3D.Editor
{
    public static class BuildApp
    {
        public static void BuildMacOS()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = "Build/ClaudeCode3D.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[Build] Success! Size: {report.summary.totalSize / 1024 / 1024} MB");
            else
                Debug.LogError($"[Build] Failed: {report.summary.result}");
        }
    }
}
#endif
