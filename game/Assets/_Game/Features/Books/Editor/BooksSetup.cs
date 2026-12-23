using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Books.Sim;
using UnityEditor;

namespace GD.Features.Books.Editor
{
    /// <summary>Writes the model list of the book wrecks (Features/Books/View/Resources/BooksModels.asset, a ModelSet) from data/books.json: a model reaches a player build only when something refers to it. Safe to run again:
    /// <c>node tools/unity.js run GD.Features.Books.Editor.BooksSetup.Run</c> (an editmode test fails when the asset is out of date).</summary>
    public static class BooksSetup
    {
        public const string Asset = "Assets/_Game/Features/Books/View/Resources/BooksModels.asset";

        public static List<string> Wanted() =>
            DataSet.Load(DataBake.Files(), FeatureList.Topics()).Get(BookRace.Topic()).SelectMany(r => new[] { r.WreckModel, r.ArchiveModel }).Distinct().ToList();

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Books/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
