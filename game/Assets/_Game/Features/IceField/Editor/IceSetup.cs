using System.Collections.Generic;
using GD.EditorTools;
using UnityEditor;

namespace GD.Features.IceField.Editor
{
    /// <summary>Writes the model list of the ice field's View (Features/IceField/View/Resources/IceModels.asset, a ModelSet): the three plain stones the ring's rocks are drawn as. A model reaches a player only when
    /// something refers to it, so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.IceField.Editor.IceSetup.Run</c> (ProjectSetup does not call it: it knows no feature it does
    /// not list; an editmode test fails when the asset is out of date).</summary>
    public static class IceSetup
    {
        public const string Asset = "Assets/_Game/Features/IceField/View/Resources/IceModels.asset";

        public static List<string> Wanted() => new List<string> { "stone_a", "stone_b", "stone_c" };

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/IceField/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
