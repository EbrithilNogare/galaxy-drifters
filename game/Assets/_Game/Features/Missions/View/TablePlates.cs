using System.Collections.Generic;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>Where a plate of the holo table stands (units of the picture, y down): near the thing it names, never over another plate, never off the picture, covering as little of the other things as it can.</summary>
    static class TablePlates
    {
        const float Gap = 7f;

        /// <param name="own">The room the named thing takes.</param>
        /// <param name="taken">The plates (and labels) already placed.</param>
        /// <param name="things">What stands on the table: covered only when there is no better place.</param>
        public static Rect Place(Vector2 picture, Vector2 size, Rect own, List<Rect> taken, List<Rect> things)
        {
            var best = new Rect(0, 0, size.x, size.y);
            var score = float.MaxValue;
            void Try(float x, float y)
            {
                var r = new Rect(Mathf.Round(Mathf.Clamp(x, 2f, Mathf.Max(2f, picture.x - size.x - 2f))), Mathf.Round(Mathf.Clamp(y, 2f, Mathf.Max(2f, picture.y - size.y - 2f))), size.x, size.y);
                foreach (var t in taken) if (Over(r, t, 2f) > 0f) return;
                var s = (r.center - own.center).magnitude + Over(r, own, 0f) * .5f;
                foreach (var t in things) s += Over(r, t, 0f) * .15f;
                if (s < score) { score = s; best = r; }
            }
            float cx = own.center.x - size.x / 2f, cy = own.center.y - size.y / 2f;
            for (var k = 1; k <= 3; k++)
            {
                var gap = Gap * k;
                float above = own.yMin - gap - size.y, below = own.yMax + gap, left = own.xMin - gap - size.x, right = own.xMax + gap;
                Try(cx, above);
                Try(own.center.x - size.x * .2f, above); Try(own.center.x - size.x * .8f, above);
                Try(right, cy); Try(left, cy);
                Try(cx, below);
                Try(right, above); Try(left, above); Try(right, below); Try(left, below);
            }
            if (score < float.MaxValue) return best;
            for (var y = 2f; y <= picture.y - size.y; y += 4f)   // all the near places are taken: the nearest free one anywhere
                for (var x = 2f; x <= picture.x - size.x; x += 8f)
                    Try(x, y);
            return best;
        }

        /// <summary>The area two rects share, each grown by <paramref name="margin"/>.</summary>
        static float Over(Rect a, Rect b, float margin)
        {
            var w = Mathf.Min(a.xMax, b.xMax + margin) - Mathf.Max(a.xMin, b.xMin - margin);
            var h = Mathf.Min(a.yMax, b.yMax + margin) - Mathf.Max(a.yMin, b.yMin - margin);
            return w > 0f && h > 0f ? w * h : 0f;
        }
    }
}
