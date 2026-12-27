using System;

namespace GD.Features.Jump.Sim
{
    /// <summary>The flight between two systems as numbers of its time (seconds, 0 to <see cref="Seconds"/>): it speeds up, flies flat out, and slows down as it sped up. The first half is flown out of the old system, the second into the new one
    /// (<see cref="Half"/>: there the game is built again). A picture of it (JumpFlight) is a pure function of these, so the second half goes on where the first stopped.</summary>
    public readonly struct JumpPath
    {
        /// <summary>Cells a second flat out, and how sharply the speed bends (the bigger, the later the push comes).</summary>
        public const float Fastest = 900f;
        const double Bend = 4.2;

        /// <summary>The whole flight, its speeding up and its slowing down.</summary>
        public float Seconds { get; }
        public float Up { get; }
        public float Down { get; }
        public float Half => Seconds / 2f;
        /// <summary>When it begins to slow down.</summary>
        public float Brake => Seconds - Down;
        /// <summary>All the way, in cells.</summary>
        public float Length => Way(Seconds);

        public JumpPath(float seconds, float up, float down) { Seconds = seconds; Up = up; Down = down; }

        /// <summary>The speed as a share of the fastest.</summary>
        public float Speed(float t) => (float)(t < Up ? Ramp(t / Up) : t < Brake ? 1.0 : Ramp((Seconds - t) / Down));

        /// <summary>The cells flown by then.</summary>
        public float Way(float t)
        {
            t = Math.Max(0f, Math.Min(Seconds, t));
            var way = t < Up ? Up * Sum(t / Up) : Up * Sum(1.0) + (Math.Min(t, Brake) - Up);
            if (t > Brake) way += Down * (Sum(1.0) - Sum((Seconds - t) / Down));
            return (float)(way * Fastest);
        }

        static double Ramp(double x) => (Math.Exp(Bend * Math.Max(0.0, Math.Min(1.0, x))) - 1.0) / (Math.Exp(Bend) - 1.0);
        /// <summary>The ramp's area from 0 to x.</summary>
        static double Sum(double x) => ((Math.Exp(Bend * x) - 1.0) / Bend - x) / (Math.Exp(Bend) - 1.0);

        /// <summary>How far the camera has risen, 0 to 1: up while it speeds up, down again before it stands.</summary>
        public float Rise(float t) => Smooth((t - .13f * Up) / (.93f * Up)) * (1f - Smooth((t - Brake + .1f * Down) / (1.03f * Down)));

        /// <summary>How far the ship runs ahead of the camera, -1 (it falls back as it brakes) to 1.</summary>
        public float Lean(float t) => Smooth(t / (.3f * Up)) * (1f - Smooth((t - .73f * Up) / (.53f * Up))) - Smooth((t - Brake) / (.33f * Down)) * (1f - Smooth((t - Seconds + .47f * Down) / (.47f * Down)));

        /// <summary>How dark the two systems are drawn, 0 to 1: the old one goes out in the first third of the flight, black in the middle (the next one is built at the half), the new one comes out of it in the last third.</summary>
        public float Dark(float t) => Smooth(Math.Min(t, Seconds - t) / (Seconds / 3f));

        public static float Smooth(float x) { x = Math.Max(0f, Math.Min(1f, x)); return x * x * (3f - 2f * x); }
    }
}
