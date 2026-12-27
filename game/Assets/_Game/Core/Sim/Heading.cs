using System;

namespace GD.Core.Sim
{
    /// <summary>Which way a ship's nose points: the one place that says where it starts, how an angle is wrapped, how the nose follows the flight and how the View blends two ticks of it.
    /// A heading is radians from east toward north, the Sim's (<see cref="Vec2"/> y is north). The player's flight (Flight) and the pilots' (Sol) both turn their ships by it, so a change of how a nose turns is made here only.</summary>
    public static class Heading
    {
        /// <summary>North, up the screen: where a ship's nose points before it has flown.</summary>
        public const float North = 1.5707964f;

        /// <summary>An angle in -π to π.</summary>
        public static float Wrap(float a)
        {
            const float Tau = 2f * MathF.PI;
            a %= Tau;
            if (a > MathF.PI) a -= Tau;
            else if (a <= -MathF.PI) a += Tau;
            return a;
        }

        /// <summary>The direction of a vector; north for one that is (nearly) nothing.</summary>
        public static float Of(Vec2 v) => v.Length < 1e-4f ? North : MathF.Atan2(v.Y, v.X);

        /// <summary>One tick of the nose following the flight: <paramref name="previous"/> becomes the heading it had, and the heading turns toward the velocity by the share <paramref name="turn"/> × a tick's seconds
        /// (at most all the way); a ship slower than <paramref name="turnFrom"/> (cells a second) keeps its nose where it is.</summary>
        public static void Follow(ref float previous, ref float heading, Vec2 velocity, float turn, float turnFrom)
        {
            previous = heading;
            if (velocity.Length > turnFrom) Turn(ref heading, MathF.Atan2(velocity.Y, velocity.X), turn);
        }

        /// <summary>One tick of the nose turning to <paramref name="to"/> by the same share, whatever the ship's speed (a ship whose helm is taken).</summary>
        public static void Toward(ref float previous, ref float heading, float to, float turn)
        {
            previous = heading;
            Turn(ref heading, to, turn);
        }

        static void Turn(ref float heading, float to, float turn) => heading = Wrap(heading + Wrap(to - heading) * Math.Min(1f, Simulation.Dt * turn));

        /// <summary>The heading drawn between two ticks: <paramref name="alpha"/> of the way from <paramref name="previous"/> to <paramref name="heading"/>, the short way round.</summary>
        public static float Blend(float previous, float heading, float alpha) => previous + Wrap(heading - previous) * alpha;
    }
}
