using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.IceField.Sim
{
    /// <summary>The ice field feature (docs/design/03-universe-zones.md → System features, built in the Narrows): a system may have a lane of ice rocks (data/icefields.json, one entry each, keyed by the system's id) that
    /// slow every ship touching them, the player's and the pilots' alike. Ice is scenery, not ore: no rock of Mining, nothing to pick up; the rocks are made from the data (<see cref="IceLane.Rocks"/>), no entity, no
    /// store, so a system without a lane (Sol) is bit for bit what it was. Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is IceFieldView.</summary>
    public static class IceFieldFeature
    {
        public static Topic[] Topics() => new Topic[] { IceLane.Topic() };

        /// <summary>The system that runs lays its own lanes out: <paramref name="system"/> is the id of the system the Sim was made for (App/Sim/FeatureList.cs).</summary>
        public static ISystem[] Systems(DataSet data, string system) => new ISystem[] { new IceSystem(data, system) };

        /// <summary>The lanes of a system, in file order.</summary>
        public static List<IceLane> LanesOf(DataSet data, string system)
        {
            var lanes = new List<IceLane>();
            foreach (var l in data.Get(IceLane.Topic())) if (l.System == system) lanes.Add(l);
            return lanes;
        }

        /// <summary>The ice system of a Sim, or null when the Sim has none of this feature.</summary>
        public static IceSystem Of(Simulation sim)
        {
            foreach (var s in sim.Systems) if (s is IceSystem i) return i;
            return null;
        }
    }
}
