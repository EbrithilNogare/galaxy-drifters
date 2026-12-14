using System.Collections.Generic;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Achievements 06-10: inside today's design system.</summary>
    public static partial class AchR4
    {
        static string CounterName(string c) => c switch
        {
            "rocks" => "Rocks picked up", "minerals" => "Minerals carried", "deaths" => "Wake-ups", "kills" => "Ships destroyed", "bosses" => "Bosses", "ships" => "Ships owned", "m4" => "M4 modules",
            "earned" => "Lode earned", "jumps" => "Jumps", "galaxies" => "Galaxies", "contracts" => "Contracts", "learned" => "History lines", "paints" => "Paints", "chapters" => "Chapters", _ => c,
        };

        /// <summary>06: one rail per counter, every goal of it a stop on the rail (log scale): 1, 1 000, 20 000 rocks are one road, not three cards.</summary>
        static void TierRails(RectTransform c, float W, float H)
        {
            var rails = new List<(string counter, List<A> list)>();
            foreach (var a in All) { var r = rails.Find(x => x.counter == a.counter); if (r.list == null) rails.Add((a.counter, new List<A> { a })); else r.list.Add(a); }
            float rh = (H - 4) / rails.Count, lx = 150, rw = W - lx - 150;
            for (var i = 0; i < rails.Count; i++)
            {
                var (counter, list) = rails[i]; var y = 4 + i * rh + rh / 2f; var col = KindColour(list[0].kind);
                Kit.Text(c, CounterName(counter), 0, y - 4, Palette.Normal, 1);
                var top = 0; foreach (var a in list) top = Mathf.Max(top, a.goal);
                float Pos(float n) => lx + rw * Mathf.Clamp01(Mathf.Log10(1f + n) / Mathf.Log10(1f + top));
                Kit.Card(c, lx, y - 1, rw, 3, 1, new FrameStyle(Palette.A(col, .25f), Palette.A(col, .25f)));
                var now = Pos(list[0].count);
                if (now > lx) { Kit.Glow(c, lx, y - 1, now - lx, 3, 1, Palette.A(col, .4f), 3); Kit.Card(c, lx, y - 1, now - lx, 3, 1, new FrameStyle(col, col)); }
                foreach (var a in list) { Medal(c, a, Pos(a.goal), y, 26); Kit.Text(c, Num(a.goal), Pos(a.goal) + 16, y - 4, a.Got ? Palette.GoldText : Palette.Dim, 1); }
                Kit.Text(c, Num(list[0].count), W, y - 4, Palette.Text, 1, 1);
            }
        }

        /// <summary>07: six kind dials on top (the hexagon gauge of the level badge), the chosen kind's achievements as wide rows under them.</summary>
        static void KindDials(RectTransform c, float W, float H)
        {
            float step = W / 6f;
            for (var k = 0; k < Kinds.Length; k++)
            {
                var kind = Kinds[k]; var col = Palette.Hex(kind.color); var list = Of(kind.id);
                float got = 0, share = 0; foreach (var a in list) { if (a.Got) got++; share += a.Share; }
                share /= list.Count;
                float cx = step * (k + .5f), cy = 62; const int h = 104; var w = Frames.HexWidth(h);
                var on = k == 0;
                Img(c, Frames.Hex(h, on ? FrameStyle.Lit : FrameStyle.Key), cx - w / 2f, cy - h / 2f, w, h, Color.white);
                var ring = Img(c, Frames.HexRing(h, 2.5f), cx - w / 2f, cy - h / 2f, w, h, col, UnityEngine.UI.Image.Type.Filled);
                ring.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360; ring.fillOrigin = 2; ring.fillAmount = share;
                Kit.Text(c, Mathf.RoundToInt(share * 100) + "%", cx, cy - 10, Palette.Ink, 2, .5f, on ? TextLook.Glow : TextLook.Plain);
                Kit.Text(c, got + "/" + list.Count, cx, cy + 14, Palette.Dim, 1, .5f);
                Kit.Text(c, kind.name, cx, cy + h / 2f + 10, col, 1.2f, .5f);
            }
            var y = 160f;
            foreach (var a in Of(Kinds[0].id))
            {
                var row = Kit.Card(c, 0, y, W, 70, 6, a.Got ? FrameStyle.Tint(Palette.Gold, .6f, .12f) : FrameStyle.Glass).transform;
                Medal(row, a, 40, 35, 56);
                Kit.Text(row, a.name, 84, 16, a.Got ? Palette.GoldText : Palette.Ink, 2);
                Kit.Text(row, a.text, 84, 44, Palette.Dim, 1);
                if (!a.Got) { Bar(row, W * .5f, 30, W * .36f, 10, a.Share, KindColour(a.kind)); Kit.Text(row, Progress(a), W - 16, 28, Palette.Text, 1.4f, 1); }
                else Kit.Text(row, "Earned", W - 16, 28, Palette.Gold, 1.4f, 1);
                y += 78;
            }
        }

        /// <summary>08: every achievement as one of the HUD's stat rows (icon, slanted bar, numbers inside) under its kind: dense, and the HUD already taught it.</summary>
        static void StatRows(RectTransform c, float W, float H)
        {
            float colW = (W - 24) / 2f, y0 = 0;
            var y = new[] { y0, y0 };
            for (var k = 0; k < Kinds.Length; k++)
            {
                var kind = Kinds[k]; var col = Palette.Hex(kind.color); var side = k < 3 ? 0 : 1; float x = side * (colW + 24);
                Kit.Text(c, kind.name, x, y[side] + 4, col, 1.2f);
                y[side] += 20;
                foreach (var a in Of(kind.id))
                {
                    Kit.Text(c, a.name, x, y[side] + 8, a.Got ? Palette.GoldText : Palette.Normal, 1);
                    var row = Kit.StatRow(c, x + 160, y[side], (int)(colW - 160), 22, 16, Icon(a), a.Got ? Palette.Gold : Tint(a), 1, 50);
                    row.Set(Mathf.Min(a.count, a.goal), a.goal, 0f);
                    y[side] += 26;
                }
                y[side] += 10;
            }
        }

        /// <summary>09: today's honeycomb untangled: one small cluster per kind, its name on it, the cells big enough for a picture.</summary>
        static void HiveClusters(RectTransform c, float W, float H)
        {
            var offs = new[] { new Vector2(0, 0), new Vector2(0, -1), new Vector2(.866f, -.5f), new Vector2(.866f, .5f), new Vector2(0, 1), new Vector2(-.866f, .5f) };
            float cw = W / 3f, chh = (H - 70) / 2f; const float h = 68;
            A pick = Near()[0];
            for (var k = 0; k < Kinds.Length; k++)
            {
                var kind = Kinds[k]; var col = Palette.Hex(kind.color); var list = Of(kind.id);
                float cx = cw * (k % 3 + .5f), cy = chh * (k / 3 + .5f);
                for (var i = 0; i < 6; i++)
                {
                    var p = new Vector2(cx, cy) + offs[i] * h * .95f;
                    if (i < list.Count) Medal(c, list[i], p.x, p.y, h, false, list[i] == pick);
                    else Img(c, Frames.Hex((int)h, new FrameStyle(Palette.A(col, .18f), Palette.A(col, .05f))), p.x - Frames.HexWidth(h) / 2f, p.y - h / 2f, Frames.HexWidth(h), h, Color.white);
                }
                var got = 0; foreach (var a in list) if (a.Got) got++;
                Kit.Text(c, kind.name, cx - 120, cy - 8, col, 1.2f, .5f);
                Kit.Text(c, got + "/" + list.Count, cx - 120, cy + 8, Palette.Dim, 1, .5f);
            }
            var d = Kit.Card(c, 0, H - 60, W, 60, 6, FrameStyle.Glass).transform;
            Medal(d, pick, 36, 30, 46);
            Kit.Text(d, pick.name, 70, 14, Palette.Ink, 1.4f);
            Kit.Text(d, pick.text, 70, 36, Palette.Dim, 1);
            Bar(d, W * .45f, 24, W * .4f, 10, pick.Share, KindColour(pick.kind));
            Kit.Text(d, Progress(pick), W - 16, 22, Palette.Text, 1.2f, 1);
        }

        /// <summary>10: what you did as a line through your play time; what is still open sorted by how close it is.</summary>
        static void Timeline(RectTransform c, float W, float H)
        {
            Kit.Text(c, "Your story so far", 0, 4, Palette.Label, 1);
            var got = new List<A>(); foreach (var a in All) if (a.Got) got.Add(a);
            float y = 92, x0 = 40, x1 = W - 40;
            Kit.Card(c, x0, y - 1, x1 - x0, 2, 1, new FrameStyle(Palette.A(Palette.Holo, .5f), Palette.A(Palette.Holo, .5f)));
            var when = new[] { "0 h 04", "0 h 31", "1 h 12", "2 h 40", "3 h 05" };
            for (var i = 0; i < got.Count; i++)
            {
                var x = Mathf.Lerp(x0 + 40, x1 - 40, i / (float)(got.Count - 1));
                Medal(c, got[i], x, y, 62);
                Kit.Text(c, got[i].name, x, y + 42, Palette.GoldText, 1, .5f);
                Kit.Text(c, when[i % when.Length], x, y - 52, Palette.Dim, 1, .5f);
            }
            Kit.Text(c, "Now: 3 h 22 played", x1, y - 78, Palette.Holo, 1, 1);
            Kit.Text(c, "Still open, closest first", 0, 172, Palette.Label, 1);
            Kit.Rule(c, 0, 186, W, .2f);
            var open = new List<A>(); foreach (var a in All) if (!a.Got) open.Add(a);
            open.Sort((u, v) => v.Share.CompareTo(u.Share));
            float cw = (W - 16) / 3f;
            for (var i = 0; i < open.Count; i++)
            {
                float x = (i % 3) * (cw + 8), yy = 196 + (i / 3) * 52;
                var row = Kit.Card(c, x, yy, cw, 46, 4, i < 3 ? FrameStyle.Tint(Palette.Chosen, .7f, .1f) : FrameStyle.Row).transform;
                Medal(row, open[i], 24, 23, 36);
                Kit.Text(row, open[i].name, 48, 9, Palette.Ink, 1);
                Bar(row, 48, 28, cw - 140, 6, open[i].Share, KindColour(open[i].kind));
                Kit.Text(row, Progress(open[i]), cw - 8, 25, Palette.Text, 1, 1);
            }
        }
    }
}
