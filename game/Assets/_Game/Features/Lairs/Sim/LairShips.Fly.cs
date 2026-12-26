using System;
using GD.Core.Sim;

namespace GD.Features.Lairs.Sim
{
    /// <summary>How the ships of a lair fly (the velocity only: Core's Motion moves them): after whoever they hunt (Core's <see cref="Npc.Follow"/>, set by whoever fights) at the distance it asks for, else the boss on its rounds of the lair with its
    /// escort beside it, a silent boss still in the middle, a drone back to its boss. The same feel as Sol's pilots, own numbers (data/lairtuning.json).</summary>
    public sealed partial class LairShips
    {
        void FlyAll(in Lair l, LairPlan plan, long tick)
        {
            if (l.Boss != 0) Fly(l, plan, l.Boss);
            foreach (var e in l.Escort) if (e != 0) Fly(l, plan, e);
            foreach (var d in l.Drones) if (d != 0) Fly(l, plan, d);
            foreach (var s in l.Spires) if (s != 0) Circle(plan, s, tick);
            Part(l);
        }

        void Fly(in Lair l, LairPlan plan, int id)
        {
            ref var s = ref ships.Get(id);
            ref var b = ref world.Bodies.Get(id);
            ref var n = ref world.Npcs.Get(id);
            if (s.Role == LairRole.Drone && plan.Pieces != null) { Swim(l, plan, ref s, ref b); return; }
            var top = speeds.Cells(n.Class) * Conditions.SpeedOf(world, id);
            Vec2 want;
            if (n.Follow != 0 && world.Bodies.Has(n.Follow))
            {
                var prey = world.Bodies.Get(n.Follow);
                if (s.Role == LairRole.Boss && plan.Spires != null) Nest(l, plan, ref b, ref n, prey, top);
                else
                {
                    var pace = top * (s.Role == LairRole.Drone ? t.DronePace : t.Chase);
                    want = s.Role == LairRole.Drone && plan.Drones.Circle > 0f ? Round(b.Pos, prey.Pos, n.Keep, s.Slot % 2 == 0 ? plan.Drones.Circle : -plan.Drones.Circle, pace) : Chase(Inside(n.Follow, prey.Pos) - b.Pos, n.Keep, pace);
                    b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
                    KeepApart(ref b, prey, n.Keep * t.Gap);
                }
                b.Pos = Inside(n.Follow, b.Pos);   // it never backs off out of the system
            }
            else
            {
                want = Home(l, plan, ref s, ref n, b.Pos, top);
                b.Vel += (want - b.Vel) * (t.Steer * Simulation.Dt);
            }
            Heading.Follow(ref s.PrevHeading, ref s.Heading, b.Vel, t.Turn, t.TurnFrom);
        }

        /// <summary>The velocity a ship that hunts nobody wants.</summary>
        Vec2 Home(in Lair l, LairPlan plan, ref LairShip s, ref Npc n, Vec2 pos, float top)
        {
            if (s.Role == LairRole.Drone) return Toward(pos, l.Boss != 0 ? world.Bodies.Get(l.Boss).Pos : l.At, top * t.DronePace);
            if (s.Role == LairRole.Escort) { s.Target = Middle(l) + Beside(s.Slot, l.Escort.Length); return Toward(pos, s.Target, top * t.Chase); }
            var out_ = (pos - l.At).Length > plan.Radius;
            if (plan.Silent)
            {
                s.Target = l.At;
                if (!n.Silent && !l.Alarmed && (pos - l.At).Length < t.Arrive) n.Silent = true;   // home again, and nobody hunts: silent as before
                return Toward(pos, l.At, top * t.Chase);
            }
            if (s.Wait > 0) s.Wait--;
            else if ((s.Target - pos).Length < t.Arrive)
            {
                s.Wait = (int)(t.WaitSeconds * Simulation.TickRate);
                float a = Next(ref s.Seed) * 2f * MathF.PI, r = MathF.Sqrt(Next(ref s.Seed)) * plan.Radius;
                s.Target = l.At + new Vec2(MathF.Cos(a), MathF.Sin(a)) * r;
            }
            return s.Wait > 0 ? Vec2.Zero : Toward(pos, s.Target, top * (out_ ? t.Chase : t.Pace));
        }

