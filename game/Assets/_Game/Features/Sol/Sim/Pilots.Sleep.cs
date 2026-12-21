using System;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>Sleepers (docs/design/03-universe-zones.md → Last Light): a crew of a cast entry with "asleep" starts asleep: it lies still where it was made and sees nothing (Core's <see cref="Npc.Asleep"/>, which Combat reads).
    /// It wakes, and with it every sleeper of its home, when it is hit (Combat clears the Npc's flag) or a ship comes within <see cref="PilotTuning.WakeRange"/>; a woken ship never sleeps again in this game.
    /// A saved game does not hold who is awake: the cast is not saved, so a loaded game has every berth asleep again.</summary>
    public sealed partial class Pilots
    {
        const int SleepList = 7;   // the list of the seed that turns a berth

        /// <summary>Where the sleeper of entry <paramref name="i"/> lies: the sleepers of a home are spread evenly round a ring of 0.65 of its radius (from a turn the home's seed picks), so no two ships, and no two name labels, huddle on each other.</summary>
        Vec2 BerthSpot(int i)
        {
            var home = homes[homeOf[i]];
            int count = 0, rank = 0;
            for (int j = 0; j < cast.Length; j++)
                if (cast[j].Asleep && homeOf[j] == homeOf[i]) { if (j < i) rank++; count++; }
            if (count < 2) return home.At;
            var h = Callsigns.Seed(system.Id, SleepList, homeOf[i], 0);
            var a = Callsigns.Next(ref h) * 2.0 * Math.PI + rank * 2.0 * Math.PI / count;
            return home.At + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (home.Radius * 0.65f);
        }

        /// <summary>Puts a member made now to sleep: its nose points where its seed says, not all north.</summary>
        static void Lull(ref Pilot p, ref Npc n)
        {
            p.Asleep = true; n.Asleep = true;
            var h = p.Seed ^ 0x9E3779B97F4A7C15UL;
            p.Heading = p.PrevHeading = (float)((Callsigns.Next(ref h) * 2.0 - 1.0) * Math.PI);
        }

        /// <summary>Once a tick: a sleeper that was hit (its Npc's flag is gone) or has a ship within the wake range wakes its whole home.</summary>
        void Rouse(World world)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (!pilots.Has(id) || !pilots.Get(id).Asleep || !world.Npcs.Has(id) || !world.Bodies.Has(id)) continue;
                if (world.Npcs.Get(id).Asleep && !Close(world.Bodies.Get(id).Pos)) continue;
                var home = pilots.Get(id).Home;
                for (int other = 1; other < world.NextId; other++)
                {
                    if (!pilots.Has(other) || !pilots.Get(other).Asleep || pilots.Get(other).Home != home) continue;
                    pilots.Get(other).Asleep = false;
                    if (world.Npcs.Has(other)) world.Npcs.Get(other).Asleep = false;
                }
            }
        }

        bool Close(Vec2 at)
        {
            for (int i = 0; i < playerCount; i++)
            {
                float dx = players[i].X - at.X, dy = players[i].Y - at.Y;
                if (dx * dx + dy * dy <= wake2) return true;
            }
            return false;
        }

        /// <summary>One tick of a sleeper: it holds still (near the player it is still kept apart from the others of its berth).</summary>
        void Doze(int id, ref Pilot p, ref Body b, bool think)
        {
            b.Vel = Vec2.Zero;
            if (think) p.Far = !Near(b.Pos);
            if (!p.Far) AddNear(id, p.Class);
        }
    }
}
