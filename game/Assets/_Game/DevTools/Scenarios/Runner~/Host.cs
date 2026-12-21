using System;
using System.Collections.Generic;
using System.IO;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Data;

namespace GD.DevTools.Scenarios.Runner
{
    /// <summary>What a scenario runs on outside Unity: the data of data/ (the same files the Editor bakes), the hash of their bundle and a new
    /// game of every feature. The one place that reads data/ for the Sim runner and for the tests of the repo's scenario files (file IO is
    /// not allowed in the engine-free folders, so it lives here, in Runner~).</summary>
    public sealed class Host
    {
        public DataSet Data { get; }
        public string DataHash { get; }
        /// <summary>The raw text of every data/ topic by name (the bot reads the shop windows from it).</summary>
        public IReadOnlyDictionary<string, string> Files { get; }

        Host(DataSet data, string dataHash, IReadOnlyDictionary<string, string> files) { Data = data; DataHash = dataHash; Files = files; }

        /// <param name="root">The repo root (the folder with data/).</param>
        public static Host Load(string root)
        {
            var files = new Dictionary<string, string>();
            var dir = Path.Combine(root, "data");
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, "*.json")) files[Path.GetFileNameWithoutExtension(f)] = File.ReadAllText(f);
            return new Host(DataSet.Load(files, FeatureList.Topics()), GD.DevTools.Scenarios.DataHash.Of(Bundle.Write(files)), files);
        }

        public Simulation NewGame(ulong seed) => NewGame(seed, null);

        /// <summary>A new game of that seed in that system (null: the start kit's).</summary>
        public Simulation NewGame(ulong seed, string system) => system == null ? GD.App.Sim.NewGame.Create(seed, Data, out _) : GD.App.Sim.NewGame.In(system, seed, Data, out _);

        /// <summary>The scenario started on a new game (it refuses data other than its own <c>start.dataHash</c>).</summary>
        public ScenarioRun Start(Scenario scenario) => ScenarioRun.Start(scenario, (Func<ulong, string, Simulation>)NewGame, DataHash);
    }
}
