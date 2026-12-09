using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>Build entry points for GameCI (buildMethod) and tools/unity.js. Arguments GameCI passes:
    /// -customBuildPath, -buildVersion, -androidVersionCode; ours: -dev.
    /// Settings changed for one build are put back afterwards, so a build never changes tracked files.</summary>
    public static class Build
    {
        /// <summary>Compression (gzip + fallback) is a project setting, set by ProjectSetup.</summary>
        public static void Web() => Player(BuildTarget.WebGL, Arg("-customBuildPath") ?? "../out/build/web");

        public static void Android()
        {
            var code = PlayerSettings.Android.bundleVersionCode;
            if (int.TryParse(Arg("-androidVersionCode"), out var n)) PlayerSettings.Android.bundleVersionCode = n;
            EditorUserBuildSettings.buildAppBundle = false;
            try { Player(BuildTarget.Android, Arg("-customBuildPath") ?? "../out/build/android/galaxy-drifters.apk"); }
            finally { PlayerSettings.Android.bundleVersionCode = code; }
        }

        public static void IOS() => Player(BuildTarget.iOS, Arg("-customBuildPath") ?? "../out/build/ios");

        static void Player(BuildTarget target, string path)
        {
            var version = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = Arg("-buildVersion") ?? version;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    target = target,
                    locationPathName = path,
                    options = Has("-dev") ? BuildOptions.Development : BuildOptions.None,
                });
                var s = report.summary;
                Debug.Log($"Build {target}: {s.result}, {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors → {path}");
                if (s.result != BuildResult.Succeeded) throw new BuildFailedException($"{target} build {s.result}");
            }
            finally
            {
                PlayerSettings.bundleVersion = version;
                ForgetRuntimeSettings();
            }
        }

        /// <summary>URP lists its runtime settings in the global settings asset during a build, and a fresh import
        /// empties the list again; keep it empty, so a build never leaves a changed file behind.</summary>
        static void ForgetRuntimeSettings()
        {
            const string path = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
            AssetDatabase.SaveAssets();
            var text = File.ReadAllText(path);
            var empty = Regex.Replace(text, @"(\n    m_RuntimeSettings:\n      m_List:)\n(      - rid: \d+\n)+", "$1 []\n");
            if (empty == text) return;
            File.WriteAllText(path, empty);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : null;
        }

        static bool Has(string name) => Environment.GetCommandLineArgs().Contains(name);
    }
}
