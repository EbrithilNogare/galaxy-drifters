using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GD.Core.Sim;
using GD.Data;
using GD.DebugMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The model viewer's two assets, written from the Models folder: node tools/unity.js run GD.EditorTools.DebugMenuSetup.Run
    /// (ProjectSetup runs it). Safe to run again; a new or removed .glb changes the catalog, and the editmode test says so until it is run.
    /// To remove the Debug menu: delete DebugMenu/, this file, its test and the one call in ProjectSetup.</summary>
    public static class DebugMenuSetup
    {
        public const string ViewerScene = "Assets/_Game/DebugMenu/ModelViewer.unity";
        public const string CatalogPath = "Assets/_Game/DebugMenu/ModelCatalog.asset";
        public const string ModelsRoot = "Assets/_Game/Art/Models";
        const string PartsModel = ModelsRoot + "/parts.glb";
        /// <summary>The end of a model's own library's file name: "lab.glb" fills from "lab_parts.glb" beside it.</summary>
        public const string PartsSuffix = "_parts.glb";
        const string DesignData = "../design/gdd-data.js"; // read from the game folder: art.scale stays there (project data)
        static readonly string[] GroupOrder = { "Ships", "Rocks", "Space", "Stations", "Aliens", "Hush", "Loot", "Gear" };

        public static void Run()
        {
            MaterialSetup.Run();   // the Materials page's .mat files and catalog, before the scene that points at the catalog
            WriteCatalog();
            BuildScene();
            Debug.Log($"DebugMenuSetup: done, {AssetDatabase.LoadAssetAtPath<ModelCatalog>(CatalogPath).entries.Length} models");
        }

        /// <summary>Every .glb in a folder under Models, in list order. Libraries are not models to look at: parts.glb (shared meshes, in the Models folder itself) and any "&lt;id&gt;_parts.glb", which is the library of the
        /// model "&lt;id&gt;.glb" beside it (the Lab room's lab_parts.glb): that model's entry names it, the others fill from parts.glb.</summary>
        public static ModelCatalog.Entry[] Scan()
        {
            var shipNames = ReadShipNames();
            return AssetDatabase.FindAssets("glob:\"*.glb\"", new[] { ModelsRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') != ModelsRoot && !p.EndsWith(PartsSuffix, StringComparison.Ordinal))
                .Select(p =>
                {
                    var rel = p.Substring(ModelsRoot.Length + 1);
                    var group = rel.Substring(0, rel.IndexOf('/'));
                    var id = Path.GetFileNameWithoutExtension(rel);
                    return new ModelCatalog.Entry
                    {
                        group = group, path = rel, model = AssetDatabase.LoadAssetAtPath<GameObject>(p),
                        parts = AssetDatabase.LoadAssetAtPath<GameObject>(p.Substring(0, p.Length - ".glb".Length) + PartsSuffix),
                        name = group == "Ships" && shipNames.TryGetValue(id, out var n) ? n : Readable(id),
                    };
                })
                .OrderBy(e => Rank(e.group))
                .ThenBy(e => e.group, StringComparer.Ordinal).ThenBy(e => e.name, StringComparer.Ordinal)
                .ToArray();
        }

        static int Rank(string group)
        {
            var i = Array.IndexOf(GroupOrder, group);
            return i >= 0 ? i : GroupOrder.Length; // a new folder goes last
        }

        public static void WriteCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ModelCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<ModelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.entries = Scan();
            catalog.metersPerUnit = ReadCellMeters() ?? catalog.metersPerUnit;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        /// <summary>ModelViewer.unity holds one object: the viewer, with the two catalogs and parts.glb. The scene is added to the build list when it is not there.</summary>
        static void BuildScene()
        {
            var (scene, viewer) = ProjectSetup.OneObjectScene<ModelViewer>(ViewerScene, "ModelViewer");
            var so = new SerializedObject(viewer);
            so.FindProperty("catalog").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ModelCatalog>(CatalogPath);
            so.FindProperty("materials").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MaterialCatalog>(MaterialSetup.CatalogPath);
            so.FindProperty("parts").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(PartsModel);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ViewerScene);
            var scenes = EditorBuildSettings.scenes;
            if (!scenes.Any(s => s.path == ViewerScene)) // the build list is ProjectSetup's (Boot first); this only adds its own scene
                EditorBuildSettings.scenes = scenes.Append(new EditorBuildSettingsScene(ViewerScene, true)).ToArray();
        }

        /// <summary>"ore_nodule_2" → "Ore Nodule 2".</summary>
        public static string Readable(string id) =>
            string.Join(" ", id.Split('_').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w.Substring(1)));

        /// <summary>Metres in one grid cell (art.scale.cell in the design data); null when the file is not there.</summary>
        public static float? ReadCellMeters()
        {
            var file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", DesignData));
            if (!File.Exists(file)) return null;
            var m = Regex.Match(File.ReadAllText(file), "scale:\\s*\\{\\s*cell:\\s*([0-9.]+)");
            return m.Success ? float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : null;
        }

        /// <summary>Ship names from data/ships.json, read by the game's own topic (id "maxf" → "Max Fighter").</summary>
        static Dictionary<string, string> ReadShipNames()
        {
            var names = new Dictionary<string, string>();
            var files = DataBake.Files();
            var only = new Dictionary<string, string> { [Ships.Name] = files[Ships.Name] };
            foreach (var s in DataSet.Load(only, new Topic[] { Ships.Topic() }).Get(Ships.Topic())) names[s.Id] = s.Name;
            return names;
        }
    }
}
