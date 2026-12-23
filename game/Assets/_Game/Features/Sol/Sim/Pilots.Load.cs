using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The Debug menu's load test for the cast (<see cref="WorldLoad"/>): at a factor of N the system gets (N - 1) times as many extra ships as its cast has (round and round the cast of data/systems.json,
    /// each at its member's home), made by the same code that makes the real ones, a few a tick (<see cref="WorldLoad.PerTick"/>), and taken away the same way. Each one has its own seed, so nothing uses the Sim's random.
    /// They are never fought (a pilot of your own side: no target, no hit, so no kill, loot or XP), never come back (they are not in the roster) and never saved: the save holds the player, not the system's ships.</summary>
    public sealed partial class Pilots
    {
        const int WanderList = 7;   // the list of a load pilot's seed (0 and 1 are the real ones' names; Edge takes 2; the moves, drift and comebacks 4 to 6)

        readonly List<int> extras = new List<int>();
        float load = 1f;

        /// <summary>The pilots the load test added.</summary>
        public int Extras => extras.Count;

        void TickLoad(Simulation sim)
        {
            var round = system.Cast.Length;   // the real cast only: a lone enemy's home is made in the first tick
            if (round == 0) return;
            var wanted = (int)Math.Round((load - 1f) * round);
            for (int n = 0; n < WorldLoad.PerTick && extras.Count > wanted; n++)
            {
                sim.World.Destroy(extras[extras.Count - 1]);
                extras.RemoveAt(extras.Count - 1);
            }
            for (int n = 0; n < WorldLoad.PerTick && extras.Count < wanted; n++) extras.Add(MakeExtra(sim, extras.Count, round));
        }

        /// <summary>The <paramref name="j"/>-th extra ship: the cast is walked again and again, each time with new places (past the real ones).</summary>
        int MakeExtra(Simulation sim, int j, int round)
        {
            var at = j % round;
            var lap = j / round + 1;
            var m = cast[at];
            int id;
            if (m.Kind != CastKind.Traffic)
            {
                var slot = wanderCount * lap + slotOf[at];
                var home = homes[homeOf[at]];
                var h = Callsigns.Seed(system.Id, WanderList, slot, 0);
                id = sim.World.Create();
                var pos = PickIn(home, ref h);
                sim.World.Bodies.Set(id, Body.At(pos));
                var p = new Pilot { Class = m.Class, Kind = m.Kind == CastKind.Traveller ? CastKind.Pilot : m.Kind, Home = homeOf[at], Member = -1, Slot = slot, Heading = Heading.North, PrevHeading = Heading.North, Seed = h };
                p.Target = PickIn(home, ref p.Seed);
                p.Wait = Rest(ref p.Seed);
                p.Far = !Near(pos);
                pilots.Set(id, p);
                sim.World.Npcs.Set(id, Named(sim, id, new Npc { Class = m.Class }, true, WanderList, slot, 0));
            }
            else id = MakeTraffic(sim, m.Class, trafficCount * lap + slotOf[at], -1);
            sim.World.Npcs.Set(id, Loaded(sim.World.Npcs.Get(id), id));
            return id;
        }

        /// <summary>What the load test made is never fought, whatever its kind (nothing it made may pay: no kill, no loot, no XP), and always has a call sign. Applied again to a traffic ship's new pilot each trip.</summary>
        static Npc Loaded(Npc n, int id)
        {
            n.Friendly = true;
            if (n.Name == null) n.Name = "Test-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return n;
        }
    }
}
