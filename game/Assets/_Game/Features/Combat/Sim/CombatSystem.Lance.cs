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
            var to = world.Bodies.Get(f.Target).Pos - here;
            var d = to.Length;
            var reach = Reach(world, id);
            f.LanceTo = reach + l.Near;
            if (f.LanceTick >= l.Aims - 1 && f.LanceTick < l.Locks && (d > reach || d < 1e-3f)) { f.LanceTick = l.Aims - 1; return; }
            f.LanceTick++;
            if (f.LanceTick == l.Aims) sim.Emit(new Event(Combat.LanceAims, id, f.Target, here));
            if (f.LanceTick >= l.Aims && f.LanceTick <= l.Locks) f.LanceWay = to * (1f / d);
            if (f.LanceTick == l.Locks) sim.Emit(new Event(Combat.LanceLocks, id, f.Target, f.LanceWay));
            if (f.LanceTick < l.Burns) return;
            f.LanceTick = 0;
            var along = to.X * f.LanceWay.X + to.Y * f.LanceWay.Y;
            var aside = Math.Abs(to.X * f.LanceWay.Y - to.Y * f.LanceWay.X);
            var hits = along > 0f && along <= f.LanceTo && aside <= l.Near;
            ref readonly var hit = ref fighters.Get(f.Target);
            var hurt = Math.Min(l.Damage(f.Dps), l.Most * (hit.HpMax + hit.ShieldMax));
            sim.Emit(new Event(Combat.LanceBurns, id, hits ? f.Target : 0, f.LanceWay, hurt));
            if (hits) Hit(sim, f.Target, id, hurt, f.LanceWay * -1f);
        }
    }
}
