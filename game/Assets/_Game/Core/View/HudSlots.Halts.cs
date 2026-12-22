using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Core.View
{
    /// <summary>What keeps a stat of the status block from filling (HudSlots.cs): the feature that stops it says so (a storm in which no shield recharges), and the row shows it.</summary>
    public sealed partial class HudSlots
    {
        readonly List<(string stat, Func<Simulation, int, bool> on)> halts = new List<(string, Func<Simulation, int, bool>)>();

        /// <summary>While <paramref name="on"/> says yes, the stat cannot fill.</summary>
        public void Halt(string stat, Func<Simulation, int, bool> on) => halts.Add((stat, on));

        public bool IsHalted(string stat, Simulation sim, int player)
        {
            for (int i = 0; i < halts.Count; i++) if (halts[i].stat == stat && halts[i].on(sim, player)) return true;
            return false;
        }
    }
}
