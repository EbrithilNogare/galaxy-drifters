using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Hush.Sim
{
    /// <summary>The clock of the burned-out stars (docs/design/03-universe-zones.md → The Hollow): calm, then the star nearest to the player's ship wakes and warns, then its swarm comes out one by one and looks for the ship, then all fly home, and it is calm again. One star at a time, and nothing in the
    /// first <see cref="HushPlan.FirstSeconds"/> of a game in this system (an arrival, a loaded game). A lost ship sends the swarm home at once. How the ships fly: HushSystem.Fly. Its random numbers come from seeds of its own, so nobody else's move.</summary>
    public sealed partial class HushSystem : ISystem, IHasStores, IFootprints
    {
        const float Clear = 50f;   // degrees to either side of the way to the ship in which nobody comes out
        const int Laid = 2;   // the tick that makes the swarm's entity: after everybody else's ships and rocks, so none is renumbered

        readonly HushPlan plan;
        readonly HushTuning t;
        readonly int firstTicks, warnTicks, huntTicks, calmTicks, everyTicks, homeTicks;
        World world;
        Store<HushSwarm> swarms;
        Store<HushShip> ships;
        int swarm;

        public HushSystem(DataSet data, string system)
        {
            t = HushTuning.Of(data);
            plan = HushFeature.Of(data, system);
            if (plan == null) return;
            foreach (var m in plan.Members)
                if (Ships.Find(data, m.Class) == null) throw new DataException(new[] { $"hush.json: {plan.Id}: the class \"{m.Class}\" of {m.Foe} is not in ships.json" });
            firstTicks = Ticks(plan.FirstSeconds); warnTicks = Ticks(plan.WarnSeconds); huntTicks = Ticks(plan.HuntSeconds); calmTicks = Ticks(plan.CalmSeconds); everyTicks = Ticks(t.EverySeconds); homeTicks = Ticks(t.HomeSeconds);
        }

        static int Ticks(float seconds) => (int)(seconds * Simulation.TickRate + 0.5f);

        /// <summary>The stars of the system this Sim was made for, or null.</summary>
        public HushPlan Plan => plan;

        public void AddStores(World world)
        {
            if (this.world != null) throw new InvalidOperationException("this HushSystem already belongs to a Simulation: make one per Simulation (HushFeature.Systems)");
            this.world = world;
            if (plan == null) return;   // no store in a system without such stars: its state is what it was
            swarms = world.AddStore<HushSwarm>(HushSwarm.Hash, HushSwarm.State);
            ships = world.AddStore<HushShip>(HushShip.Hash, HushShip.State);
        }

        /// <summary>No rock lies in front of a star.</summary>
        public void Footprints(List<(Vec2 at, float radius)> into)
        {
            if (plan != null) foreach (var s in plan.Stars) into.Add((s.At, s.Cells * .4f));
        }

        public void Tick(Simulation sim)
        {
            if (plan == null) return;
            if (sim.Tick == 1) for (int i = 0; i < plan.Stars.Length; i++) sim.Emit(new Event(HushFeature.Star, 0, i + 1, plan.Stars[i].At, plan.Ore));
            if (sim.Tick < Laid) return;
            if (swarm == 0)
            {
                swarm = world.Create();
                swarms.Set(swarm, new HushSwarm { Id = plan.Id, Phase = HushPhase.Calm, Left = firstTicks, Members = new int[plan.Ships] });
            }
            ref var s = ref swarms.Get(swarm);   // no store of swarms grows below: there is one
            foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Lost) { CallOff(sim, ref s); break; }
            if (s.Left > 0) s.Left--;
            var ship = Prey();
            switch (s.Phase)
            {
                case HushPhase.Calm:
                    if (s.Left > 0 || ship == 0) break;
                    s.Star = plan.Nearest(world.Bodies.Get(ship).Pos);
                    s.Phase = HushPhase.Waking; s.Left = warnTicks;
                    sim.Emit(new Event(HushFeature.Waking, swarm, s.Star + 1, plan.Stars[s.Star].At));
                    break;
                case HushPhase.Waking:
                    if (s.Left > 0) break;
                    s.Inside = plan.Ships; s.Swarms++;
                    s.Phase = HushPhase.Out; s.Left = huntTicks;
                    sim.Emit(new Event(HushFeature.Out, swarm, s.Star + 1, plan.Stars[s.Star].At));
                    break;
                case HushPhase.Out:
                    if (s.Inside > 0 && huntTicks - s.Left >= (plan.Ships - s.Inside) * everyTicks) { Come(sim, ref s, plan.Ships - s.Inside); s.Inside--; }
                    if (s.Left == 0) CallOff(sim, ref s);
                    break;
                case HushPhase.Home:
                    if (s.Alive == 0) Sleep(sim, ref s);
                    break;
            }
            for (int i = 0; i < s.Members.Length; i++)
            {
                var id = s.Members[i];
                if (id == 0) continue;
                if (!world.Alive(id) || s.Phase == HushPhase.Home && Gone(id, s.Left == 0)) { world.Destroy(id); s.Members[i] = 0; continue; }
                Fly(id, s, ship);
            }
            KeepOff(s);
        }

        void Sleep(Simulation sim, ref HushSwarm s)
        {
            s.Phase = HushPhase.Calm; s.Left = calmTicks;
            sim.Emit(new Event(HushFeature.Gone, swarm, s.Star + 1, plan.Stars[s.Star].At));
        }

        /// <summary>Its time is over, or the ship it was after is lost: a star that only warned goes to sleep again, whoever is out turns home.</summary>
        void CallOff(Simulation sim, ref HushSwarm s)
        {
            s.Inside = 0;
            if (s.Phase == HushPhase.Waking) { Sleep(sim, ref s); return; }
            if (s.Phase != HushPhase.Out) return;
            s.Phase = HushPhase.Home; s.Left = homeTicks;
            sim.Emit(new Event(HushFeature.Home, swarm, s.Star + 1, plan.Stars[s.Star].At));
        }

        /// <summary>The player's ship, or 0.</summary>
        int Prey()
        {
            for (int id = 1; id < world.NextId; id++) if (world.Ships.Has(id) && world.Bodies.Has(id)) return id;
            return 0;
        }

        /// <summary>The next one comes out of the middle of the star.</summary>
        void Come(Simulation sim, ref HushSwarm s, int slot)
        {
            int kind = 0, left = slot;
            while (left >= plan.Members[kind].Count) left -= plan.Members[kind++].Count;
            var m = plan.Members[kind];
            var seed = SimHash.Mix(SimHash.Mix(SimHash.Text(0x4055u, plan.Id), sim.Seed), ((ulong)(uint)s.Swarms << 32) | (uint)slot);
            var star = plan.Stars[s.Star];
            var prey = Prey();
            var ahead = prey == 0 ? 0f : Heading.Of(world.Bodies.Get(prey).Pos - star.At);
            var a = ahead + (Clear + (360f - 2f * Clear) * Next(ref seed)) * (MathF.PI / 180f);   // never straight at a ship that lies beside the star: it would be found by chance
            var way = new Vec2(MathF.Cos(a), MathF.Sin(a));
            var id = world.Create();
            var body = Body.At(star.At + way * 2f);
            body.Vel = way * (t.Pace * .5f);
            world.Bodies.Set(id, body);
            world.Npcs.Set(id, new Npc { Class = m.Class, Foe = m.Foe == m.Class ? null : m.Foe, Guard = true });   // it attacks who it finds, whatever the zone
            ships.Set(id, new HushShip { Kind = kind, Slot = slot, Coming = true, Target = star.At + way * star.Cells, Heading = Heading.Wrap(a), PrevHeading = Heading.Wrap(a), Seed = seed });
            s.Members[slot] = id;
        }

        /// <summary>One on its way home is gone inside a star, or, when it takes too <paramref name="late"/>, wherever nobody sees it.</summary>
        bool Gone(int id, bool late)
        {
            var at = world.Bodies.Get(id).Pos;
            if ((plan.Stars[plan.Nearest(at)].At - at).Length < t.Arrive) return true;
            if (!late) return false;
            for (int p = 1; p < world.NextId; p++)
                if (world.Ships.Has(p) && world.Bodies.Has(p) && (world.Bodies.Get(p).Pos - at).Length <= t.Unseen) return false;
            return true;
        }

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
