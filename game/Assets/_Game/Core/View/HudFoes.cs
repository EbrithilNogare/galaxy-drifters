using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>One thing a station sells: a module with its name, its mark and its price in Lode, or something that has no mark (<see cref="Mark"/> 0).</summary>
    public readonly struct ShopGood
    {
        /// <summary><see cref="Title"/>: the name as it is written, with the level when the module has one.</summary>
        public readonly string Name, Title;
        public readonly int Mark, Price;
        public ShopGood(string name, int mark, int price, string title = null) { Name = name; Mark = mark; Price = price; Title = title ?? name; }
    }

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

        /// <summary>What the station of that name sells, now and for this player (the feature that trades puts it here); null = no feature says, or the station sells nothing.</summary>
        public Func<Simulation, int, string, ShopGood[]> GoodsOf { get; set; }

        /// <summary>The name of a foe id (the feature that fights puts it here); null = no feature says.</summary>
        public Func<string, string> FoeName { get; set; }

        /// <summary>The foe ids of a system, one for each ship; empty when it has none or the game does not say.</summary>
        public string[] FoesOf(string system) => foes.TryGetValue(system, out var ids) ? ids : Array.Empty<string>();
    }
}
