using System;

namespace GD.Core.Sim
{
    /// <summary>The velocities a ship that flies itself wants, shared by the features that fly ships (the lairs, the Hush): plain functions of places and speeds, in cells and seconds.</summary>
    public static class Pursuit
    {
        /// <summary>Straight to the target, slower over the last cells (<paramref name="approach"/>: the speed for each cell that is left).</summary>
        public static Vec2 Toward(Vec2 pos, Vec2 target, float speed, float approach)
        {
            var to = target - pos;
            var d = to.Length;
            return d < 1e-4f ? Vec2.Zero : to * (Math.Min(speed, d * approach) / d);
        }

        /// <summary>Toward the hunted ship (<paramref name="to"/>: the way to it) while farther than <paramref name="keep"/>, backing off at <paramref name="backOff"/> of the speed when nearer.</summary>
        public static Vec2 Chase(Vec2 to, float keep, float top, float backOff, float approach)
        {
            var d = to.Length;
            var dir = d < 1e-4f ? new Vec2(1f, 0f) : to * (1f / d);
            return dir * Math.Max(-top * backOff, Math.Min(top, (d - keep) * approach));
        }

        /// <summary>Round the prey at full speed: toward the place on the ring <paramref name="keep"/> cells round it that lies <paramref name="ahead"/> degrees further on than the ship itself.</summary>
        public static Vec2 Round(Vec2 pos, Vec2 prey, float keep, float ahead, float top)
        {
            var off = pos - prey;
            var a = MathF.Atan2(off.Y, off.X) + ahead * (MathF.PI / 180f);
            var to = prey + new Vec2(MathF.Cos(a), MathF.Sin(a)) * keep - pos;
            var d = to.Length;
            return d < 1e-4f ? Vec2.Zero : to * (top / d);
        }

        /// <summary>Never on top of the hunted ship: where this tick would bring them closer than <paramref name="gap"/>, the hunter is moved out to it and loses the speed that closes in.</summary>
        public static void KeepApart(ref Body b, in Body other, float gap)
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

        /// <summary>Two ships of one group closer than <paramref name="gap"/> are moved apart by <paramref name="push"/> times the overlap a second.</summary>
        public static void Part(ref Body a, ref Body b, float gap, float push)
        {
            var off = b.Pos - a.Pos;
            var d = off.Length;
            if (d >= gap) return;
            var move = (d < 1e-4f ? new Vec2(1f, 0f) : off * (1f / d)) * ((gap - d) * push * Simulation.Dt * 0.5f);
            a.Pos -= move; b.Pos += move;
        }
    }
}
