using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The heavy shot an enemy shows before it comes (<see cref="Lance"/>). Only at a player's ship: two sides at war keep to their beams.</summary>
    public sealed partial class CombatSystem
    {
        bool Lances(World world, in Fighter f) => f.Lance != null && world.Ships.Has(f.Target);

        /// <summary>One tick of its cycle, while its guns are on. It counts only what it can use: it begins to aim at a ship in reach, and a ship that flies out of reach before the line stands still makes it begin the aim again.</summary>
        void Charge(Simulation sim, int id, ref Fighter f, Vec2 here)
        {
            var world = sim.World;
            if (!Lances(world, f)) { f.LanceTick = 0; return; }
            var l = f.Lance;
            if (l.OnSilk && f.Shield <= 0f)   // her silk is torn: the line snaps
            {
                if (f.LanceAiming) sim.Emit(new Event(Combat.LanceSnaps, id, f.Target, f.LanceWay));
                f.LanceTick = 0;
                return;
            }
            if (f.Ramming) { Ram(sim, id, ref f, here); return; }
            var target = world.Bodies.Get(f.Target).Pos;
            var d = (target - here).Length;
            var reach = l.Ram > 0f ? Math.Min(Reach(world, id), l.Length - l.Near) : Reach(world, id);
            f.LanceTo = l.Ram > 0f ? l.Length : reach + l.Near;
            if (f.LanceTick >= l.Aims - 1 && f.LanceTick < l.Locks && (d > reach || d < 1e-3f)) { f.LanceTick = l.Aims - 1; return; }
            f.LanceTick++;
            if (f.LanceTick == l.Aims) sim.Emit(new Event(Combat.LanceAims, id, f.Target, here));
            if (f.LanceTick >= l.Aims && f.LanceTick <= l.Locks) { f.LanceWay = (target - here) * (1f / d); f.LanceFrom = here; }
            if (f.LanceTick == l.Locks) sim.Emit(new Event(Combat.LanceLocks, id, f.Target, f.LanceWay));
            if (f.LanceLocked) Course(world, id, Vec2.Zero);   // it stands behind its lane
            if (f.LanceTick < l.Burns) return;
            if (l.Ram > 0f)
            {
                f.LanceHit = false;
                sim.Emit(new Event(Combat.LanceRams, id, f.Target, f.LanceWay));
                Course(world, id, f.LanceWay * l.Ram);
                return;
            }
            f.LanceTick = 0;
            var (along, aside) = InLane(f, target);
            Land(sim, id, ref f, along > 0f && along <= f.LanceTo && aside <= l.Near);
        }

        /// <summary>Where a place is in its lane: how far along it from its beginning, and how far off its middle, cells.</summary>
        static (float along, float aside) InLane(in Fighter f, Vec2 at)
        {
            var to = at - f.LanceFrom;
            return (to.X * f.LanceWay.X + to.Y * f.LanceWay.Y, Math.Abs(to.X * f.LanceWay.Y - to.Y * f.LanceWay.X));
        }

        /// <summary>One tick of the flight along the lane: who is in the lane beside the ship is hit, once; at the end it is slow again and the chase goes on.</summary>
        void Ram(Simulation sim, int id, ref Fighter f, Vec2 here)
        {
            var world = sim.World;
            var l = f.Lance;
            f.LanceTick++;
            var (along, aside) = InLane(f, world.Bodies.Get(f.Target).Pos);
            if (!f.LanceHit && aside <= l.Near && Math.Abs(along - InLane(f, here).along) <= l.Near) { f.LanceHit = true; Land(sim, id, ref f, true); }
            var over = f.LanceTick >= l.Burns + l.Flight;
            Course(world, id, f.LanceWay * (over ? l.Ram * 0.15f : l.Ram));
            if (!over) return;
            if (!f.LanceHit) Land(sim, id, ref f, false);
            f.LanceTick = 0;
        }

        static void Course(World world, int id, Vec2 course) { ref var n = ref world.Npcs.Get(id); n.Steered = true; n.Course = course; }

        /// <summary>The heavy shot arrives: on the ship it was for, or nowhere.</summary>
        void Land(Simulation sim, int id, ref Fighter f, bool hits)
        {
            ref readonly var hit = ref fighters.Get(f.Target);
            var hurt = Math.Min(f.Lance.Damage(f.Dps), f.Lance.Most * (hit.HpMax + hit.ShieldMax));
            sim.Emit(new Event(Combat.LanceBurns, id, hits ? f.Target : 0, f.LanceWay, hurt));
            if (hits) Hit(sim, f.Lance.Ram > 0f ? Harm.Ram : Harm.Lance, f.Target, id, hurt, f.LanceWay * -1f);
        }
    }
}
