using UnityEngine;

namespace GD.Features.Intro.View
{
    /// <summary>The film's timing: every move is a function of the shot's time alone, so a picture of a moment is always the same.</summary>
    static class FilmTime
    {
        /// <summary>A move that starts and ends softly but never stands still (a hard cut lands on a moving picture).</summary>
        public static float Ease(float t) => Mathf.Lerp(t, t * t * (3f - 2f * t), .6f);

        /// <summary>How far through the span (null: the whole shot) the time is, 0 to 1, <paramref name="late"/> seconds later than it says.</summary>
        public static float Through(float[] span, float seconds, float time, float late = 0f)
        {
            float a = span != null ? span[0] : 0f, b = span != null ? span[1] : seconds;
            return b > a ? Mathf.Clamp01((time - a - late) / (b - a)) : 1f;
        }

        public static bool Within(float[] span, float time) => span == null || (time >= span[0] && time <= span[1]);

        public static Vector3 Place(float[] v) => new Vector3(v[0], v[1], v[2]);

        public static Color Colour(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : Color.white;

        /// <summary>A number from 0 to 1 that depends only on its three keys.</summary>
        public static float Chance(int a, int b, int c = 0)
        {
            unchecked
            {
                var h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }
    }
}
