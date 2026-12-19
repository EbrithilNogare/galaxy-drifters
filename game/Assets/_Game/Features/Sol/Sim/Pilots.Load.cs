using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The Debug menu's load test for the pilots (<see cref="WorldLoad"/>): at a factor of N the system gets (N - 1) times as many extra pilots as it has (the station's rounds and the traffic, round and round the lists
    /// of data/systems.json), made by the same code that makes the real ones, a few a tick (<see cref="WorldLoad.PerTick"/>), and taken away the same way. Each one has its own seed, so nothing uses the Sim's random until it flies
    /// its rounds. They are never fought (a pilot of your own side: no target, no hit, so no kill, loot or XP) and never saved: the save holds the player, not the system's ships.</summary>
    public sealed partial class Pilots
    {
        const int WanderList = 7;   // the list of a load pilot's seed: the station's rounds (0 and 1 are the real ones; Edge takes 2 and 3)

        readonly List<int> extras = new List<int>();
        float load = 1f;

        /// <summary>The pilots the load test added.</summary>
        public int Extras => extras.Count;

        void TickLoad(Simulation sim)
        {
            var round = system.Pilots.Length + (system.Stations.Length > 0 ? system.Traffic.Length : 0);
            if (round == 0) return;
            var wanted = (int)Math.Round((load - 1f) * round);
            for (int n = 0; n < WorldLoad.PerTick && extras.Count > wanted; n++)
            {
                sim.World.Destroy(extras[extras.Count - 1]);
                extras.RemoveAt(extras.Count - 1);
            }
            for (int n = 0; n < WorldLoad.PerTick && extras.Count < wanted; n++) extras.Add(MakeExtra(sim, extras.Count, round));
        }

        /// <summary>The <paramref name="j"/>-th extra pilot: the lists are walked again and again, each time with new places (past the real ones).</summary>
        int MakeExtra(Simulation sim, int j, int round)
        {
            var at = j % round;
            var lap = j / round + 1;
            int id;
            if (at < system.Pilots.Length)
            {
                var slot = system.Pilots.Length * lap + at;
                var cls = system.Pilots[at];
                var h = Callsigns.Seed(system.Id, WanderList, slot, 0);
                id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(PickFrom(ref h)));
                var target = PickFrom(ref h);
                pilots.Set(id, new Pilot { Class = cls, Target = target, Wait = Seconds(Callsigns.Next(ref h), waitMin, waitMax), Heading = Heading.North, PrevHeading = Heading.North, Slot = slot });
                sim.World.Npcs.Set(id, Named(sim, id, new Npc { Class = cls }, WanderList, slot, 0));
            }
            else
            {
                var t = at - system.Pilots.Length;
                id = MakeTraffic(sim, system.Traffic[t], system.Traffic.Length * lap + t);
            }
            sim.World.Npcs.Set(id, Loaded(sim.World.Npcs.Get(id), id));
            return id;
        }

        /// <summary>What the load test made is never fought, whatever its class (nothing it made may pay: no kill, no loot, no XP), and always has a call sign. Applied again to a traffic ship's new pilot each trip.</summary>
        static Npc Loaded(Npc n, int id)
        {
            n.Friendly = true;
            if (n.Name == null) n.Name = "Test-" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return n;
        }

        /// <summary>A point inside the pilots' area from a pilot's own seed (like <see cref="Pick"/>, without the Sim's random).</summary>
        Vec2 PickFrom(ref ulong h)
        {
            for (int i = 0; i < 16; i++)
            {
                float x = (Callsigns.Next(ref h) * 2f - 1f) * radius, y = (Callsigns.Next(ref h) * 2f - 1f) * radius;
                if (x * x + y * y <= radius * radius) return centre + new Vec2(x, y);
            }
            return centre;
        }
    }
}
