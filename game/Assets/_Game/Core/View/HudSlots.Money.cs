using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>The money of the HUD: whole numbers, apart from the other numbers, which are floats.</summary>
    public sealed partial class HudSlots
    {
        readonly Dictionary<string, Func<Simulation, int, long?>> amounts = new Dictionary<string, Func<Simulation, int, long?>>();

        /// <summary>Money (<see cref="Lode"/>, <see cref="Antimatter"/>): a whole number, kept whole, because a float rounds from about 16 million on.</summary>
        public void Amount(string id, Func<Simulation, int, long?> read) => amounts[id] = read;

        public long? ReadAmount(string id, Simulation sim, int player) => amounts.TryGetValue(id, out var read) ? read(sim, player) : null;
    }
}
