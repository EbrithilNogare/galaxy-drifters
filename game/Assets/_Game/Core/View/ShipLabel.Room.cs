using UnityEngine;

namespace GD.Core.View
{
    /// <summary>Where ships fly close, one ship's label stands on a neighbour's hull or across its words: that label turns faint, by how far in it stands. Of two labels in each other's way only one gives way: the one that stands on the other's ship,
    /// else the farther ship's; never the focused ship's (the one with bars) or one with the alert mark. Every label there is counts, whichever feature owns it, and so does the player's own ship. Nothing moves and nothing is made each frame.</summary>
    public sealed partial class ShipLabel
    {
        /// <summary>How solid a label is that stands well inside another ship or its words.</summary>
        public const float Faint = .25f;
        const float HullShare = .8f;   // a hull's reach is its farthest corner: this much of it is the ship
        const float Deep = .35f;      // a label this far into the hull (a share of its radius) is as faint as it gets

        CanvasGroup room;
        Rect words;       // where this label and its ship are seen this frame (<see cref="Seen"/>'s measure)
        Vector2 hull;
        float hullSize, depth;

        /// <summary>How solid the label is now (1: nothing under it).</summary>
        public float Solid => room.alpha;

        /// <summary>After the label is placed: where its words are seen, and its ship (<paramref name="ship"/> its middle, <paramref name="radius"/> its reach).</summary>
        internal void Note(Camera cam, Vector3 ship, float radius)
        {
            words = Box(cam);
            hull = Seen(cam, ship);
            hullSize = Seen(cam, ship + cam.transform.right * (radius * HullShare)).x - hull.x;
            depth = Vector3.Dot(ship - cam.transform.position, cam.transform.forward);
        }

        /// <summary>The player's own ship as it is seen this frame, which has no label of its own (<see cref="ShipLabels.Own"/>); size 0: none.</summary>
        static Vector2 ownHull;
        static float ownSize;

        internal static void Own(Camera cam, Vector3 ship, float radius)
        {
            ownHull = Seen(cam, ship);
            ownSize = radius > 0f ? Seen(cam, ship + cam.transform.right * (radius * HullShare)).x - ownHull.x : 0f;
        }

        internal static void NoOwn() => ownSize = 0f;

        internal void GiveWay()
        {
            var most = Spared || (ownHull - hull).sqrMagnitude < 1e-6f ? 0f : OnHull(words, ownHull, ownSize);   // nobody's name on your own ship
            for (var i = 0; i < live.Count && !Spared; i++)
            {
                var o = live[i];
                if (o == this || !o.go || !o.go.activeInHierarchy || (o.hull - hull).sqrMagnitude < 1e-6f) continue;   // itself, or a second label of the same ship
                float mine = OnHull(words, o.hull, o.hullSize), theirs = OnHull(o.words, hull, hullSize);
                var yields = o.Spared || (mine > 0f == theirs > 0f ? depth > o.depth || depth == o.depth && hull.x > o.hull.x : mine > 0f);
                if (yields) most = Mathf.Max(most, mine, OnWords(words, o.words));
            }
            room.alpha = Mathf.Lerp(1f, Faint, most);
        }

        bool Spared => barsOn || alertOn;

        /// <summary>0 while the words are off the hull (a disc), 1 once they reach <see cref="Deep"/> into it.</summary>
        static float OnHull(Rect words, Vector2 middle, float radius)
        {
            var dx = Mathf.Max(words.xMin - middle.x, middle.x - words.xMax, 0f);
            var dy = Mathf.Max(words.yMin - middle.y, middle.y - words.yMax, 0f);
            return radius > 0f ? Mathf.Clamp01((radius - Mathf.Sqrt(dx * dx + dy * dy)) / (radius * Deep)) : 0f;
        }

        /// <summary>0 while the two do not cross, 1 once they cross by two fifths of this label's height.</summary>
        static float OnWords(Rect words, Rect other)
        {
            var w = Mathf.Min(words.xMax, other.xMax) - Mathf.Max(words.xMin, other.xMin);
            var h = Mathf.Min(words.yMax, other.yMax) - Mathf.Max(words.yMin, other.yMin);
            return w > 0f && h > 0f && words.height > 0f ? Mathf.Clamp01(Mathf.Min(w, h) / (words.height * .4f)) : 0f;
        }
    }
}
