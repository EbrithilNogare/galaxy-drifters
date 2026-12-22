using System;

namespace GD.Core.Sim
{
    /// <summary>The mouse wheel and the trackpad as zoom (data/camera.json). The Input System gives one unit a notch (its default, every platform; the web build divides by
    /// the size of a usual step, so there a trackpad's events are about one each too); with the platform's own range kept it gives 120 a notch. A budget of notches
    /// (<c>wheelBurst</c>, refilled <c>wheelRate</c> a second) keeps a stream of such events in hand. <c>notches</c> lead from the furthest zoom to the closest,
    /// whatever ship is flown, and the camera glides there in <c>settle</c> seconds.</summary>
    public sealed class ZoomWheel
    {
        /// <summary>One notch in the platform's own range, and the least value read as that range.</summary>
        public const float RawTick = 120f, RawFrom = 60f;

        float budget = float.MaxValue;

        /// <summary>A scroll value in notches, up (closer) positive.</summary>
        public static float Notches(float scroll) => Math.Abs(scroll) >= RawFrom ? scroll / RawTick : scroll;

        /// <summary>What of this frame's scroll counts, in notches: <paramref name="seconds"/> since the frame before.</summary>
        public float Take(float scroll, float seconds, CameraTuning t)
        {
            budget = Math.Min(t.WheelBurst, budget + t.WheelRate * seconds);
            var notches = Notches(scroll);
            var taken = Math.Min(Math.Abs(notches), budget);
            budget -= taken;
            return notches < 0f ? -taken : taken;
        }

        /// <summary>The zoom wanted after that many notches (positive: closer), between the limits.</summary>
        public static float Step(float want, float notches, float min, float max, CameraTuning t)
        {
            if (!(max > min)) return max;
            var next = want * (float)Math.Exp(-notches * Math.Log(max / min) / t.Notches);
            return Math.Min(max, Math.Max(min, next));
        }

        /// <summary>One frame of the way from <paramref name="zoom"/> to <paramref name="want"/>: the same share of the remaining way each second, 95 % of it after <c>settle</c> seconds.</summary>
        public static float Glide(float zoom, float want, float seconds, CameraTuning t)
        {
            var next = zoom * (float)Math.Pow(want / zoom, 1 - Math.Exp(-3f * seconds / t.Settle));
            return Math.Abs(next - want) < 1e-3f * want ? want : next;
        }
    }
}
