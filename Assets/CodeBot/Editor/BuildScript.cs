using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Builduri din meniu sau din linia de comandă:
    ///   -executeMethod CodeBot.EditorTools.BuildScript.BuildMac
    ///   -executeMethod CodeBot.EditorTools.BuildScript.BuildWebGL
    /// Rezultatele ajung în folderul Builds/ (exclus din Git).
    /// </summary>
    public static class BuildScript
    {
        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));

        [MenuItem("CodeBot/Build macOS", priority = 20)]
        public static void BuildMacMenu() => Build(BuildTarget.StandaloneOSX, Path.Combine(Root, "macOS", "CodeBot.app"), false);

        [MenuItem("CodeBot/Build WebGL", priority = 21)]
        public static void BuildWebGLMenu() => Build(BuildTarget.WebGL, Path.Combine(Root, "WebGL"), false);

        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, Path.Combine(Root, "macOS", "CodeBot.app"), true);
        public static void BuildWebGL() => Build(BuildTarget.WebGL, Path.Combine(Root, "WebGL"), true);

        private static void Build(BuildTarget target, string path, bool exit)
        {
            CodeBotGenerator.SetBuildScenes();
            if (target == BuildTarget.StandaloneOSX)
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { SceneGen.MenuPath, SceneGen.GamePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[CodeBot] Build {target}: {s.result}, {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} erori, durată {s.totalTime}");
            if (exit) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
