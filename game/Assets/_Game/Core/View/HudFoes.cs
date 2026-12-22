using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>The enemies and the stations of each star system (the feature that casts the systems tells the GUI once): the Map's card says who and what is there.</summary>
    public sealed partial class HudSlots
    {
        readonly Dictionary<string, string[]> foes = new Dictionary<string, string[]>();

        /// <summary>The enemies that live in a system, one foe id (data/foes.json) for each ship.</summary>
        public void Foes(string system, string[] foeIds) => foes[system] = foeIds;

        readonly Dictionary<string, string[]> stations = new Dictionary<string, string[]>();

        /// <summary>The names of the stations of a system (the feature that builds the systems tells the GUI once, for each it can build).</summary>
        public void Stations(string system, string[] names) => stations[system] = names;

        /// <summary>The names of the stations of a system; null: the game does not know this system yet (nor its foes).</summary>
        public string[] StationsOf(string system) => stations.TryGetValue(system, out var names) ? names : null;

        /// <summary>The name of a foe id (the feature that fights puts it here); null = no feature says.</summary>
        public Func<string, string> FoeName { get; set; }

        /// <summary>The foe ids of a system, one for each ship; empty when it has none or the game does not say.</summary>
        public string[] FoesOf(string system) => foes.TryGetValue(system, out var ids) ? ids : Array.Empty<string>();
    }
}
