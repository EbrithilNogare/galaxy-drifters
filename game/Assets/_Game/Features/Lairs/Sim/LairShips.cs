using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Lairs.Sim
{
    /// <summary>Who lives in a lair: the second tick lays the lairs of the system out (after Sol's ships, from seeds of its own, so nothing else is renumbered or drawn differently), then once a tick the deaths, the returns, the drones and the flight
    /// (LairShips.Fly). When a boss dies its lode and Antimatter are paid, its drones die with it, its mines and its storm go dead, and it is away for <see cref="LairPlan.BackMinutes"/>; it comes back whole, with a full escort and new mines, once no player is near (at the start of a game: at once).</summary>
    public sealed partial class LairShips : ISystem, IHasStores
    {
        const int Laid = 2;   // the tick that lays the lairs out
        const int MineList = 1, ShipList = 2, DroneList = 3;   // the lists of a lair's seeds
        const int Tries = 4000, Trials = 16;                   // tries a mine's place gets; seeds the data is tried with when the Sim is made

        readonly LairPlan[] plans;
        readonly LairTuning t;
        readonly ShipSpeeds speeds;
        readonly DataSet data;
        readonly Dictionary<string, float> length = new Dictionary<string, float>();
        World world;
        Store<Lair> lairs;
        Store<LairShip> ships;
        Store<Place> places;

        public LairShips(DataSet data, string system)
        {
            this.data = data;
            t = LairTuning.Of(data);
            posted = Posted(data);
            plans = LairsFeature.LairsOf(data, system).ToArray();
            if (plans.Length == 0) return;
            speeds = new ShipSpeeds(data);
            foreach (var s in data.Get(GD.Core.Sim.Ships.Topic())) length[s.Id] = s.Length;
            foreach (var p in plans)
            {
                foreach (var m in new[] { p.Boss, p.Escort, p.Drones?.Ship, p.Spires?.Ship })
                    if (m != null && !speeds.Knows(m.Class)) throw new DataException(new[] { $"lairs.json: {p.Id}: the class \"{m.Class}\" of {m.Foe} is not in ships.json" });
                for (ulong seed = 1; p.Mines != null && seed <= Trials; seed++)
                    if (MinePlaces(p, seed, 1).Length < p.Mines.Count)
                        throw new DataException(new[] { $"lairs.json: {p.Id} has {p.Mines.Count} mines, too many to lay {p.Mines.Apart} cells apart between {p.Mines.From} and {p.Mines.To} cells beside its gap (seed {seed}): fewer mines, or a smaller apart" });
            }
        }

        public void AddStores(World world)
        {
            if (this.world != null) throw new InvalidOperationException("this LairShips already belongs to a Simulation: make one per Simulation (LairsFeature.Systems)");
            this.world = world;
            lairs = world.Find<Lair>() ?? throw new InvalidOperationException("LairShips needs LairHazards before it (App/Sim/FeatureList.cs)");
            ships = world.Find<LairShip>();
            foreach (var p in plans) if (p.Pieces != null && flesh == null) flesh = world.AddStore<Flesh>(Flesh.Hash);
        }

        public void Tick(Simulation sim)
        {
            if (plans.Length == 0) return;
            if (sim.Tick == Laid) Settle();
            if (sim.Tick == Laid + t.CalmTicks) Wake();
            places = world.Find<Place>();
            if (sim.Tick >= Laid) Post();
            for (int id = 1; id < world.NextId; id++)
            {
                if (!lairs.Has(id)) continue;
                ref var l = ref lairs.Get(id);
                var plan = plans[l.Plan];
                var wanted = plan.Poster == null || Wanted(plan.Id);
                if (l.Boss != 0 && !world.Alive(l.Boss)) Fall(sim, ref l, plan);
                else if (l.Boss == 0)
                {
                    if (l.Died >= 0) l.Back = Left(sim, ref l, plan);
                    if (wanted && l.Back == 0 && (sim.Tick == Laid || !Watched(plan))) Raise(sim, id, ref l, plan);
                }
                else if (!wanted && !l.Alarmed && !Watched(plan)) Leave(ref l);   // while it hunts somebody a drop is no way out
                Escorts(sim, id, ref l, plan);
                if (plan.Spires is { OpenTicks: > 0 }) Silk(sim, id, ref l, plan);
                else if (plan.Spires != null) Calls(sim, id, ref l, plan);
                else if (plan.Pieces != null) Shed(sim, id, ref l, plan);
                else if (plan.Drones != null) Drones(sim, id, ref l, plan);
                FlyAll(l, plan, sim.Tick);
            }
        }

        /// <summary>The second tick: a lair for each entry of the system, empty; its boss is away since what the loaded game says (<see cref="LairClock"/>), else it comes at once. A bounty's is laid out once it is taken (<see cref="Post"/>).</summary>
        void Settle()
        {
            for (int p = 0; p < plans.Length; p++) if (plans[p].Poster == null) Lay(p);
        }

        void Lay(int p)
        {
            var plan = plans[p];
            var id = world.Create();
            lairs.Set(id, new Lair
            {
                Plan = p, Id = plan.Id, At = plan.At, Escort = new int[plan.EscortCount], EscortBack = new int[plan.EscortCount], Drones = new int[plan.Drones?.Alive ?? 0], Spires = new int[plan.Spires?.Count ?? 0],
                Mines = Array.Empty<Vec2>(), Fuse = Array.Empty<int>(), Died = DiedAt(plan.Id),
            });
        }

        /// <summary>The ticks its boss is still away, by the wall clock. A clock that was set back to before the death: it died just now, so it is away for one full wait at most.</summary>
        static int Left(Simulation sim, ref Lair l, LairPlan plan)
        {
            l.Died = Math.Min(l.Died, WallClock.Second(sim));
            return (int)Math.Clamp(l.Died * Simulation.TickRate + plan.BackTicks - WallClock.Ticks(sim), 0L, plan.BackTicks);
        }

        /// <summary>A game that began beside a lair: its ships look round from now on.</summary>
        void Wake()
        {
            for (int id = 1; id < world.NextId; id++) if (ships.Has(id) && world.Npcs.Has(id)) world.Npcs.Get(id).Asleep = false;
        }

        /// <summary>The boss is dead (it was destroyed this tick, by whoever fights): the player who did it is paid, and the lair goes quiet.</summary>
        void Fall(Simulation sim, ref Lair l, LairPlan plan)
        {
            var killer = 0;
            var where = l.At;
            foreach (var e in sim.Events.Items)
                if (e.Other == l.Boss && Array.IndexOf(t.KillEvents, e.Type) >= 0) { killer = e.Entity; where = e.Point; }
            if (killer != 0 && plan.Poster != null && !Win(killer, plan.Id)) killer = 0;   // a bounty dropped before it died pays nobody
            if (killer != 0 && world.Find<Wallet>() is { } wallets && wallets.Has(killer)) wallets.Get(killer).Earn(plan.Lode);
            if (killer != 0) Antimatter.Give(world, killer, plan.Antimatter);
            var boss = l.Boss;
            foreach (var d in l.Drones) if (d != 0) world.Destroy(d);
            Array.Clear(l.Drones, 0, l.Drones.Length);
            foreach (var s in l.Spires) if (s != 0) world.Destroy(s);
            Array.Clear(l.Spires, 0, l.Spires.Length);
            for (int m = 0; m < l.Fuse.Length; m++) l.Fuse[m] = Lair.Gone;
            l.Boss = 0; l.Storm = 0f; l.Stock = 0; l.Back = plan.BackTicks; l.Died = plan.Poster == null ? WallClock.Second(sim) : -1L;   // a bounty is not away: it is won, or there again when unseen
            if (killer != 0) sim.Emit(new Event(LairsFeature.BeatenOf(plan.Id), killer));
            sim.Emit(new Event(LairsFeature.Fell, killer, boss, where, killer != 0 ? plan.Lode : 0));
        }

        /// <summary>The boss comes (back): whole, in the middle, with everyone and everything of its lair.</summary>
        void Raise(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            l.Lives++;
            l.Died = -1;
            l.Boss = Make(lair, plan, plan.Boss, LairRole.Boss, 0, l.At, SeedOf(plan, sim.Seed, ShipList, 0, l.Lives));
            Stand(sim, lair, ref l, plan);
            l.Storm = plan.Storm; l.Stock = plan.Drones?.Stock ?? 0; l.NextDrone = 0;
            if (plan.Mines != null) { l.Mines = MinePlaces(plan, sim.Seed, l.Lives); l.Fuse = new int[l.Mines.Length]; }
            for (int i = 0; i < l.Escort.Length; i++) if (l.Escort[i] == 0 || !world.Alive(l.Escort[i])) Join(sim, lair, ref l, plan, i);
            if (sim.Tick == Laid && Watched(plan)) Begin(l, plan);
        }

        /// <summary>A game that begins (is loaded) inside or beside a lair: everything of it is there, but the mines that would go off at once are gone and nobody looks for <see cref="LairTuning.CalmTicks"/>.</summary>
        void Begin(in Lair l, LairPlan plan)
        {
            for (int id = 1; id < world.NextId; id++)
            {
                if (ships.Has(id) && plans[lairs.Get(ships.Get(id).Lair).Plan] == plan) world.Npcs.Get(id).Asleep = true;
                for (int m = 0; world.Ships.Has(id) && world.Bodies.Has(id) && m < l.Mines.Length; m++)
                    if ((world.Bodies.Get(id).Pos - l.Mines[m]).Length <= plan.Mines.Trigger) l.Fuse[m] = Lair.Gone;
            }
        }

        void Join(Simulation sim, int lair, ref Lair l, LairPlan plan, int slot)
        {
            l.Escort[slot] = Make(lair, plan, plan.Escort, LairRole.Escort, slot, Middle(l) + Beside(slot, l.Escort.Length), SeedOf(plan, sim.Seed, ShipList, slot + 1, sim.Tick));
            l.EscortBack[slot] = 0;
        }

        /// <summary>A lost escort is back after a while of calm, as long as the boss lives and no player is near.</summary>
        void Escorts(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            for (int i = 0; i < l.Escort.Length; i++)
            {
                if (l.Escort[i] != 0)
                {
                    if (world.Alive(l.Escort[i])) continue;
                    l.Escort[i] = 0; l.EscortBack[i] = Simulation.Ticks(t.EscortBackSeconds);
                }
                if (l.Boss == 0 || l.Alarmed) continue;
                if (l.EscortBack[i] > 0) l.EscortBack[i]--;
                else if (!Watched(plan)) Join(sim, lair, ref l, plan, i);
            }
        }

        /// <summary>The boss sends its drones out while it hunts, and takes home those that hunt nobody any more.</summary>
        void Drones(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            var free = -1;
            for (int i = 0; i < l.Drones.Length; i++)
            {
                if (l.Drones[i] != 0 && !world.Alive(l.Drones[i])) l.Drones[i] = 0;
                else if (l.Drones[i] != 0 && world.Npcs.Get(l.Drones[i]).Apart > 0) ships.Get(l.Drones[i]).Fresh = true;   // in pieces: it is told of the hunt again when it is whole
                else if (l.Drones[i] != 0 && l.Boss != 0 && !ships.Get(l.Drones[i]).Fresh && world.Npcs.Get(l.Drones[i]).Follow == 0 && (world.Bodies.Get(l.Drones[i]).Pos - world.Bodies.Get(l.Boss).Pos).Length < t.EscortGap)
                {
                    world.Destroy(l.Drones[i]);
                    l.Drones[i] = 0; l.Stock++;
                }
                if (l.Drones[i] == 0) free = i;
            }
            if (l.Boss == 0 || world.Npcs.Get(l.Boss).Follow == 0) { l.NextDrone = Simulation.Ticks(plan.Drones.EverySeconds); return; }
            if (l.NextDrone > 0) l.NextDrone--;
            if (l.NextDrone > 0 || free < 0 || l.Stock == 0) return;
            var seed = SeedOf(plan, sim.Seed, DroneList, l.Stock, sim.Tick);
            var a = Next(ref seed) * 2f * MathF.PI;
            l.Drones[free] = Make(lair, plan, plan.Drones.Ship, LairRole.Drone, free, world.Bodies.Get(l.Boss).Pos + new Vec2(MathF.Cos(a), MathF.Sin(a)) * (t.EscortGap / 2f), seed);
            l.Stock--;
            l.NextDrone = Simulation.Ticks(plan.Drones.EverySeconds);
        }

        int Make(int lair, LairPlan plan, LairMember m, LairRole role, int slot, Vec2 at, ulong seed)
        {
            var id = world.Create();
            world.Bodies.Set(id, Body.At(at));
            world.Npcs.Set(id, new Npc { Class = m.Class, Foe = m.Foe == m.Class ? null : m.Foe, Silent = role == LairRole.Boss && plan.Silent, Guard = role != LairRole.Drone && !plan.Silent });
            ships.Set(id, new LairShip { Lair = lair, Role = role, Slot = slot, Fresh = role == LairRole.Drone, Target = at, Heading = Heading.North, PrevHeading = Heading.North, Seed = seed });
            return id;
        }

        /// <summary>A player's ship is so near that it would see somebody appear.</summary>
        bool Watched(LairPlan plan)
        {
            for (int id = 1; id < world.NextId; id++)
                if (world.Ships.Has(id) && world.Bodies.Has(id) && (world.Bodies.Get(id).Pos - plan.At).Length <= plan.Reach + t.Away) return true;
            return false;
        }

        /// <summary>Where the mines of that lair lie in a game of that seed, the <paramref name="life"/>-th time (fewer than asked: no room was found). Allocates, once a life.</summary>
        public static Vec2[] MinePlaces(LairPlan plan, ulong gameSeed, int life)
        {
            var f = plan.Mines;
            var found = new List<Vec2>();
            var seed = SeedOf(plan, gameSeed, MineList, 0, life);
            var lane = f.GapDegrees * (MathF.PI / 180f);
            float gx = MathF.Cos(lane), gy = MathF.Sin(lane);
            for (int tries = 0; tries < Tries && found.Count < f.Count; tries++)
            {
                float x = (Next(ref seed) * 2f - 1f) * f.To, y = (Next(ref seed) * 2f - 1f) * f.To;
                var d = MathF.Sqrt(x * x + y * y);
                if (d < f.From || d > f.To) continue;
                if (x * gx + y * gy > 0f && MathF.Abs(x * gy - y * gx) < f.GapWidth / 2f + f.Trigger) continue;   // the lane stays clear of every trigger
                var at = plan.At + new Vec2(x, y);
                var apart = true;
                for (int i = 0; i < found.Count && apart; i++) apart = (found[i] - at).Length >= f.Apart;
                if (apart) found.Add(at);
            }
            return found.ToArray();
        }

        static ulong SeedOf(LairPlan plan, ulong gameSeed, int list, int slot, int life) =>
            SimHash.Mix(SimHash.Mix(SimHash.Text(0x1A12u, plan.Id), gameSeed), ((ulong)(uint)list << 56) | ((ulong)(uint)slot << 32) | (uint)life);

        /// <summary>A number in 0 to 1 from the seed, which moves on (splitmix64).</summary>
        static float Next(ref ulong h)
        {
            h += 0x9E3779B97F4A7C15UL;
            var z = h;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (z >> 40) / (float)(1UL << 24);
        }
    }
}
