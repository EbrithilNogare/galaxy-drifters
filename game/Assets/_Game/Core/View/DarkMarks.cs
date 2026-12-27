using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    public enum DarkKind
    {
        /// <summary>Rings run out from where something moves that nobody sees.</summary>
        Ripple,
        /// <summary>A light that shines through the darkness over it.</summary>
        Glow,
        /// <summary>The dark is thicker there: it hides what is under it.</summary>
        Shroud
    }

    /// <summary>Something that shows in the darkness of a dark system itself: where it is (its own place in the world, so it stays on the thing it belongs to), how far it spreads (cells), how strong it is (0 to 1), its velocity (cells a second, world x and z) and a number of its own that sets its rhythm.</summary>
    public struct DarkMark
    {
        public DarkKind Kind;
        public Vector3 At;
        public float Radius, Strength, Beat;
        public Vector2 Way;
        public Color Colour;
    }

    /// <summary>What the features want to show in the darkness (<see cref="ViewContext.Dark"/>). A feature clears and fills its own list every frame; whoever draws the short sight of a dark system draws them all, in the world and not on the glass: the shader finds each pixel's
    /// place on the mark's own plane. Neither knows the other; with no darkness nothing is drawn.</summary>
    public sealed class DarkMarks
    {
        /// <summary>The shader draws no more than this; the first ones win.</summary>
        public const int Most = 20;

        readonly Dictionary<object, List<DarkMark>> lists = new Dictionary<object, List<DarkMark>>();

        /// <summary>The list of one feature.</summary>
        public List<DarkMark> Of(object feature)
        {
            if (!lists.TryGetValue(feature, out var list)) lists[feature] = list = new List<DarkMark>();
            return list;
        }

        public void Drop(object feature) => lists.Remove(feature);

        /// <summary>Copies the marks into the shader's arrays; returns how many.</summary>
        public int Fill(Vector4[] at, Vector4[] way, Vector4[] tint)
        {
            var n = 0;
            foreach (var list in lists.Values)
                foreach (var m in list)
                {
                    if (n == Most) return n;
                    if (m.Strength <= .001f || m.Radius <= 0f) continue;
                    at[n] = new Vector4(m.At.x, m.At.y, m.At.z, m.Radius);
                    way[n] = new Vector4(m.Way.x, m.Way.y, m.Beat, (float)m.Kind);
                    tint[n] = new Vector4(m.Colour.r, m.Colour.g, m.Colour.b, m.Strength);
                    n++;
                }
            return n;
        }
    }
}
