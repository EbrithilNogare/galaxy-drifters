using System.Collections.Generic;
using GD.Features.Map.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>Where the plate of a system stands: beside its star, on the side and at the height that cover the fewest other stars, names and flags and nothing of the keys (<see cref="PlacePlate"/>), and on a low stage (a phone) in a column of its own
    /// right of its galaxy; then it is drawn, tied to the star's hexagon by a thin line with a corner, and the names of the other stars it touches are taken away.</summary>
    public sealed partial class MapScreen
    {
        /// <summary>The corner square at the bottom right that the web page's fullscreen key covers: nothing of ours goes there.</summary>
        float Clear => big ? 72 : 44;

        void PlacePlate(int s, List<Piece> list)
        {
            var star = starWhere[s];
            float gap = big ? 3 : 4, maxW = PlateMaxWidth;
            var half = hexR * .866f;   // half of the picked star's hexagon
            float away = Mathf.Max(big ? 30 : 46, half + (big ? 18 : 14)), top = 8;
            Flow(list, maxW, gap, out var bw, out var bh);
            var head = list[0];
            var forbidden = ForbiddenRects();
            float bestScore = float.MaxValue, bestX = 0, bestY = 0;
            var bestRight = true;
            if (Low)
            {
                bestX = MapGeometry.PlateColumn(W, H, Keys).X;
                bestY = Mathf.Clamp(star.y - head.H / 2f, top, Mathf.Max(top, H - 8 - bh));
            }
            else foreach (var right in new[] { true, false })
            {
                var x = Mathf.Clamp(right ? star.x + away : star.x - away - bw, 6, W - 6 - bw);
                foreach (var dy in new[] { -head.H / 2f, -bh + head.H / 2f, -bh / 2f, -head.H / 2f - 50, 24f, -bh - 24 })
                {
                    var y = Mathf.Clamp(star.y + dy, top, H - 10 - bh);
                    var score = Score(list, s, x, y, forbidden, right, bw) + Mathf.Abs(y - (star.y - head.H / 2f)) * .02f + Mathf.Abs(x - (right ? star.x + away : star.x - away - bw)) * .05f;
                    if (score >= bestScore) continue;
                    bestScore = score; bestX = x; bestY = y; bestRight = right;
                }
            }
            if (!bestRight) RightAlign(list, bw);
            var off = Mathf.Abs(star.y - hexY);
            tie = Kit.Rect("Tie", clip, -1, -1, W, H);   // on the stage (the clip is one unit in), moving with the canvas under it
            Leader(star, off <= hexR / 2f ? half : 1.732f * (hexR - off), bestRight ? bestX : bestX + bw, bestY + head.H / 2f, bestRight);
            var root = Kit.Rect("Plate of " + plan.Systems[s].Id, tie, bestX, bestY, bw, bh);
            foreach (var p in list) p.Draw(root, p);
            foreach (var word in words)
            {
                if (word.System == s || !word.Shown) continue;   // its own name stays, inside the hexagon
                var rect = word.Rect;
                var r = new Rect(rect.x - 4, rect.y - 3, rect.width + 8, rect.height + 6);
                foreach (var p in list) if (r.Overlaps(new Rect(bestX + p.X, bestY + p.Y, p.W, p.H))) { word.Covered = true; word.Show(FarOut); break; }
            }
        }

        /// <summary>Puts the pieces in rows no wider than <paramref name="maxW"/>, left to right then down; a piece of its own (the head, the keys) has a row to itself.</summary>
        static void Flow(List<Piece> list, float maxW, float gap, out float width, out float height)
        {
            float x = 0, y = 0, rowH = 0;
            width = 0;
            foreach (var p in list)
            {
                if (x > 0 && (p.Own || x + p.W > maxW)) { x = 0; y += rowH + gap; rowH = 0; }
                p.X = x; p.Y = y;
                x += p.W + gap;
                rowH = Mathf.Max(rowH, p.H);
                width = Mathf.Max(width, p.X + p.W);
                if (p.Own) x = maxW + 1;
            }
            height = y + rowH;
        }

        /// <summary>The rows end at the same edge (the plate on the left of its star).</summary>
        static void RightAlign(List<Piece> list, float bw)
        {
            for (var i = 0; i < list.Count;)
            {
                int j = i;
                float right = 0;
                while (j < list.Count && Mathf.Approximately(list[j].Y, list[i].Y)) { right = Mathf.Max(right, list[j].X + list[j].W); j++; }
                for (var k = i; k < j; k++) list[k].X += bw - right;
                i = j;
            }
        }

        /// <summary>What the plate must not cover: the level keys, the corner the web page's fullscreen key takes, the picked star with its hexagon.</summary>
        List<Rect> ForbiddenRects()
        {
            var list = new List<Rect> { new Rect(W - Keys - 18, 0, Keys + 18, 14 + 2 * (Keys + 8) + 4), new Rect(W - Clear, H - Clear, Clear, Clear) };
            var star = starWhere[st.SystemPicked];
            list.Add(new Rect(star.x - hexR * .866f, hexY - hexR, hexR * 1.732f, 2f * hexR));   // the picked star, its name and the hexagon round them
            return list;
        }

        /// <summary>How bad a place is: much for a key covered, some for each star and flag under a piece, a little for each name; less is better.</summary>
        float Score(List<Piece> list, int s, float x, float y, List<Rect> forbidden, bool right, float bw)
        {
            float score = 0;
            var star = starWhere[s];
            foreach (var p in list)
            {
                var px = right ? x + p.X : x + p.X + (bw - RowRight(list, p));   // the rows of a plate on the left end at its edge
                var r = new Rect(px, y + p.Y, p.W, p.H);
                foreach (var f in forbidden) if (r.Overlaps(f)) score += 1000;
                var wide = new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16);
                if (wide.Contains(star)) score += 5000;
                for (var q = 0; q < starWhere.Length; q++)
                    if (q != s && wide.Contains(starWhere[q])) score += 250;
                foreach (var f in flagRects) if (r.Overlaps(f)) score += 8;
                foreach (var word in words) if (word.System != s && word.Shown && r.Overlaps(word.Rect)) score += 1.5f;
            }
            return score;
        }

        static float RowRight(List<Piece> list, Piece of)
        {
            float right = 0;
            foreach (var p in list) if (Mathf.Approximately(p.Y, of.Y)) right = Mathf.Max(right, p.X + p.W);
            return right;
        }

        /// <summary>A thin line of the plate's orange from the star's hexagon (<paramref name="edge"/> beside the star) to the head of the plate, with a corner when the plate is not level with it.</summary>
        void Leader(Vector2 star, float edge, float plateX, float plateY, bool right)
        {
            var colour = Palette.A(Palette.Chosen, .85f);
            float line = big ? 3 : 2, start = star.x + (right ? edge : -edge), corner = plateX + (right ? -1 : 1) * (big ? 14 : 10);
            void Bar(float x0, float y0, float x1, float y1)
            {
                var horizontal = Mathf.Approximately(y0, y1);
                var rect = horizontal ? Kit.Rect("Leader", tie, Mathf.Min(x0, x1), y0 - line / 2f, Mathf.Abs(x1 - x0), line) : Kit.Rect("Leader", tie, x0 - line / 2f, Mathf.Min(y0, y1), line, Mathf.Abs(y1 - y0));
                var img = rect.gameObject.AddComponent<Image>();
                img.color = colour; img.raycastTarget = false;
            }
            Bar(start, star.y, corner, star.y);
            if (Mathf.Abs(plateY - star.y) > 1f) Bar(corner, star.y, corner, plateY);
            Bar(corner, plateY, plateX, plateY);
        }
    }
}
