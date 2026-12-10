using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.App.Sim
{
    /// <summary>Proves at every start that the IL2CPP player can load a topic of records, with records inside them, from an
    /// assembly other than GD.Data: Newtonsoft builds them by reflection, stripping is High, and Editor/DataLinks keeps the
    /// records of <see cref="FeatureList.Topics"/> and of this probe. Feature topics live in their own Sim assemblies, so this
    /// is their case. Throws when a record comes back wrong. Delete it when the first real topic loads at start (task m1-fly):
    /// that load proves the same.</summary>
    public static class DataProbe
    {
        public sealed record Probe(string Id, float Speed, string[] Tags, Tip[] Tips) : IEntry;
        public sealed record Tip(string Name, int Count);

        const string Json = "[{\"id\":\"a\",\"speed\":1.5,\"tags\":[\"x\",\"y\"],\"tips\":[{\"name\":\"t\",\"count\":3}]},{\"id\":\"b\",\"speed\":2,\"tags\":[],\"tips\":[]}]";

        public static Topic<Probe> Topic() => new Topic<Probe>("probe");

        /// <summary>"ok" and the entries read.</summary>
        public static string Run()
        {
            var probes = Topic();
            var list = DataSet.Load(new Dictionary<string, string> { ["probe"] = Json }, new Topic[] { probes }).Get(probes);
            if (list.Count != 2 || list[0].Id != "a" || list[0].Speed != 1.5f || list[0].Tags.Length != 2 || list[0].Tags[1] != "y"
                || list[0].Tips.Length != 1 || list[0].Tips[0] != new Tip("t", 3) || list[1].Speed != 2f)
                throw new InvalidOperationException($"data probe: records came back wrong ({list.Count} entries)");
            return $"ok entries={list.Count}";
        }
    }
}
