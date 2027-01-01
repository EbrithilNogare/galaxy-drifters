using System.Collections.Generic;
using System.Linq;
using GD.Core.View;
using GD.EditorTools;
using UnityEditor;
using UnityEngine;

namespace GD.Features.Lab.Editor
{
    /// <summary>Writes the model list of the Lab's View (Features/Lab/View/Resources/LabModels.asset, a ModelSet): the room of the Lab screen, lab.glb (art/specs/lab.md), the fuel cell of the crafter's shelf, and as its library lab_parts.glb, the gas stacks and
    /// liquids of levels 1-10 (the ships' library parts.glb does not hold them). A model reaches a player only when something refers to it, so this asset is that reference. Safe to run again:
    /// <c>node tools/unity.js run GD.Features.Lab.Editor.LabSetup.Run</c> (ProjectSetup does not call it: it knows no feature it does not list; an editmode test fails when the asset is out of date).</summary>
    public static class LabSetup
    {
        public const string Asset = "Assets/_Game/Features/Lab/View/Resources/LabModels.asset";
        public const string Parts = "Assets/_Game/Art/Models/Lab/lab_parts.glb";

        public static List<string> Wanted() => new List<string> { "lab", "fuel_cell" };

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Lab/View/Resources");
            var set = AssetDatabase.LoadAssetAtPath<ModelSet>(Asset);
            var created = !set;
            if (created) set = ScriptableObject.CreateInstance<ModelSet>();
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Parts);
            var entries = Wanted().Select(id => new ModelSet.Entry { id = id, model = ModelSetups.Load(id) }).ToArray();
            var same = !created && set.parts == parts && set.models.Length == entries.Length && set.models.Zip(entries, (a, b) => a.id == b.id && a.model == b.model).All(x => x);
            if (same) return;
            set.parts = parts;
            set.models = entries;
            if (created) AssetDatabase.CreateAsset(set, Asset);
            else EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"LabSetup: {entries.Length} model(s), parts {Parts} → {Asset}");
        }
    }
}
