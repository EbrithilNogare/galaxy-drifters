using GD.App.Sim;
using GD.Data;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>The game data in the player: Resources/gd-data.json, which the Editor bake (Editor/DataBake.cs) writes from data/
    /// into Generated/ before Play and before every build, loaded and checked by GD.Data (one parse path).</summary>
    public static class GameData
    {
        public const string Resource = "gd-data";

        /// <summary>Loads and checks the data, and logs one line that tools/play.js looks for:
        /// "data_ok topics=N probe=ok …" (the probe: records load under IL2CPP, <see cref="DataProbe"/>).</summary>
        public static DataSet Load()
        {
            var baked = Resources.Load<TextAsset>(Resource);
            if (!baked) throw new DataException(new[] { $"Resources/{Resource}.json is missing: the Editor bake (Editor/DataBake.cs) did not run" });
            var files = Bundle.Read(baked.text);
            var data = DataSet.Load(files, global::GD.App.Sim.FeatureList.Topics()); // the Sim's list (this namespace has the View's)
            Debug.Log($"data_ok topics={files.Count} bytes={baked.text.Length} probe={DataProbe.Run()}");
            return data;
        }
    }
}
