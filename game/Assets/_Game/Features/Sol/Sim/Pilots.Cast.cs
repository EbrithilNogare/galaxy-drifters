using System;
using System.Collections.Generic;
using GD.Core.Sim;

namespace GD.Features.Sol.Sim
{
    /// <summary>The living system (docs/design/03-universe-zones.md → A living system; decisions 2026-12-18): the system's whole cast exists from the start, each ship at its home. The ones whose home holds
    /// the start point come in the first tick (their first places from the Sim's random, like the ore field after them); the traffic and the rest in the second tick, from their own seeds, so the first tick's
    /// numbers stay. A killed one is gone for <see cref="PilotTuning.RespawnMinutes"/>, then comes back at its home, never within <see cref="PilotTuning.Near"/> of the player (it waits while the player is there).
    /// Ships near the player keep apart with a cheap push (Pilots.Push).</summary>
    public sealed partial class Pilots
    {
        /// <summary>A home a crew of the cast works at, sent in the first tick: point = its middle, value = its radius (cells). The ore field keeps rocks there (data/orefield.json → sites).</summary>
        public const string Worksite = "sol.worksite";

        const int MoveList = 4, DriftList = 5, BackList = 6;   // the lists of a pilot's seeds: its moves, the phase of its drift, where it comes back
        readonly List<int> inHome = new List<int>();   // the rocks of the home a crew is choosing from

        int[] slotOf, homeOf;   // by entry of the cast: its place among the pilots and crews (or the traffic), the index of its home (-1: traffic)
        int[] made;             // the ships the first tick made, by entry of the cast, until the roster holds them
        int wanderCount, trafficCount, rosterId;
        Vec2[] players = new Vec2[2];
        int playerCount;

        void Places()
        {
            var n = cast.Length;
            slotOf = new int[n]; homeOf = new int[n]; made = new int[n];
            for (int i = 0; i < n; i++)
            {
                var m = cast[i];
                slotOf[i] = m.Kind == CastKind.Traffic ? trafficCount++ : wanderCount++;
                homeOf[i] = m.Kind == CastKind.Traffic ? -1 : Array.FindIndex(homes, h => h == null ? false : h.Id == m.HomeId);
                if (i >= system.Cast.Length) homeOf[i] = system.Homes.Length + (i - system.Cast.Length);   // a lone enemy: its home is made when the game starts (Pilots.Lone)
            }
        }

