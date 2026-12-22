using System;
using System.Collections.Generic;

namespace GD.Core.View
{
    /// <summary>The enemies of each star system (the feature that casts the systems tells the GUI once): the Map's plate says how dangerous a system is.</summary>
    public sealed partial class HudSlots
    {
        readonly Dictionary<string, string[]> foes = new Dictionary<string, string[]>();

        /// <summary>The enemies that live in a system, one foe id (data/foes.json) for each ship.</summary>
        public void Foes(string system, string[] foeIds) => foes[system] = foeIds;

        /// <summary>The name of a foe id (the feature that fights puts it here); null = no feature says.</summary>
        public Func<string, string> FoeName { get; set; }

        /// <summary>The foe ids of a system, one for each ship; empty when it has none or the game does not say.</summary>
        public string[] FoesOf(string system) => foes.TryGetValue(system, out var ids) ? ids : Array.Empty<string>();
    }
}
