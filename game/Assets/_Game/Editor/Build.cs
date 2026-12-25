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
    /// -customBuildPath, -buildVersion, -androidVersionCode, -androidKeystore… (the key that signs the APK); ours: -buildCommit (with -buildVersion, both go to the game: BuildInfo), -nrKey (the New Relic browser key, which also goes to BuildInfo; GitHub's build passes it here because unity-builder
    /// hands only its own fixed list of environment variables to Unity; the variable NEW_RELIC_PUBLIC_KEY is the fallback for builds on a computer), -dev (a development build with DevTools: the GD_DEV define).
    /// The data bake runs first.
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
            var keystore = Arg("-androidKeystoreName");
            var signed = !string.IsNullOrEmpty(keystore) && !string.IsNullOrEmpty(Arg("-androidKeystorePass"));
            if (signed)
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore; PlayerSettings.Android.keystorePass = Arg("-androidKeystorePass");
                PlayerSettings.Android.keyaliasName = Arg("-androidKeyaliasName"); PlayerSettings.Android.keyaliasPass = Arg("-androidKeyaliasPass");
            }
            else Debug.LogWarning("Build: no signing key, so this APK gets a key of this computer and cannot update an installed game");
            try { Player(BuildTarget.Android, Arg("-customBuildPath") ?? "../out/build/android/galaxy-drifters.apk"); }
            finally
            {
                PlayerSettings.Android.bundleVersionCode = code;
                if (signed)
                {
                    PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
                    PlayerSettings.Android.keystoreName = PlayerSettings.Android.keyaliasName = "";
                    PlayerSettings.Android.useCustomKeystore = false;
                }
            }
        }

        public static void IOS() => Player(BuildTarget.iOS, Arg("-customBuildPath") ?? "../out/build/ios");

        static void Player(BuildTarget target, string path)
        {
            var version = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = Arg("-buildVersion") ?? version;
            // WebGL code optimization lives in the editor user settings (Library, not tracked), so it is set for every build:
            // dev = build time, release = download size (DiskSize; the LTO variant builds twice as long and is bigger: docs/operations.md).
            // Its API is in the WebGL module, which only compiles while WebGL is the active build target (tools/unity.js passes -buildTarget WebGL).
#if UNITY_WEBGL
            if (target == BuildTarget.WebGL)
                UnityEditor.WebGL.UserBuildSettings.codeOptimization = Has("-dev") ? UnityEditor.WebGL.WasmCodeOptimization.BuildTimes : UnityEditor.WebGL.WasmCodeOptimization.DiskSize;
#else
            if (target == BuildTarget.WebGL) throw new BuildFailedException("Build the web player with -buildTarget WebGL (node tools/unity.js build-web-dev or build-web)");
#endif
            try
            {
                WriteBuildInfo(Arg("-buildVersion"), Arg("-buildCommit"), Arg("-nrKey") ?? Environment.GetEnvironmentVariable("NEW_RELIC_PUBLIC_KEY"));
                if (DataBake.Run().Count > 0) throw new BuildFailedException("data/ has problems; see the log");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    target = target,
                    locationPathName = path,
                    options = Has("-dev") ? BuildOptions.Development : BuildOptions.None,
                    // DevTools (the TestBridge) compile only with GD_DEV: dev builds. Given per build, so no project setting changes.
                    extraScriptingDefines = Has("-dev") ? new[] { "GD_DEV" } : null,
                });
                var s = report.summary;
                Debug.Log($"Build {target}: {s.result}, {s.totalSize / 1048576f:0.0} MB, {s.totalTime.TotalSeconds:0} s, {s.totalErrors} errors → {path}");
                if (s.result != BuildResult.Succeeded) throw new BuildFailedException($"{target} build {s.result}");
            }
            finally
            {
                PlayerSettings.bundleVersion = version;
                AssetDatabase.DeleteAsset(BuildInfoPath);
                ForgetRuntimeSettings();
            }
        }

        const string BuildInfoPath = "Assets/_Game/Core/View/Resources/BuildInfo.txt";

        /// <summary>The game reads its version, commit and New Relic browser key (public by design, docs/security.md) from this file
        /// (GD.Core.View.BuildInfo); Player() deletes it after the build. A key that is empty or not a browser key (NRJS-…, NRBR-… or …NRJB) is left out
        /// (the game then sends no logs); its value is never printed.</summary>
        static void WriteBuildInfo(string version, string commit, string key)
        {
            if (version == null || commit == null) return;
            key = key?.Trim() ?? "";
            var valid = Regex.IsMatch(key, "^(NRJS-[A-Za-z0-9]+|NRBR-[A-Za-z0-9]+|[A-Za-z0-9]{16,64}NRJB)$"); // only a browser key (NRJS-…, NRBR-… or …NRJB): anything else (a licence key ends in NRAL and is secret) never goes into a public build
            if (key.Length > 0 && !valid) Debug.LogWarning($"NEW_RELIC_PUBLIC_KEY is not a browser key (NRJS-…, NRBR-… or …NRJB): it is left out of the build and this build sends no logs. Its shape: {key.Length} characters, {(Regex.IsMatch(key, "^[A-Za-z0-9-]+$") ? "letters, digits and dashes only" : "other characters too (spaces? quotes?)")}, ends in {(key.Length > 8 && Regex.IsMatch(key.Substring(key.Length - 4), "^[A-Z]{4}$") ? key.Substring(key.Length - 4) : "no type marker")}."); // the last 4 capitals are New Relic's key type (NRAL, NRJB), not key material
            File.WriteAllText(BuildInfoPath, valid ? $"{version} {commit} {key}" : $"{version} {commit}");
            AssetDatabase.ImportAsset(BuildInfoPath, ImportAssetOptions.ForceUpdate);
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
            return i >= 0 && i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal) ? args[i + 1] : null;
        }

        static bool Has(string name) => Environment.GetCommandLineArgs().Contains(name);
    }
}
