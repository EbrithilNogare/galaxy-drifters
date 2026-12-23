using System.Collections.Generic;
using GD.App.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Lairs.Sim;
using UnityEditor;

namespace GD.Features.Lairs.Editor
{
    /// <summary>Writes the model list of the lairs' View (Features/Lairs/View/Resources/LairModels.asset, a ModelSet) from data/lairs.json: every ship's model and the mine. A model reaches a player only when something refers to it, so this asset is
    /// that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Lairs.Editor.LairsSetup.Run</c> (an editmode test fails when the asset is out of date).</summary>
    public static class LairsSetup
    {
        public const string Asset = "Assets/_Game/Features/Lairs/View/Resources/LairModels.asset";

        public static List<string> Wanted()
        {
            var ids = new List<string>();
            void Add(string id) { if (id != null && !ids.Contains(id)) ids.Add(id); }
            foreach (var l in DataSet.Load(DataBake.Files(), FeatureList.Topics()).Get(LairPlan.Topic()))
            {
                Add(l.Boss.Model); Add(l.Escort?.Model); Add(l.Drones?.Ship.Model); Add(l.Spires?.Ship.Model);
                if (l.Mines != null) Add(View.LairMines.Model);
            }
            return ids;
        }

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Lairs/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
