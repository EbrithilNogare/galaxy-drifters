using System;
using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>A boss that comes off in pieces (<see cref="TornPieces"/>, Ullo): every so much hull it loses (Core's <see cref="Flesh"/>, which Combat fills) tears one off. It is flung out, then swims straight home; there it is part of the boss again.
    /// One that is destroyed on the way is gone for good.</summary>
    public sealed partial class LairShips
    {
        const float FlingSpeed = 26f, Touch = 1.5f;
        Store<Flesh> flesh;

        void Shed(Simulation sim, int lair, ref Lair l, LairPlan plan)
        {
            var free = -1;
            for (int i = 0; i < l.Drones.Length; i++)
            {
                if (l.Drones[i] != 0 && !world.Alive(l.Drones[i])) l.Drones[i] = 0;
                if (l.Drones[i] == 0) { free = i; continue; }
                if (l.Boss == 0) continue;
                ref var s = ref ships.Get(l.Drones[i]);
                var pos = world.Bodies.Get(l.Drones[i]).Pos;
                if (s.Wait > 0) { if ((s.Target - pos).Length < Touch) s.Wait = 0; continue; }   // still flying out
                var near = (length[plan.Boss.Class] + length[plan.Drones.Ship.Class]) * .5f * t.PushGap + Touch;   // the ships of a lair keep that far apart
                if ((world.Bodies.Get(l.Boss).Pos - pos).Length > near) continue;
                flesh.Get(l.Boss).Heal += plan.Pieces.Heal;
                sim.Emit(new Event(LairsFeature.Rejoined, l.Boss, l.Drones[i], pos, plan.Pieces.Heal));
                world.Destroy(l.Drones[i]);
                l.Drones[i] = 0; free = i;
            }
            if (l.Boss == 0) return;
            if (!flesh.Has(l.Boss)) flesh.Set(l.Boss, default);
            if (free < 0 || l.Stock == 0 || flesh.Get(l.Boss).Lost < plan.Pieces.Per) return;
            flesh.Get(l.Boss).Lost -= plan.Pieces.Per;
            var seed = SeedOf(plan, sim.Seed, DroneList, l.Stock, sim.Tick);
            var a = Next(ref seed) * 2f * MathF.PI;
            var way = new Vec2(MathF.Cos(a), MathF.Sin(a));
            var from = world.Bodies.Get(l.Boss).Pos;
            l.Drones[free] = Make(lair, plan, plan.Drones.Ship, LairRole.Drone, free, from + way * (length[plan.Boss.Class] * .4f), seed);
            ref var piece = ref ships.Get(l.Drones[free]);
            piece.Target = from + way * plan.Pieces.Fling; piece.Wait = 1;
            l.Stock--;
            sim.Emit(new Event(LairsFeature.TornOff, l.Boss, l.Drones[free], from));
        }

        /// <summary>A piece fights nobody: out to where it was flung, then home.</summary>
        void Swim(in Lair l, LairPlan plan, ref LairShip s, ref Body b)
        {
            var to = (s.Wait > 0 || l.Boss == 0 ? s.Target : world.Bodies.Get(l.Boss).Pos) - b.Pos;
            var d = to.Length;
            var speed = s.Wait > 0 ? Math.Min(FlingSpeed, 3f + d * 1.5f) : plan.Pieces.Pace;
            b.Vel = d < 1e-4f ? Vec2.Zero : to * (speed / d);
            Heading.Follow(ref s.PrevHeading, ref s.Heading, b.Vel, t.Turn, t.TurnFrom);
        }
    }
}