        /// <summary>The middle of the escort's ring: the boss, or the lair's middle without one.</summary>
        Vec2 Middle(in Lair l) => l.Boss != 0 && world.Bodies.Has(l.Boss) ? world.Bodies.Get(l.Boss).Pos : l.At;

        Vec2 Beside(int slot, int count)
        {
            var a = (slot + 0.5f) * 2f * MathF.PI / count;
            return new Vec2(MathF.Cos(a), MathF.Sin(a)) * t.EscortGap;
        }

        Vec2 Toward(Vec2 pos, Vec2 target, float speed)
        {
            var to = target - pos;
            var d = to.Length;
            return d < 1e-4f ? Vec2.Zero : to * (Math.Min(speed, d * t.Approach) / d);
        }

        /// <summary>Toward the hunted ship while farther than <paramref name="keep"/>, backing off when nearer.</summary>
        Vec2 Chase(Vec2 to, float keep, float top)
        {
            var d = to.Length;
            var dir = d < 1e-4f ? new Vec2(1f, 0f) : to * (1f / d);
            return dir * Math.Max(-top * t.BackOff, Math.Min(top, (d - keep) * t.Approach));
        }

        /// <summary>Round the prey at full speed: toward the place on the ring <paramref name="keep"/> cells round it that lies <paramref name="ahead"/> degrees further on than the ship itself.</summary>
        static Vec2 Round(Vec2 pos, Vec2 prey, float keep, float ahead, float top)
        {
            var off = pos - prey;
            var a = MathF.Atan2(off.Y, off.X) + ahead * (MathF.PI / 180f);
            var to = prey + new Vec2(MathF.Cos(a), MathF.Sin(a)) * keep - pos;
            var d = to.Length;
            return d < 1e-4f ? Vec2.Zero : to * (top / d);
        }

        /// <summary>The place inside the system's circle: the hunt stops at the rim.</summary>
        Vec2 Inside(int ship, Vec2 pos)
        {
            return places != null && places.Has(ship) ? places.Get(ship).Inside(pos) : pos;
        }

        /// <summary>Never on top of the hunted ship: where this tick would bring them closer than <paramref name="gap"/>, the hunter is moved out to it and loses the speed that closes in.</summary>
        static void KeepApart(ref Body b, in Body other, float gap)
        {
            var away = b.Pos + b.Vel * Simulation.Dt - (other.Pos + other.Vel * Simulation.Dt);
            var d = away.Length;
            if (d >= gap) return;
            var dir = d < 1e-4f ? new Vec2(1f, 0f) : away * (1f / d);
            b.Pos += dir * (gap - d);
            var rel = b.Vel - other.Vel;
            var closing = rel.X * dir.X + rel.Y * dir.Y;
            if (closing < 0f) b.Vel -= dir * closing;
        }

        /// <summary>The ships of a lair keep apart from each other.</summary>
        void Part(in Lair l)
        {
            var count = 1 + l.Escort.Length + l.Drones.Length;
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    int x = Member(l, i), y = Member(l, j);
                    if (x == 0 || y == 0) continue;
                    ref var a = ref world.Bodies.Get(x);
                    ref var b = ref world.Bodies.Get(y);
                    var gap = (length[world.Npcs.Get(x).Class] + length[world.Npcs.Get(y).Class]) * 0.5f * t.PushGap;
                    var off = b.Pos - a.Pos;
                    var d = off.Length;
                    if (d >= gap) continue;
                    var move = (d < 1e-4f ? new Vec2(1f, 0f) : off * (1f / d)) * ((gap - d) * t.Push * Simulation.Dt * 0.5f);
                    a.Pos -= move; b.Pos += move;
                }
        }

        static int Member(in Lair l, int i) => i == 0 ? l.Boss : i <= l.Escort.Length ? l.Escort[i - 1] : l.Drones[i - 1 - l.Escort.Length];
    }
}
