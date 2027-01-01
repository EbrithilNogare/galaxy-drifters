using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Guide.Sim;
using GD.Features.Guide.View;

namespace GD.Features.Guide.Editor
{
    /// <summary>Writes the model list of the cheat sheet (Features/Guide/View/Resources/GuideModels.asset, a ModelSet): the models data/guide.json names, every module at every size and level, and every ship class (the page of your own ship). A model
    /// reaches a player only when something refers to it, so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Guide.Editor.GuideSetup.Run</c> (ProjectSetup does not call it; an editmode test
    /// fails when the asset is out of date).</summary>
    public static class GuideSetup
    {
        public const string Asset = "Assets/_Game/Features/Guide/View/Resources/" + GuideScreen.Models + ".asset";

        public static List<string> Wanted()
        {
            var data = DataSet.Load(DataBake.Files(), FeatureList.Topics());
            var ids = GuideFeature.Sheets(data).Where(s => s.Model != null).Select(s => s.Model).ToList();
            ids.AddRange(FitSetup.Wanted());
            ids.AddRange(data.Get(Ships.Topic()).Select(s => s.Id));
            return ids.Distinct().ToList();
        }

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Guide/View/Resources");
            ModelSetups.Run(Asset, Wanted());
        }
    }
}
