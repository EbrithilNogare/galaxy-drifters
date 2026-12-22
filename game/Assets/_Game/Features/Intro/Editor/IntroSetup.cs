using System;
using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;
using GD.EditorTools;
using GD.Features.Intro.Sim;
using UnityEditor;

namespace GD.Features.Intro.Editor
{
    /// <summary>Writes the model list of the intro film (Features/Intro/View/Resources/IntroModels.asset, a ModelSet): every model data/intro.json names that is not a ship of a class (those are in App's ShipModels), and the guns.
    /// A model reaches a player only when something refers to it, so this asset is that reference. Safe to run again: <c>node tools/unity.js run GD.Features.Intro.Editor.IntroSetup.Run</c> after a model of the film changed
    /// (ProjectSetup does not call it: it knows no feature it does not list; an editmode test fails when the asset is out of date).</summary>
    public static class IntroSetup
    {
        public const string Asset = "Assets/_Game/Features/Intro/View/Resources/IntroModels.asset";

        public static List<string> Wanted()
        {
            var data = DataSet.Load(DataBake.Files(), FeatureList.Topics());
            var ships = data.Get(Ships.Topic()).Select(s => s.Id).ToList();
            var ids = new List<string>();
            foreach (var shot in data.Get(FilmShot.Topic()))
                foreach (var thing in shot.Things)
                {
                    if (!thing.Model.StartsWith(IntroFeature.PropPrefix, StringComparison.Ordinal) && !ships.Contains(thing.Model)) ids.Add(thing.Model);
                    if (thing.Gun != null) ids.Add(thing.Gun);
                }
            return ids.Distinct().ToList();
        }

        public static void Run()
        {
            System.IO.Directory.CreateDirectory("Assets/_Game/Features/Intro/View/Resources");
            ModelSetups.Run(Asset, Wanted());
            AssetDatabase.Refresh();
        }
    }
}
