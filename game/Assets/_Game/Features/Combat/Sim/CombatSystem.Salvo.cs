using System;
using GD.Core.Sim;

namespace GD.Features.Combat.Sim
{
    /// <summary>The circles an enemy lays round a player's ship before they burst (<see cref="Salvo"/>). Only at a player's ship: two sides at war keep to their beams.</summary>
    public sealed partial class CombatSystem
    {
        bool Counts(World world, in Fighter f) => f.Salvo != null && world.Ships.Has(f.Target);

        /// <summary>One tick of its cycle, while its guns are on. It lays the first circle only for a ship in reach; once that lies there, the others follow. They are gone when it dies or calms.</summary>
        void CountDown(Simulation sim, int id, ref Fighter f, Vec2 here)
        {
            var world = sim.World;
            if (!Counts(world, f)) { f.SalvoTick = 0; return; }
            var s = f.Salvo;
            var target = world.Bodies.Get(f.Target);
            if (f.SalvoTick == s.First - 1 && (target.Pos - here).Length > Reach(world, id)) return;
            f.SalvoTick++;
            for (int i = 0; i < s.Count; i++)
            {
                var since = f.SalvoTick - s.First - i * s.GapTicks;
                if (since == 0)
                {
                    f.Lay(i, i == 0 && s.Stay <= 0f ? target.Pos : target.Pos + target.Vel * s.Fuse);   // a cloud lies where the ship is going
                    if (f.Hides) Reveal(world, id, ref f);
                    sim.Emit(new Event(Combat.SalvoMarks, id, f.Target, f.Circle(i), i));
                }
                if (since < s.FuseTicks || since > s.FuseTicks + Math.Max(0, s.StayTicks - 1)) continue;
                var to = f.Circle(i) - target.Pos;
                var d = to.Length;
                ref readonly var hit = ref fighters.Get(f.Target);
                var hurt = Math.Min(s.Damage(f.Dps), s.Most * (hit.HpMax + hit.ShieldMax) / s.Count);
                if (since == s.FuseTicks) sim.Emit(new Event(Combat.SalvoBursts, id, d <= s.Near ? f.Target : 0, f.Circle(i), hurt));
                if (s.StayTicks > 0) hurt /= s.StayTicks;
                if (d <= s.Near) Hit(sim, Harm.Circle, f.Target, id, hurt, d > 1e-3f ? to * (1f / d) : new Vec2(0f, 1f));
            }
            if (f.SalvoTick >= s.EveryTicks) f.SalvoTick = 0;
        }
    }
}
