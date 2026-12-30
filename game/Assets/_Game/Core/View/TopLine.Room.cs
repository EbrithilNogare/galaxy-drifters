using System.Collections.Generic;
using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Where a line in its own row goes on a phone (TopLine.cs): clear of the status panel and the lines under it, the menu keys, the map and the lines ranked above it. It stays in its row while there is
    /// room: in the middle, made a little smaller if that is enough,
    /// or else moved sideways only as far as needed; where neither does, it goes under what is in the way. The middle of the screen is the player's ship: no line lies on it. One that would have to go below the ship looks for room higher up first, beside the status panel.</summary>
    public sealed partial class TopLine
    {
        /// <summary>Units kept between a line and what it goes round, and from the screen's sides.</summary>
        const float Clear = 4f, Side = 8f;
        /// <summary>A line is made no smaller than this to stay higher up.</summary>
        const float Least = 1.25f;
        /// <summary>A line that stands lower than it could goes up again only when there is this much room to spare: a letter more or less does not move it back and forth.</summary>
        const float Slack = 24f;
        /// <summary>Half the square round the middle of the screen that is kept free for the ship, and the row a line looks from when its own has room only below the ship.</summary>
        const float Ship = 30f;
        const int Beside = 40;

        static int created;   // a number only: among equal ranks the line made first stands first
        readonly int born = created++;
        readonly List<Rect> around = new List<Rect>();
        float heldY = -1f;

        internal bool Before(TopLine other) => Holder && (rank > other.rank || rank == other.rank && born < other.born);

        /// <summary>The top, the middle and the size of a line <paramref name="wide"/> units long at size 1.</summary>
        (float y, float x, float size) Room(float wide, float full)
        {
            hud.TopBefore(this, around);
            var k = hud.TopScale / root.Scale;
            for (var i = 0; i < around.Count; i++) around[i] = new Rect(around[i].x * k, around[i].y * k, around[i].width * k, around[i].height * k);
            var ship = new Rect(root.Width / 2f - Ship, root.Height / 2f - Ship, Ship * 2f, Ship * 2f);
            around.Add(ship);
            var found = Down(Top, wide, full);
            if (found.y > ship.yMin && Top > Beside && Down(Beside, wide, full) is var higher && higher.y < ship.yMin) found = higher;
            heldY = found.y;
            return found;
        }

        /// <summary>The first row from there down that has room for the line.</summary>
        (float y, float x, float size) Down(float y, float wide, float full)
        {
            var high = PillHigh(full);
            while (true)
            {
                var spare = heldY >= 0f && y < heldY ? Slack : 0f;
                var (x, size) = Across(y, high, wide, full, spare);
                if (size >= Mathf.Min(Least, full)) return (y, x, size);
                var next = float.MaxValue;   // the next row down: under the nearest thing that ends below this one
                foreach (var r in around)
                {
                    var under = Mathf.Ceil(r.yMax + Clear);
                    if (under > y && under < next) next = under;
                }
                if (next == float.MaxValue) return (y, x, size);   // nothing left to go under
                y = next;
            }
        }

        /// <summary>The way across a row: the middle and the size of the line there (size 0: no room at all).</summary>
        (float x, float size) Across(float y, float high, float wide, float full, float spare)
        {
            float bestX = root.Width / 2f, bestSize = 0f, from = Side;
            while (from < root.Width - Side)
            {
                var to = root.Width - Side;
                var past = to;
                foreach (var r in around)
                {
                    if (r.yMax + Clear <= y || r.yMin - Clear >= y + high) continue;
                    float left = r.xMin - Clear, right = r.xMax + Clear;
                    if (right <= from || left >= to) continue;
                    to = Mathf.Max(from, left); past = right;
                }
                var middle = root.Width / 2f;
                var centred = Mathf.Min(full, (2f * Mathf.Min(middle - from, to - middle) - spare - 2f) / wide);
                if (centred >= Mathf.Min(Least, full)) return (middle, centred);
                var size = Mathf.Min(full, (to - from - spare - 2f) / wide);
                if (size > 0f)
                {
                    var half = (wide * size + 2f) / 2f;
                    var x = Mathf.Clamp(root.Width / 2f, from + half, to - half);
                    if (size > bestSize || size == bestSize && Mathf.Abs(x - root.Width / 2f) < Mathf.Abs(bestX - root.Width / 2f)) { bestSize = size; bestX = x; }
                }
                if (past <= from) break;
                from = past;
            }
            return (bestX, bestSize);
        }
    }
}
