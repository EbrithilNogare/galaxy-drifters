using GD.Core.View;
using UnityEngine;

namespace GD.Features.Sol.View
{
    /// <summary>The way of a ship between the bottom of the shaft and the place where the Sim has it: straight up through the middle of the opening, then over to its place as soon as its hull is clear of the deck.
    /// A ship that sinks goes the same way back.</summary>
    public static class HatchPath
    {
        /// <summary>A place farther from the opening than this (cells) is flown to nose first.</summary>
        const float Near = 8f;
        /// <summary>The share of the height above the deck from which on it leaves the middle of the opening.</summary>
        const float Clear = .3f;

        /// <summary>How far up it is, 0 in the shaft to 1 at its height, when <paramref name="u"/> of the climb is over: quickly off the floor, softly to its place.</summary>
        public static float Height(float u)
        {
            u = Mathf.Clamp01(u);
            return HatchRipple.Smooth(1f - Mathf.Pow(1f - u, 1.5f));
        }

        /// <summary>Where the ship is drawn.</summary>
        /// <param name="hole">The middle of the opening, on the deck.</param>
        /// <param name="place">Where it stands when it is up.</param>
        /// <param name="deep">How far under the deck it starts (cells).</param>
        public static Vector3 At(Vector3 hole, Vector3 place, float deep, float u)
        {
            var over = Over(hole, place, deep, u);
            return new Vector3(Mathf.Lerp(hole.x, place.x, over), Mathf.Lerp(hole.y - deep, place.y, Height(u)), Mathf.Lerp(hole.z, place.z, over));
        }

        /// <summary>How far it is from the middle of the opening to its place, 0 to 1: it leaves when its hull is clear and has the rest of the climb for it.</summary>
        static float Over(Vector3 hole, Vector3 place, float deep, float u)
        {
            var above = place.y - hole.y;
            var clear = (deep + Clear * above) / (deep + above);
            var from = 1f - Mathf.Pow(.5f + Mathf.Sin(Mathf.Asin(1f - 2f * clear) / 3f), 2f / 3f);   // when Height reaches that
            return HatchRipple.Smooth((u - from) / (1f - from));
        }

        /// <summary>How the ship is turned on the way: as the Sim says, and nose first while it flies to a place away from the opening.</summary>
        public static Quaternion Turn(Vector3 hole, Vector3 place, float deep, float u, Quaternion turned)
        {
            var way = new Vector3(place.x - hole.x, 0f, place.z - hole.z);
            if (way.magnitude <= Near) return turned;
            return Quaternion.Slerp(SimSpace.Facing(Mathf.Atan2(way.z, way.x)), turned, HatchRipple.Smooth((Over(hole, place, deep, u) - .5f) * 2f));
        }
    }
}
