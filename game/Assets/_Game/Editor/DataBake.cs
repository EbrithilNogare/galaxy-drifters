using System.Collections.Generic;
using System.IO;
using GD.App.Sim;
using GD.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The data bake (docs/architecture.md → Data): data/*.json (outside game/) → one bundle in
    /// Generated/Resources/gd-data.json (git-ignored), which the player loads. Runs when the editor loads, before Play and before
    /// every build; writes only when the text changed. Problems in the data are errors in the log, and stop a build.</summary>
    [InitializeOnLoad]
    public sealed class DataBake : IPreprocessBuildWithReport
    {
        public const string Output = "Assets/_Game/Generated/Resources/gd-data.json";

        static DataBake()
        {
            EditorApplication.delayCall += () => Run();
            EditorApplication.playModeStateChanged += change => { if (change == PlayModeStateChange.ExitingEditMode) Run(); };
        }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var problems = Run();
            if (problems.Count > 0) throw new BuildFailedException($"data/ has {problems.Count} problem(s); see the log");
        }

        /// <summary>The topic files of data/, by name (an empty map while there is no data/ yet).</summary>
        public static Dictionary<string, string> Files()
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data"));
            var files = new Dictionary<string, string>();
            if (Directory.Exists(dir))
                foreach (var file in Directory.GetFiles(dir, "*.json"))
                    files[Path.GetFileNameWithoutExtension(file)] = File.ReadAllText(file);
            return files;
        }

        /// <summary>Bakes; returns the data's problems (logged as errors).</summary>
        public static List<string> Run()
        {
            var files = Files();
            var problems = DataSet.Check(files, FeatureList.Topics());
            foreach (var p in problems) Debug.LogError("DataBake: " + p);
            var text = Bundle.Write(files);
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", Output));
            if (File.Exists(path) && File.ReadAllText(path) == text) return problems;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"DataBake: {files.Count} topic(s) → {Output}");
            return problems;
        }
    }
}
