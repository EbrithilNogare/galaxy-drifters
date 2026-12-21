using GD.Features.Map.View;
using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>System labels 06-10.</summary>
    public static partial class SysLabelR5
    {
        /// <summary>06 Pill stack: no panel at all; the map's own name stays, and under it one small pill per fact hangs in a column, each in its own colour (zone, each ore, richness, ships, station, jumps).</summary>
        static void PillStack(C c)
        {
            var p = c.P; float k = c.Ts, step = 17 * k, cx = c.S.x - 185 * k, bottom = c.S.y - 58 * k, y = bottom - step * 6, bw = 250 * k;
            LabMenuR5.Elbow(p, new Vector2(c.S.x, c.S.y - 12 * k), new Vector2(cx + bw / 2f, bottom - step / 2f), Palette.A(Palette.Chosen, .7f), false);
            LabMenuR5.Panel(p, cx - bw / 2f, y - 30 * k, bw, bottom - y + 34 * k, Glass, 6);   // one solid backing: no star or link shows between the pills
            T(c, p, c.F.Name.ToUpperInvariant(), cx, y - 22 * k, Palette.ChosenText, 1.6f, .5f, TextLook.Rim);
            void Pill(string text, Color32 col) { Kit.Banner(p, text, cx, y, col, k * .9f); y += step; }
            Pill(c.F.Zone + ": " + c.F.Rule, c.F.ZoneColour);
            Pill(c.F.Star + ", " + c.F.Kind, Palette.Menu);
            foreach (var (n, col) in c.F.Ores) Pill(n, Color32.Lerp(col, Palette.White, .45f));
            Pill("Rocks pay " + c.F.RichText, Palette.Gold);
            Pill(ShipsLine(c.F) + "  ·  " + c.F.Station, Palette.Text);
        }

        /// <summary>07 Gauge card: a small card above the star that says how the place feels in three slanted bars (danger from the zone, how rich, how busy) over the plain facts.</summary>
        static void GaugeCard(C c)
        {
            var p = c.P; float k = c.Ts, w = 220 * k, h = 106 * k, right = c.S.x; foreach (var (_, at) in c.Near) right = Mathf.Max(right, at.x);
            float x = right + 70 * k, y = c.S.y - h + 20 * k;
            LabMenuR5.HLine(p, c.S.x + 16 * k, x, c.S.y + 2 * k, Palette.A(Palette.Chosen, .8f));
            LabMenuR5.Panel(p, x, y, w, h, Glass, 6);
            Kit.Brackets(p, x - 2, y - 2, (int)w + 4, (int)h + 4, (int)(8 * k), Palette.A(Palette.Chosen, .9f));
            T(c, p, c.F.Name.ToUpperInvariant(), x + 10 * k, y + 10 * k, Palette.ChosenText, 1.5f);
            T(c, p, c.F.Star, x + w - 10 * k, y + 12 * k, Palette.Dim, .9f, 1);
            float by = y + 30 * k, lx = x + 10 * k, bx = x + 70 * k, bw = w - 80 * k;
            void Gauge(string name, float share, Color32 col, string value)
            {
                T(c, p, name, lx, by + 1, Palette.Label, .9f);
                LabMenuR5.Bar(p, bx, by, bw, 9 * k, share, col);
                T(c, p, value, bx + 5 * k, by + 1 * k, Palette.Text, .8f, 0, TextLook.Rim);
                by += 14 * k;
            }
            Gauge("Danger", .5f, c.F.ZoneColour, c.F.Zone);
            Gauge("Rich", (c.F.Rich - .5f) / 1.5f, Palette.Gold, c.F.RichText);
            Gauge("Busy", Mathf.Clamp01(c.F.Ships / 10f), Palette.Holo, ShipsLine(c.F));
            OreDots(c, p, lx, by + 2 * k, .9f);
            T(c, p, c.F.Station, lx, by + 15 * k, Palette.Dim, .9f);
            T(c, p, JumpsLine(c), x + w - 10 * k, by + 15 * k, Palette.Holo, .9f, 1);
        }

        /// <summary>08 Hex flower: six small hexagons round the star (the map's own shape), one fact in each: the zone, both ores, richness, ships, the station; the name over them.</summary>
        static void HexFlower(C c)
        {
            var p = c.P; float k = c.Ts, r = 40 * k; int hh = (int)(28 * k); var hw = Frames.HexWidth(hh);
            var o = new Vector2(c.S.x - 165 * k, c.S.y - 112 * k);   // the flower stands in the empty sky up and left of the star, tied to it by a line
            LabMenuR5.Elbow(p, new Vector2(c.S.x, c.S.y - 12 * k), new Vector2(o.x + Mathf.Cos(60 * Mathf.Deg2Rad) * r, o.y + Mathf.Sin(60 * Mathf.Deg2Rad) * r + hh / 2f), Palette.A(Palette.Chosen, .7f), false);   // into the lowest hex from below, under its words
            (string icon, string text, Color32 col)[] facts =
            {
                ("Shield", c.F.Zone, c.F.ZoneColour), ("Ore", c.F.Ores[0].name, Color32.Lerp(c.F.Ores[0].colour, Palette.White, .3f)), ("Ore", c.F.Ores[1].name, Color32.Lerp(c.F.Ores[1].colour, Palette.White, .45f)),
                ("Lode", c.F.RichText, Palette.Gold), ("Fit", ShipsLine(c.F), Palette.Text), ("Garage", c.F.Station, Palette.Text),
            };
            for (var i = 0; i < 6; i++)
            {
                var a = (-90 + 60 * i + 30) * Mathf.Deg2Rad;
                float hx = o.x + Mathf.Cos(a) * r, hy = o.y + Mathf.Sin(a) * r;
                var f = facts[i];
                LabMenuR5.Img(p, Frames.Hex(hh, new FrameStyle(Palette.A(f.col, .8f), Palette.Hex("#06161ef0"))), hx - hw / 2f, hy - hh / 2f, hw, hh, Color.white);
                var ic = Kit.Icon(p, f.icon, hx, hy, hh / 40f); if (f.icon != "Lode") ic.color = f.col;
                var right = Mathf.Cos(a) > 0;
                T(c, p, f.text, hx + (right ? 1 : -1) * (hw / 2f + 5 * k), hy - 3.5f * k, f.col, .9f, right ? 0 : 1, TextLook.Rim);
            }
            T(c, p, c.F.Name.ToUpperInvariant(), o.x, o.y - r - hh / 2f - 22 * k, Palette.ChosenText, 1.6f, .5f, TextLook.Rim);
            T(c, p, c.F.Kind + "  ·  " + JumpsLine(c), o.x, o.y - r - hh / 2f - 8 * k, Palette.Dim, .9f, .5f, TextLook.Rim);
            LabMenuR5.Dot(p, o.x, o.y, 6 * k, Palette.Chosen);
        }

        /// <summary>09 Bottom ribbon: the facts in one row of columns along the bottom of the map, tied to the star by one straight line up from the ribbon.</summary>
        static void BottomRibbon(C c)
        {
            var p = c.P; float k = c.Ts, h = 44 * k, x = 16, y = c.H - h - 8, w = c.W - 32 - 48;
            LabMenuR5.VLine(p, c.S.x, c.S.y + 12 * k, y, Palette.A(Palette.Chosen, .7f));
            var ribbon = LabMenuR5.Panel(p, x, y, w, h, Glass, 6);
            LabMenuR5.Fill(p, c.S.x - 5 * k, y - 2, 10 * k, 3, Palette.Chosen);
            float cx = x + 14 * k, ty = y + 9 * k;
            void Col(string head, string a, Color32 col, float width)
            {
                T(c, p, head, cx, ty, Palette.Label, .8f);
                T(c, p, a, cx, ty + 14 * k, col, 1);
                cx += width * k;
                LabMenuR5.VLine(p, cx - 10 * k, y + 8 * k, y + h - 8 * k, Palette.A(Palette.Holo, .25f));
            }
            T(c, p, c.F.Name.ToUpperInvariant(), cx, ty + 2 * k, Palette.ChosenText, 1.8f); cx += 110 * k;
            LabMenuR5.VLine(p, cx - 10 * k, y + 8 * k, y + h - 8 * k, Palette.A(Palette.Holo, .25f));
            Col("Star", c.F.Star, Palette.Text, 92);
            Col("Zone", c.F.Zone, c.F.ZoneColour, 90);
            T(c, p, "Ore", cx, ty, Palette.Label, .8f); OreDots(c, p, cx, ty + 14 * k); cx += 150 * k; LabMenuR5.VLine(p, cx - 10 * k, y + 8 * k, y + h - 8 * k, Palette.A(Palette.Holo, .25f));
            Col("Ships", c.F.Ships.ToString(), Palette.Text, 50);
            Col("Station", c.F.Station, Palette.Text, 120);
            Col("From you", JumpsLine(c), Palette.Holo, 104);
            Kit.Button(p, cx, y + (h - 26 * k) / 2f, (int)(110 * k), (int)(26 * k), "Look closer", null, k);
            ribbon.rectTransform.sizeDelta = new Vector2(cx + 122 * k - x, h);
        }

        /// <summary>10 Routes: the label is about getting there: the jump links out of the star lit, each with a pill of where it goes and how far; a small card at the star with the rest.</summary>
        static void Routes(C c)
        {
            var p = c.P; float k = c.Ts;
            var lines = Kit.Rect("R5 routes", p, 0, 0, c.W, c.H).gameObject.AddComponent<MapLines>(); lines.raycastTarget = false;
            foreach (var (n, at) in c.Near)
            {
                lines.Add(c.S, at, 2.2f * k, Palette.A(Palette.Chosen, .85f));
                var away = at.x > c.S.x ? 1f : -1f; var label = n + "  ·  1 jump"; var half = (UiFont.WidthUnits(label, k * .9f) + 14 * k * .9f) / 2f;
                Kit.Banner(p, label, at.x + away * (54 * k + half), at.y - 7 * k, Palette.ChosenText, k * .9f);
            }
            float w = 196 * k, h = 74 * k, x = c.S.x - w - 70 * k, y = c.S.y - h - 60 * k;
            LabMenuR5.Elbow(p, new Vector2(x + w, y + h / 2f), new Vector2(c.S.x - 4 * k, c.S.y - 12 * k), Palette.A(Palette.Chosen, .8f), true);
            LabMenuR5.Panel(p, x, y, w, h, Glass, 4);
            T(c, p, c.F.Name.ToUpperInvariant(), x + 10 * k, y + 9 * k, Palette.ChosenText, 1.4f);
            T(c, p, JumpsLine(c), x + w - 10 * k, y + 11 * k, Palette.Holo, .9f, 1);
            T(c, p, c.F.Zone, x + 10 * k, y + 26 * k, c.F.ZoneColour, .9f); T(c, p, c.F.Star, x + w - 10 * k, y + 26 * k, Palette.Dim, .9f, 1);
            OreDots(c, p, x + 10 * k, y + 39 * k, .9f);
            T(c, p, ShipsLine(c.F) + "  ·  " + c.F.Station, x + 10 * k, y + 54 * k, Palette.Text, .9f);
        }
    }
}
