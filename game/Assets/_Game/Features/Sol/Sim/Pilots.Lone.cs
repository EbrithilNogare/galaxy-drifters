using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Sol.Sim
{
    /// <summary>Lone enemies (docs/design/03-universe-zones.md → Lone enemies; decisions 2026-12-16: outside the dens enemies fly alone at seeded spots): a system's <c>encounters</c> are members of the cast that come after its own, each with a home of
    /// its own, a small circle round a spot. The spots are picked once, in the first tick, from the game's seed with a stream of their own (<see cref="Simulation.Seed"/>, never the Sim's random, so nothing else moves): the same game always
    /// has them in the same places, another game in others. A spot lies inside the system's circle, away from the start, from every station's safe zone and sensors, and from the other spots (<see cref="PilotTuning.LoneStart"/>, <see cref="PilotTuning.LoneStation"/>, <see cref="PilotTuning.LoneApart"/>).
    /// A lone enemy is never made near the player (a jump arrives at the rim, a save loads anywhere): its slot stays empty and the roster brings it in when the player is far (Pilots.Cast).</summary>
    public sealed partial class Pilots
    {
        const int LoneList = 8, Tries = 2000, Trials = 16;   // the list of the spots' seed; tries a spot gets; seeds the data is tried with when the Sim is made

        /// <summary>The data holds every encounter's spots for sixteen seeds, or the Sim refuses to start: a system too small for its encounters is a data error, found here and not in the middle of a game.</summary>
        void CheckLone()
        {
            if (system.LoneCount == 0) return;
            for (ulong seed = 1; seed <= Trials; seed++)
            {
                LoneSpotsFor(seed, out var missing);
                if (missing > 0)
                    throw new DataException(new[] { $"systems.json: {system.Id} has {system.LoneCount} lone enemies, too many to place {t.LoneApart:0} cells apart, {t.LoneStart:0} from the start and {t.LoneStation:0} from the station inside its circle (seed {seed}): fewer encounters, or smaller loneApart/loneStation/loneStart in pilotflight.json" });
            }
        }

        /// <summary>The first tick: the lone enemies' spots, and a home round each. An enemy there is no room for (a seed the check at the start did not try) is left out: no crash in a running game.</summary>
        void PlaceLone(Simulation sim)
        {
            var spots = LoneSpotsFor(sim.Seed, out _);
            for (int k = 0; k < spots.Length; k++)
                if (spots[k].HasValue) homes[system.Homes.Length + k] = new Home("lone-" + k, spots[k].Value, t.LoneHome);
        }

        /// <summary>Where the lone enemies stand for a game of that seed (null: no place found for that one; <paramref name="missing"/> counts them). Allocates (once per game); public for the tests of the rules.</summary>
        public Vec2?[] LoneSpotsFor(ulong gameSeed, out int missing)
        {
            var spots = new Vec2?[system.LoneCount];
            var h = SimHash.Mix(Callsigns.Seed(system.Id, LoneList, 0, 0), gameSeed);
            var reach = circle.Radius - t.LoneHome;   // the home lies inside the circle: nobody of the system is outside it
            missing = 0;
            for (int k = 0; k < spots.Length; k++)
            {
                for (int tries = 0; tries < Tries && !spots[k].HasValue; tries++)
                {
                    var at = circle.Middle + new Vec2((Callsigns.Next(ref h) * 2f - 1f) * reach, (Callsigns.Next(ref h) * 2f - 1f) * reach);
                    if ((at - circle.Middle).Length > reach || (at - system.Start).Length < t.LoneStart || NearStation(at)) continue;
                    var apart = true;
                    for (int j = 0; j < k && apart; j++) apart = !spots[j].HasValue || (at - spots[j].Value).Length >= t.LoneApart;
                    if (apart) spots[k] = at;
                }
                if (!spots[k].HasValue) missing++;
            }
            return spots;
        }

        bool NearStation(Vec2 at)
        {
            foreach (var s in system.Stations)
                if ((at - s.At).Length < s.Cells / 2f + t.LoneStation) return true;
            return false;
        }

        /// <summary>Where the lone enemies of this game stand (their homes' middles), for tests and pictures: the zero point for one with no home (before the first tick, or no room).</summary>
        public Vec2[] LoneSpots()
        {
            var spots = new Vec2[system.LoneCount];
            for (int k = 0; k < spots.Length; k++) if (homes[system.Homes.Length + k] != null) spots[k] = homes[system.Homes.Length + k].At;
            return spots;
        }
    }
}
