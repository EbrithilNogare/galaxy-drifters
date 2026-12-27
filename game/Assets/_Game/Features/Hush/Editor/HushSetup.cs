using System.Collections.Generic;
using GD.App.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Hush.Sim;
using UnityEditor;

namespace GD.Features.Hush.Editor
{
    /// <summary>Writes the model list of the Hush's View (Features/Hush/View/Resources/HushModels.asset, a ModelSet) from data/hush.json: the star and every ship. A model reaches a player only when something refers to it, so this asset is that reference.
    /// Safe to run again: <c>node tools/unity.js run GD.Features.Hush.Editor.HushSetup.Run</c> (an editmode test fails when the asset is out of date).</summary>
    public static class HushSetup
    {
        public const string Asset = "Assets/_Game/Features/Hush/View/Resources/HushModels.asset";

        public static List<string> Wanted()
        {
            var ids = new List<string>();
            foreach (var p in DataSet.Load(DataBake.Files(), FeatureList.Topics()).Get(HushPlan.Topic()))
            {
                if (!ids.Contains(p.Model)) ids.Add(p.Model);
                foreach (var m in p.Members) if (!ids.Contains(m.Model)) ids.Add(m.Model);
            }
            return ids;
        }

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Hush/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
