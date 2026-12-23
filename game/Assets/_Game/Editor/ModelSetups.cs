using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using UnityEditor;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>Writes the model lists of the Mining and Combat Views (Features/*/View/Resources/*Models.asset, a <see cref="ModelSet"/>): the models they draw, found by id under
    /// Art/Models, plus parts.glb. A model reaches a player only when something refers to it, so this asset is that reference; ProjectSetup runs it, it is safe to run again, and an
    /// editmode test fails when an asset is out of date. To remove a feature, delete its setup class here and its call in ProjectSetup (docs/architecture.md).</summary>
    public static class ModelSetups
    {
        public const string ModelsFolder = "Assets/_Game/Art/Models";
        public const string Parts = "Assets/_Game/Art/Models/parts.glb";

        public static void Run(string asset, IReadOnlyList<string> ids)
        {
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(asset);
            var created = !set;
            if (created) set = ScriptableObject.CreateInstance<ModelSet>();
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Parts);
            var entries = ids.Select(id => new ModelSet.Entry { id = id, model = Load(id) }).ToArray();
            var same = !created && set.parts == parts && set.models.Length == entries.Length && set.models.Zip(entries, (a, b) => a.id == b.id && a.model == b.model).All(x => x);
            if (same) return;
            set.parts = parts;
            set.models = entries;
            if (created) AssetDatabase.CreateAsset(set, asset);
            else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"ModelSetups: {entries.Length} model(s) → {asset}");
        }

        /// <summary>The .glb of that id under Art/Models, or null.</summary>
        public static GameObject Load(string id)
        {
            foreach (var guid in AssetDatabase.FindAssets($"glob:\"{id}.glb\"", new[] { ModelsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == id && path.EndsWith(".glb", System.StringComparison.Ordinal)) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            return null;
        }

        internal static DataSet Data() => DataSet.Load(DataBake.Files(), FeatureList.Topics());
    }

    /// <summary>Mining's models: the rock of each mineral that has a look, in 2, 3 and 4 cells, the ore piece and the plain stones it breaks into.</summary>
    public static class MiningSetup
    {
        public const string Asset = "Assets/_Game/Features/Mining/View/Resources/MiningModels.asset";

        public static void Run() => ModelSetups.Run(Asset, Wanted());

        public static List<string> Wanted()
        {
            var ids = new List<string>();
            foreach (var r in ModelSetups.Data().Get(Resource.Topic()))
                if (r.Look != null) for (int cells = 2; cells <= 4; cells++) ids.Add($"ore_{r.Look}_{cells}");
            ids.AddRange(new[] { "piece_ore", "stone_a", "stone_b", "stone_c" });
            return ids.Distinct().ToList();
        }
    }

    /// <summary>The player's ships: one model for every class of data/ships.json, so the ship drawn follows the class flown (a ship boarded in the garage, the free ship after a loss). Read by App/View/GameRoot.</summary>
    public static class ShipSetup
    {
        public const string Asset = "Assets/_Game/App/View/Resources/ShipModels.asset";

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/App/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }

        public static List<string> Wanted() => ModelSetups.Data().Get(Ships.Topic()).Select(s => s.Id).ToList();
    }

    /// <summary>Combat's models: the wreck, the salvage canister and every gun (the model of each laser slot module of data/modules.json: a ship shows the guns fitted).</summary>
    public static class CombatSetup
    {
        public const string Asset = "Assets/_Game/Features/Combat/View/Resources/CombatModels.asset";

        public static void Run() => ModelSetups.Run(Asset, Wanted());

        public static List<string> Wanted()
        {
            var ids = new List<string> { "wreck_fresh", "salvage_crate" };
            foreach (var kind in ModelSetups.Data().Get(ModuleKind.Topic()))
                if (kind.Kind == SlotKind.Outer && !ids.Contains(kind.Model)) ids.Add(kind.Model);
            return ids;
        }
    }

    /// <summary>Fit's models: every module's model (data/modules.json <c>model</c>) at every size a mark gives it, rendered into the Fit screen's module pictures.</summary>
    public static class FitSetup
    {
        public const string Asset = "Assets/_Game/Features/Fit/View/Resources/FitModels.asset";

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Fit/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }

        public static List<string> Wanted()
        {
            var data = ModelSetups.Data();
            var ids = new List<string>();
            foreach (var kind in data.Get(ModuleKind.Topic()))
                foreach (var mark in data.Get(Mark.Topic()))
                {
                    var (w, h) = mark.SizeFor(kind);
                    ids.Add(kind.ModelOf(w, h, mark.Number));
                }
            return ids.Distinct().ToList();
        }
    }
}
