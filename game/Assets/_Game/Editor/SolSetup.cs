using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Data;
using GD.Features.Sol.Sim;
using GD.Features.Sol.View;
using UnityEditor;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>Writes Sol's model list (Features/Sol/View/Resources/SolModels.asset) from data/systems.json: the station, the planets and sun and the
    /// pilots' ships, each by the id the data gives, plus parts.glb. Run by ProjectSetup; safe to run again (it writes only what changed).
    /// To remove the Sol feature, delete this file, its call in ProjectSetup and the Sol references of GD.EditorTools.asmdef (docs/architecture.md).</summary>
    public static class SolSetup
    {
        public const string Asset = "Assets/_Game/Features/Sol/View/Resources/SolModels.asset";
        public const string ModelsFolder = "Assets/_Game/Art/Models";
        public const string Parts = "Assets/_Game/Art/Models/parts.glb";

        public static void Run()
        {
            var wanted = Wanted();
            var asset = AssetDatabase.LoadAssetAtPath<SolModels>(Asset);
            var created = !asset;
            if (created) asset = ScriptableObject.CreateInstance<SolModels>();
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Parts);
            var entries = wanted.Select(id => new SolModels.Entry { id = id, model = Load(id) }).ToArray();
            var same = !created && asset.parts == parts && asset.models.Length == entries.Length
                && asset.models.Zip(entries, (a, b) => a.id == b.id && a.model == b.model).All(x => x);
            if (same) return;
            asset.parts = parts;
            asset.models = entries;
            if (created) AssetDatabase.CreateAsset(asset, Asset);
            else EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"SolSetup: {entries.Length} model(s) → {Asset}");
        }

        /// <summary>The model ids Sol draws, in data order, each once.</summary>
        public static List<string> Wanted()
        {
            var data = DataSet.Load(DataBake.Files(), FeatureList.Topics());
            var ids = new List<string>();
            foreach (var sol in data.Get(StarSystem.Topic()))   // every system of data/systems.json
            {
                ids.AddRange(sol.Stations.Select(s => s.Model));
                ids.AddRange(sol.Landmarks.Select(l => l.Model));
                ids.AddRange(sol.Backdrop.Where(b => b.Model != null).Select(b => b.Model));   // the sun is drawn by a shader, not a model
                ids.AddRange(sol.AllCast().Select(c => Crew.ModelOf(data, c.Class, c.Kind)));   // each ship of the cast as its crew model (data/crews.json), else its class
            }
            ids.AddRange(data.Get(Crew.Topic()).Select(c => c.Model));   // every ship look data/crews.json knows (the leader has no den yet, but flies its model the day it has one)
            return ids.Distinct().ToList();
        }

        /// <summary>The .glb of that id under Art/Models (Stations/station_disc.glb), or null.</summary>
        public static GameObject Load(string id)
        {
            foreach (var guid in AssetDatabase.FindAssets($"glob:\"{id}.glb\"", new[] { ModelsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == id && path.EndsWith(".glb", System.StringComparison.Ordinal)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }
    }
}
