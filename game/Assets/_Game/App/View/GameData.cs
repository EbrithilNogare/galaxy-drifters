using System.Collections.Generic;
using GD.Core.View;
using GD.Data;
using UnityEngine;

namespace GD.App.View
{
    /// <summary>The game data in the player: Resources/gd-data.json, which the Editor bake (Editor/DataBake.cs) writes from data/
    /// into Generated/ before Play and before every build, loaded and checked by GD.Data (one parse path).</summary>
    public static class GameData
    {
        public const string Resource = DataOverlay.Resource;

        /// <summary>Loads and checks the data, and logs one line that tools/play.js looks for:
        /// "data_ok topics=N bytes=N" (the loader reads topics by hand-written functions, no reflection, so IL2CPP needs nothing kept).</summary>
        public static DataSet Load() => Load(out _, true);

        /// <param name="bundleText">The baked text itself (the TestBridge hashes it for replays).</param>
        /// <param name="log">False when the game has already logged its "data_ok" line.</param>
        public static DataSet Load(out string bundleText, bool log)
        {
            var baked = Resources.Load<TextAsset>(Resource);
            if (!baked) throw new DataException(new[] { $"Resources/{Resource}.json is missing: the Editor bake (Editor/DataBake.cs) did not run" });
            bundleText = baked.text;
            IReadOnlyDictionary<string, string> files = Bundle.Read(bundleText);
            var over = DataOverlay.Overlay?.Invoke(files);   // a plugin may hand over other numbers of the same topics (RemoteConfig); they are checked below like the bake
            if (over != null && !ReferenceEquals(over, files)) { files = over; bundleText = Bundle.Write(files); }
            var data = DataSet.Load(files, global::GD.App.Sim.FeatureList.Topics()); // the Sim's list (this namespace has the View's)
            if (log) Debug.Log($"data_ok topics={files.Count} bytes={bundleText.Length}");
            return data;
        }
    }
}
