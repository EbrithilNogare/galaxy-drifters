using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Fit.Sim
{
    /// <summary>The ship's battery and how fast its modules run (docs/design/01-ship.md → Power), Fit's component on the ship that flies, written by <see cref="FitSystem"/> every tick.
    /// <see cref="Charge"/> of <see cref="Max"/> (what the fitting stores: the built-in battery and the generators') is in energy; <see cref="Power"/> is 1 while the battery holds charge or the ship is out of a fight,
    /// and the power made ÷ needed (never under data/fit.json minPower) while it is empty in a fight. Not saved: a ship starts a session with a full battery.</summary>
    public struct Battery
    {
        public float Charge, Max, Power;

        /// <summary>A full battery at full speed adds nothing to the hash, so the Sims of games that never drain it keep theirs.</summary>
        internal static ulong Hash(ulong h, in Battery b) => b.Charge >= b.Max && b.Power == 1f ? h : SimHash.Mix(SimHash.Mix(h, SimHash.Bits(b.Charge)), SimHash.Bits(b.Power));

        internal static void State(in Battery b, Json e) => e.Add("energy", SimHash.ToJson(b.Charge)).Add("energyMax", SimHash.ToJson(b.Max)).Add("power", SimHash.ToJson(b.Power));
    }
}
