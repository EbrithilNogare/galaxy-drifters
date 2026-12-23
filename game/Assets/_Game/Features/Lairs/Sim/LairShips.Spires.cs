using System;
using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>The spires of a lair (<see cref="SpireRing"/>): they stand when the boss comes, call the lair's drones while it fights, and hold the boss in the middle until the last is broken.</summary>
    public sealed partial class LairShips
    {
        void Stand(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            for (int i = 0; i < l.Spires.Length; i++)
                l.Spires[i] = Make(lair, plan, plan.Spires.Ship, LairRole.Spire, i, SpireAt(plan, i), SeedOf(plan, sim.Seed, ShipList, 100 + i, l.Lives));
        }

        /// <summary>Where that spire stands.</summary>
        public static Vec2 SpireAt(LairPlan plan, int i)
        {
            var a = plan.Spires.FirstDegrees * (MathF.PI / 180f) + i * 2f * MathF.PI / plan.Spires.Count;
            return plan.At + new Vec2(MathF.Cos(a), MathF.Sin(a)) * plan.Spires.From;
        }

        /// <summary>Forgets the dead, and calls the next pack: from the next standing spire in turn, a while after the last pack is dead (longer for every spire broken), while the lair fights and some are left in the stock.</summary>
        void Calls(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            var up = 0;
            for (int i = 0; i < l.Spires.Length; i++) { if (l.Spires[i] != 0 && !world.Alive(l.Spires[i])) l.Spires[i] = 0; if (l.Spires[i] != 0) up++; }
            var out_ = 0;
            for (int i = 0; i < l.Drones.Length; i++)
            {
                var d = l.Drones[i];
                if (d == 0) continue;
                if (!world.Alive(d)) { l.Drones[i] = 0; continue; }
                if (l.Alarmed || ships.Get(d).Fresh || (world.Bodies.Get(d).Pos - Middle(l)).Length >= t.EscortGap) { out_++; continue; }
                world.Destroy(d);   // home again, nobody to hunt: it waits for the next call
                l.Drones[i] = 0; l.Stock++;
            }
            if (l.Boss == 0 || up == 0 || !l.Alarmed || out_ > 0) { l.NextDrone = up == 0 ? 0 : CallTicks(plan, up); return; }
            if (l.NextDrone > 0) l.NextDrone--;
            if (l.NextDrone > 0 || l.Stock < plan.Spires.Pack) return;
            var turn = l.Stock / plan.Spires.Pack % l.Spires.Length;
            while (l.Spires[turn] == 0) turn = (turn + 1) % l.Spires.Length;
            var at = world.Bodies.Get(l.Spires[turn]).Pos;
            for (int i = 0; i < plan.Spires.Pack; i++)
            {
                var a = (i + .5f) * 2f * MathF.PI / plan.Spires.Pack;
                l.Drones[i] = Make(lair, plan, plan.Drones.Ship, LairRole.Drone, i, at + new Vec2(MathF.Cos(a), MathF.Sin(a)) * (t.EscortGap / 2f), SeedOf(plan, sim.Seed, DroneList, l.Stock, sim.Tick));
                l.Stock--;
            }
            sim.Emit(new Event(LairsFeature.Called, l.Spires[turn], l.Drones[0], at, plan.Spires.Pack));
            l.NextDrone = CallTicks(plan, up);
        }

        /// <summary>The wait before a call with that many spires standing.</summary>
        public static int CallTicks(LairPlan plan, int up) => Math.Max(1, (int)(plan.Drones.EverySeconds * Simulation.TickRate * plan.Spires.Count / Math.Max(1, up)));

        /// <summary>The boss of a nest that hunts: at home on the side of its prey while a spire stands; with none left it charges.</summary>
        void Nest(in Lair l, LairPlan plan, ref Body b, ref Npc n, in Body prey, float top)
        {
            var charge = l.SpiresUp == 0;
            if (charge) n.Keep = plan.Spires.ChargeKeep;
            var to = prey.Pos - l.At;
            var want = charge ? Chase(Inside(n.Follow, prey.Pos) - b.Pos, n.Keep, top * plan.Spires.Charge)
                : Toward(b.Pos, l.At + to * (Math.Min(plan.Radius, to.Length * .5f) / Math.Max(1f, to.Length)), top * t.Chase);
            b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
            KeepApart(ref b, prey, charge ? plan.Spires.ChargeKeep * t.Gap : length[n.Class]);
        }
    }
}