        /// <summary>The first tick: the station, then the members whose home holds the start point (the player sees them at once).</summary>
        void Populate(Simulation sim)
        {
            Gather(sim.World);
            PlaceLone(sim);
            foreach (var h in system.Homes)
                if (Array.Exists(system.Cast, c => c.Kind == CastKind.Crew && c.HomeId == h.Id)) sim.Emit(new Event(Worksite, 0, point: h.At, value: h.Radius));
            foreach (var s in system.Stations)
            {
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(s.At));
                stations.Set(id, new Station { Model = s.Model, Name = s.Name, Cells = s.Cells });
                sim.World.Docks.Set(id, new Dock { Radius = s.Cells / 2f, Name = s.Name, Race = s.Race, Opens = s.Opens });   // over the station a ship is docked: Trade and Garage open there (the HUD draws the same circle)
            }
            for (int i = 0; i < cast.Length; i++)
            {
                if (homeOf[i] < 0 || homes[homeOf[i]] == null || !homes[homeOf[i]].Holds(system.Start)) continue;
                var home = homes[homeOf[i]];
                var cls = cast[i].Class;
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(Pick(sim, home)));
                var p = new Pilot { Class = cls, Kind = cast[i].Kind, Home = homeOf[i], Member = i, Slot = slotOf[i], Heading = Heading.North, PrevHeading = Heading.North,
                    Seed = Callsigns.Seed(system.Id, MoveList, slotOf[i], 0) };
                p.Target = Pick(sim, home);
                p.Wait = Simulation.Ticks(sim.Rng.Range(waitMin, waitMax));
                p.Far = !Near(sim.World.Bodies.Get(id).Pos);
                var npc = Named(sim, id, new Npc { Class = cls, Foe = cast[i].Foe }, cast[i].Friendly, 0, slotOf[i], 0);
                if (cast[i].Asleep) { Lull(ref p, ref npc); sim.World.Bodies.Get(id).Pos = BerthSpot(i); }
                pilots.Set(id, p);
                sim.World.Npcs.Set(id, npc);
                made[i] = id;
            }
        }

        /// <summary>The second tick: the traffic (half of the ships on their way in, the others docked), then the rest of the cast at their homes, then the roster that keeps them.</summary>
        void ComeIn(Simulation sim)
        {
            Gather(sim.World);
            for (int i = 0; i < cast.Length; i++)
                if (cast[i].Kind == CastKind.Traffic) made[i] = MakeTraffic(sim, cast[i].Class, slotOf[i], i);
            for (int i = 0; i < cast.Length; i++)
            {
                if (made[i] != 0) continue;
                if (homes[homeOf[i]] == null) continue;   // a lone enemy there was no room for (Pilots.Lone): left out
                var h = Callsigns.Seed(system.Id, BackList, i, 0);
                var at = PickIn(homes[homeOf[i]], ref h);
                if (i >= system.Cast.Length && Near(at)) continue;   // a lone enemy never appears where the player can see it (a jump arrives at the rim, a save loads anywhere): its slot stays empty and Roll brings it in
                made[i] = MakeMember(sim, i, at, 0);
            }
            if (cast.Length == 0) return;
            rosterId = sim.World.Create();
            rosters.Set(rosterId, new Roster { Ship = (int[])made.Clone(), Back = new int[made.Length], Lives = new int[made.Length] });
        }

        /// <summary>A pilot or crew of the cast at <paramref name="at"/>, its <paramref name="lives"/>-th time there.</summary>
        int MakeMember(Simulation sim, int i, Vec2 at, int lives)
        {
            var m = cast[i];
            if (m.Asleep && lives == 0) at = BerthSpot(i);   // a sleeper lies in its berth's ring (Pilots.Sleep)
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(at));
            var p = new Pilot { Class = m.Class, Kind = m.Kind, Home = homeOf[i], Member = i, Slot = slotOf[i], Trip = lives, Heading = Heading.North, PrevHeading = Heading.North,
                Seed = Callsigns.Seed(system.Id, MoveList, slotOf[i], lives) };
            p.Target = PickIn(homes[homeOf[i]], ref p.Seed);
            p.Wait = Rest(ref p.Seed);
            p.Far = !Near(at);
            var npc = Named(sim, id, new Npc { Class = m.Class, Foe = m.Foe }, m.Friendly, 0, slotOf[i], lives);
            if (m.Asleep && lives == 0) Lull(ref p, ref npc);   // one that comes back after it was killed is awake
            if (m.Kind == CastKind.Traveller) SetOut(ref p, ref sim.World.Bodies.Get(id), lives);
            pilots.Set(id, p);
            sim.World.Npcs.Set(id, npc);
            return id;
        }

        /// <summary>Who of the cast was killed (Combat destroyed its ship) starts its wait; who has waited long enough comes back at its home, unless the player is near that point.</summary>
        void Roll(Simulation sim)
        {
            if (rosterId == 0 || !rosters.Has(rosterId)) return;
            var world = sim.World;
            ref var r = ref rosters.Get(rosterId);
            for (int i = 0; i < r.Ship.Length; i++)
            {
                if (r.Ship[i] != 0)
                {
                    if (!world.Alive(r.Ship[i])) { r.Ship[i] = 0; r.Back[i] = Carrier(world, r, i, out _) is > 0 and var wait ? Bud(r, i, sim.Tick, wait) : sim.Tick + respawnTicks; }
                    continue;
                }
                if (r.Back[i] < 0)   // it comes out of its carrier
                {
                    if (sim.Tick < -r.Back[i]) continue;
                    if (Carrier(world, r, i, out var carrier) == 0) { r.Back[i] = sim.Tick + respawnTicks; continue; }   // gone in the meantime
                    r.Lives[i]++;
                    var side = Callsigns.Seed(system.Id, BackList, i, r.Lives[i]);
                    var angle = Callsigns.Next(ref side) * 2f * MathF.PI;
                    r.Ship[i] = MakeMember(sim, i, world.Bodies.Get(carrier).Pos + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * BudOut, r.Lives[i]);
                    world.Npcs.Get(r.Ship[i]).Bud = true;
                    sim.Emit(new Event(ShipEvents.Budded, r.Ship[i], carrier, world.Bodies.Get(r.Ship[i]).Pos));
                    continue;
                }
                if (sim.Tick < r.Back[i] || (sim.Tick + i) % thinkTicks != 0 || homeOf[i] < 0 || homes[homeOf[i]] == null) continue;
                var h = Callsigns.Seed(system.Id, BackList, i, r.Lives[i] + 1);
                var at = PickIn(homes[homeOf[i]], ref h);
                if (Near(at, cast[i].Near)) continue;   // nobody appears where the player can see it: it waits
                r.Lives[i]++;
                r.Ship[i] = MakeMember(sim, i, at, r.Lives[i]);
            }
        }

        const float BudOut = 6f;   // cells from the middle of the carrier

        /// <summary>The ticks between two that come out of the living carrier of that member's home (<see cref="CastMember.Buds"/>), 0: it has none, or is one itself.</summary>
        int Carrier(World world, in Roster r, int member, out int ship)
        {
            ship = 0;
            if (cast[member].Buds > 0f || cast[member].Kind != CastKind.Crew) return 0;
            for (int j = 0; j < cast.Length; j++)
                if (cast[j].Buds > 0f && homeOf[j] == homeOf[member] && r.Ship[j] != 0 && world.Alive(r.Ship[j])) { ship = r.Ship[j]; return Simulation.Ticks(cast[j].Buds); }
            return 0;
        }

        /// <summary>When that member comes out, as the roster keeps it (below 0): one after the other, never two at once.</summary>
        int Bud(in Roster r, int member, int now, int wait)
        {
            var last = now;
            for (int j = 0; j < cast.Length; j++) if (homeOf[j] == homeOf[member] && r.Ship[j] == 0) last = Math.Max(last, -r.Back[j]);
            return -(last + wait);
        }

        /// <summary>A near pilot or crew has arrived (or given up): it rests a while and picks its next point, a crew at a rock of its home (it mines there), else a point in its home.</summary>
        void Decide(Simulation sim, ref Pilot p, in Body b)
        {
            p.Wait = Rest(ref p.Seed);
            p.Leg = 0;
            var home = homes[p.Home];
            p.Target = p.Kind == CastKind.Crew && Rock(sim.World, home, b.Pos, ref p.Seed, out var at) ? at : PickIn(home, ref p.Seed);
        }

        /// <summary>A rock (or wreck) of the home, chosen by the pilot's seed, and the point <see cref="PilotTuning.MineGap"/> beyond its edge on the pilot's side. False when the home has none.</summary>
        bool Rock(World world, Home home, Vec2 from, ref ulong seed, out Vec2 at)
        {
            at = default;
            inHome.Clear();
            for (int id = 1; id < world.NextId; id++) if (IsRock(world, id, home)) inHome.Add(id);
            if (inHome.Count == 0) return false;
            var chosen = inHome[Math.Min(inHome.Count - 1, (int)(Callsigns.Next(ref seed) * inHome.Count))];
            var rock = world.Bodies.Get(chosen).Pos;
            var away = from - rock;
            var d = away.Length;
            var dir = d < 1e-4f ? new Vec2(1f, 0f) : away * (1f / d);
            at = rock + dir * (world.Pickups.Get(chosen).Radius + t.MineGap);
            return true;
        }

        static bool IsRock(World world, int id, Home home) =>
            world.Pickups.Has(id) && world.Pickups.Get(id).Taken == 0 && world.Bodies.Has(id) && !world.Ships.Has(id) && home.Holds(world.Bodies.Get(id).Pos);

        /// <summary>A far pilot or crew, once a think: its velocity is set toward where its circle round home (<see cref="PilotTuning.Drift"/> of the home's radius) is a think from now,
        /// at most its pace, and the nose points that way. Nothing happens in the ticks between: Motion moves it.</summary>
        void Drift(Simulation sim, ref Pilot p, ref Body b)
        {
            var home = homes[p.Home];
            var r = home.Radius * t.Drift;
            var speed = Top(p.Class) * t.Pace;
            var h = Callsigns.Seed(system.Id, DriftList, p.Member < 0 ? -1 - p.Slot : p.Slot, 0);
            var turn = (p.Slot & 1) == 0 ? 1.0 : -1.0;
            var a = (Callsigns.Next(ref h) * 2.0 * Math.PI + turn * speed / r * (sim.Tick + thinkTicks) * Simulation.Dt) % (2.0 * Math.PI);
            var to = home.At + new Vec2(MathF.Cos((float)a), MathF.Sin((float)a)) * r;
            var v = (to - b.Pos) * (1f / (thinkTicks * Simulation.Dt));
            var len = v.Length;
            if (len > speed) v *= speed / len;
            b.Vel = v;
            p.Target = to; p.Wait = 0; p.Leg = 0;
            if (len > 1e-4f) p.Heading = p.PrevHeading = Heading.Of(v);
        }

        /// <summary>Where the players' ships are this tick (one today).</summary>
        void Gather(World world)
        {
            playerCount = 0;
            for (int id = 1; id < world.NextId; id++)
            {
                if (!world.Ships.Has(id) || !world.Bodies.Has(id)) continue;
                if (playerCount == players.Length) Array.Resize(ref players, players.Length * 2);
                players[playerCount++] = world.Bodies.Get(id).Pos;
            }
        }

        /// <summary>Within <see cref="PilotTuning.Near"/> of a player's ship, or within <paramref name="cells"/> when that is above 0.</summary>
        bool Near(Vec2 at, float cells = 0f)
        {
            for (int i = 0; i < playerCount; i++)
            {
                float dx = players[i].X - at.X, dy = players[i].Y - at.Y;
                if (dx * dx + dy * dy <= (cells > 0f ? cells * cells : near2)) return true;
            }
            return false;
        }

        /// <summary>A point in the home from the Sim's random (a point in the square, kept when it is in the circle, so no trigonometry is needed): only the first tick's members use it.</summary>
        static Vec2 Pick(Simulation sim, Home home)
        {
            var radius = home.Radius;
            for (int i = 0; i < 16; i++)
            {
                float x = sim.Rng.Range(-radius, radius), y = sim.Rng.Range(-radius, radius);
                if (x * x + y * y <= radius * radius) return home.At + new Vec2(x, y);
            }
            return home.At;
        }

        /// <summary>A point in the home from a pilot's own seed (like <see cref="Pick"/>, without the Sim's random).</summary>
        static Vec2 PickIn(Home home, ref ulong h)
        {
            var radius = home.Radius;
            for (int i = 0; i < 16; i++)
            {
                float x = (Callsigns.Next(ref h) * 2f - 1f) * radius, y = (Callsigns.Next(ref h) * 2f - 1f) * radius;
                if (x * x + y * y <= radius * radius) return home.At + new Vec2(x, y);
            }
            return home.At;
        }

        int Rest(ref ulong h) => Simulation.Ticks(waitMin + (waitMax - waitMin) * Callsigns.Next(ref h));
    }
}
