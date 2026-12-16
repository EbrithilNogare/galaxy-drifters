using System.Collections.Generic;
using GD.EditorTools;
using UnityEditor;

namespace GD.Features.Rim.Editor
{
    /// <summary>Writes the model list of the Rim's View (Features/Rim/View/Resources/RimModels.asset, a ModelSet): the stones of the falling rocks and the drifting field. A model reaches a player only when something refers to it,
    /// so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Rim.Editor.RimSetup.Run</c> (ProjectSetup does not call it: it knows no feature it does not list; an editmode test fails when the asset is out of date).</summary>
    public static class RimSetup
    {
        public const string Asset = "Assets/_Game/Features/Rim/View/Resources/RimModels.asset";

        public static List<string> Wanted() => new List<string> { "stone_a", "stone_b", "stone_c" };

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Rim/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
