using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>What sits on a ship's laser slots, as the feature that knows says (decisions 2026-12-14: a ship flies with exactly the guns fitted, no laser = no gun). The fitting feature's View says it for the
    /// player's ship, the View that draws the guns (Combat) reads it and falls back to its own data when nobody says (an NPC, a game without the fitting feature), so neither names the other.</summary>
    public sealed class ShipGear
    {
        readonly List<Func<Simulation, int, IReadOnlyList<string>>> guns = new List<Func<Simulation, int, IReadOnlyList<string>>>();

        /// <summary>Adds a source: for a ship it knows, the module id (data/modules.json) on each laser slot in slot order, null or "" where the slot is empty; null for a ship it does not know.
        /// Asked every frame: return the same list while nothing changed.</summary>
        public void Guns(Func<Simulation, int, IReadOnlyList<string>> source) => guns.Add(source);

        readonly List<Func<Simulation, int, IReadOnlyList<int>>> levels = new List<Func<Simulation, int, IReadOnlyList<int>>>();

        /// <summary>Adds a source of the guns' levels, slot by slot as in <see cref="Guns"/> (0: an empty slot); null for a ship it does not know.</summary>
        public void Levels(Func<Simulation, int, IReadOnlyList<int>> source) => levels.Add(source);

        /// <summary>The levels of a ship's guns by the first source that knows it, or null when none does.</summary>
        public IReadOnlyList<int> LevelsOf(Simulation sim, int id)
        {
            foreach (var l in levels)
                if (l(sim, id) is { } list) return list;
            return null;
        }

        /// <summary>The guns of a ship by the first source that knows it, or null when none does.</summary>
        public IReadOnlyList<string> GunsOf(Simulation sim, int id)
        {
            foreach (var g in guns)
                if (g(sim, id) is { } list) return list;
            return null;
        }
    }
}
