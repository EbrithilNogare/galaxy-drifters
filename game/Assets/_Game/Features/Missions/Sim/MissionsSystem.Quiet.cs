using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Missions.Sim
{
    /// <summary>The part of <see cref="MissionsSystem"/> for a place that lets only a quiet ship in (<see cref="MainMission.Quiet"/>, "Their harbour"): near it the ship must fly slowly. Who is loud for longer than <see cref="Grace"/> is turned away until it
    /// has been outside once. Nothing is saved: a loaded game may try again.</summary>
    public sealed partial class MissionsSystem
    {
        /// <summary>Ticks a ship may be too fast in a row: enough to brake when it comes in at full speed.</summary>
        public const int Grace = 3 * Simulation.TickRate;

        readonly Dictionary<(int ship, string mission), int> loud = new Dictionary<(int, string), int>();   // ticks too loud in a row, -1: turned away

        /// <summary>Whether that place lets the ship in now; an ordinary one always does.</summary>
        bool LetsIn(Simulation sim, int ship, MainMission main)
        {
            if (main.Quiet <= 0f) return true;
            var at = (ship, main.Id);
            loud.TryGetValue(at, out var n);
            if ((sim.World.Bodies.Get(ship).Pos - main.Goal.At).Length > main.QuietFrom) { if (n != 0) loud[at] = 0; return false; }
            if (n < 0) return false;
            if (Noise.Throttle(sim.World, ship) <= main.Quiet) { if (n != 0) loud[at] = 0; return true; }
            loud[at] = ++n;
            if (n > Grace) { loud[at] = -1; sim.Emit(new Event(MissionsFeature.TooLoud, ship)); }
            return false;
        }
    }
}
