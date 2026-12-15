using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Lab menu designs 01-05: the menu on the machines and in the room.</summary>
    public static partial class LabMenuR5
    {
        static readonly string[] GasIds = { "hydrogen", "helium", "neon", "xenon" };

        /// <summary>01 Plates on pins: a plate hangs on a pin over every machine and says its state; the chosen one (neon) grows a card upward with its upgrade. What came in while away is one line at the bottom.</summary>
        static void PlatesOnPins(S s)
        {
            s.DrawRoom(); Frame(s, !s.Big);
            var m = s.M; var p = s.Root; float z = s.Z, pad = 4 * z, line = 10 * z;
            var band = s.Box("collector-hydrogen").yMin;          // the ceiling: the plates hang in the dark above it
            float ph = s.Big ? s.Tap : pad * 2 + line + 7 * z + 10 * z, pw = s.Big ? 92 : 74, gap = 4;   // a phone's plate: the name and the bar, a finger high, all inside the dark band
            var y = Mathf.Max(4, band - ph - 6);
            var x0 = s.Box("collector-hydrogen").xMin - (s.Big ? 70 : 10);
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; var on = g == m.UpGas; var x = x0 + i * (pw + gap);
                Panel(p, x, y, pw, ph, on ? Chosen : Glass, 4);
                s.TapAt("plate " + g.Symbol, ph);
                T(p, g.Symbol + "  L" + g.Level, x + pad, y + pad, on ? Palette.ChosenText : Palette.Text, z);
                Bar(p, x + pad, y + pad + line, pw - 2 * pad, 4 * z, g.Fill, g.Colour);
                if (!s.Big) T(p, on ? Time(m.UpLeft) : Rate(g), x + pad, y + pad + line + 8 * z, on ? Palette.Chosen : Palette.Dim, z);
                var c = s.Point("collector-" + g.Id);
                Elbow(p, new Vector2(x + pw / 2f, y + ph), new Vector2(c.x, band + 4), Palette.A(on ? Palette.Chosen : Palette.Holo, .6f), false);
                Pin(p, c.x, band + 4, c.y - 8 * z, on ? Palette.Chosen : Palette.Holo);
                if (!on) continue;
                // the chosen plate grows a card: in the dark top left beside the row on a desktop, bottom left on a phone
                float cl = 12 * z, cw = Wd(NextStep(m), z) + 2 * pad + 12, ch = pad * 2 + cl * 5 + 6 + s.Tap, cx = s.Big ? 8 : x0 - cw - 14, cy = s.Big ? s.H - ch - 30 * z : 34;
                Panel(p, cx, cy, cw, ch, Chosen, 4);
                T(p, UpTitle(m), cx + pad, cy + pad, Palette.ChosenText, z);
                T(p, "Paid " + UpPaid(m), cx + pad, cy + pad + cl, Palette.Dim, z);
                WordBar(p, cx + pad, cy + pad + cl * 2, cw - 2 * pad, 9 * z, m.UpShare, Palette.Chosen, "Upgrading", Time(m.UpLeft) + " left", z);
                T(p, Amount(g) + "  " + Rate(g), cx + pad, cy + pad + cl * 3.2f, Palette.Text, z);
                T(p, NextStep(m), cx + pad, cy + pad + cl * 4.2f, Palette.Dim, z);
                Key(s, p, cx + pad, cy + ch - pad - s.Tap, (int)(cw - 2 * pad), s.Tap, "Tank and rate", z);
                if (s.Big) Elbow(p, new Vector2(cx + cw, cy + 20), new Vector2(x + pw / 2f, y + ph), Palette.A(Palette.Chosen, .7f), true);
                else Elbow(p, new Vector2(cx + cw, cy + 12), new Vector2(x + pw / 2f, y), Palette.A(Palette.Chosen, .7f), true);
            }
            // the crafter's plate on the tool wall over it, the rack's and the store's over them, the desk's and the specimen tube's
            Plate(s, "crafter", "Crafter " + m.Crafter, m.Queue[0].Name, Time(m.Queue[0].Left), m.Queue[0].Share, Palette.Holo, s.Big ? 236 : 120, -1);
            if (!s.Big) Plate(s, "rack", "Rack " + m.Rack, QueueLine(m), null, 0, Palette.Holo, s.Big ? 86 : 70, band);
            if (!s.Big) Plate(s, "store", "Store " + m.Store, "Cells " + m.Cells + "/" + m.CellCap, null, (float)m.Cells / m.CellCap, Palette.Holo, s.Big ? 100 : 76, band);
            Plate(s, "desk", "Desk " + m.Desk, m.Study, Time(m.StudyLeft), m.StudyShare, Palette.Holo, s.Big ? 250 : 150, band, false, s.Big ? 40 : 40);
            Plate(s, "specimen", "Specimen", m.StudyPercent + " %", null, m.StudyShare, Palette.Good, s.Big ? 136 : 74, band, true);
            // what came in while away: one line at the bottom
            var away = "Away " + Time(m.Away) + ":  " + AwayLine(m) + "   ·   Made " + m.Made;
            Kit.Banner(p, away, s.W / 2f, s.H - 14 * z - 10, Palette.Good, z);
        }

        /// <summary>A plate pinned to a machine: in the dark band above the ceiling (band &gt; 0) or just over the machine (band &lt; 0).</summary>
        static void Plate(S s, string id, string a, string b, string time, float share, Color32 c, float pw, float band, bool right = false, float dx = 0)
        {
            var p = s.Root; float z = s.Z, pad = 4 * z, line = 10 * z, ph = pad * 2 + line * 2 + (share > 0 ? 6 * z : 0);
            var top = s.Top(id); var box = s.Box(id);
            float x = right ? box.xMax + 6 : top.x - pw / 2f + dx, y = band > 0 ? Mathf.Max(8, band - ph - 6) : box.yMin - ph - 34 * z;
            if (right) y = top.y - 4;
            x = Mathf.Clamp(x, 4, s.W - pw - 4);
            Panel(p, x, y, pw, ph, Glass, 4);
            s.TapAt("plate " + id, ph);
            T(p, a, x + pad, y + pad, Palette.Text, z);
            T(p, b, x + pad, y + pad + line, Palette.Menu, z);
            if (time != null) T(p, time, x + pw - pad, y + pad, Palette.Dim, z, 1);
            if (share > 0) Bar(p, x + pad, y + pad + line * 2, pw - 2 * pad, 3 * z, share, c);
            if (right) { HLine(p, top.x, x, top.y + 4, Palette.A(c, .6f)); Dot(p, top.x, top.y + 4, 4, c); }
            else Pin(p, top.x, y + ph, top.y + 6, Palette.Holo);
        }

        /// <summary>02 The glass is the gauge: no panels. A line at every liquid's surface with its amount, quarter marks on the glass; a progress light on the crafter's chamber, a strip up the specimen tube;
        /// the neon collector's upgrade as a chevron and its time. One key appears beside what you chose.</summary>
        static void GlassGauge(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            foreach (var g in m.Gases)
            {
                for (var t = 0; t < s.Tanks(g.Id); t++)
                {
                    Vector2 b0 = s.Glass(g.Id, t, 0), sf = s.Glass(g.Id, t, 1), tp = s.Glass(g.Id, t, 2);
                    for (var q = 1; q <= 3; q++) { var yy = Mathf.Lerp(b0.y, tp.y, q / 4f); HLine(p, Mathf.Lerp(b0.x, tp.x, q / 4f) - 3, Mathf.Lerp(b0.x, tp.x, q / 4f) + 3, yy, Palette.A(Palette.White, .55f)); }
                    HLine(p, sf.x - 7, sf.x + 7, sf.y, Palette.White, 1.5f);
                }
                var box = s.Box("tanks-" + g.Id);   // the amount on the plinth's front, what came in under it
                T(p, Num(g.Amount), box.center.x, box.yMax + 3, g.Colour, z, .5f, TextLook.Rim);
                T(p, "+" + Num(g.Away), box.center.x, box.yMax + 13, Palette.Good, z * .9f, .5f, TextLook.Rim);
            }
            // the neon collector: a chevron over it and the upgrade's time
            var nc = s.Box("collector-neon");
            Ico(p, "Chevron", nc.center.x, nc.yMin + 34, .7f, Palette.Chosen);
            T(p, m.UpFrom + " → " + m.UpTo + "  " + Time(m.UpLeft), nc.center.x, nc.yMin + 44, Palette.ChosenText, z, .5f, TextLook.Rim);
            Kit.Brackets(p, nc.xMin - 3, nc.yMin + 60, (int)nc.width + 6, (int)(s.Box("tanks-neon").yMax - nc.yMin - 56), 8, Palette.Chosen);
            // the key beside the chosen
            Key(s, p, nc.xMin - 14, s.Box("tanks-neon").yMax + 26, 92, s.Tap, "Tank and rate", z);
            // the crafter: a bar across its chamber's top edge, the job's name over it
            var cr = s.Box("crafter");
            float qw = 156, qx = cr.center.x - qw / 2f - 30, qy = cr.yMax + 10;   // a small solid tag on the floor in front of the bench: the words never sit on the machine or on other words
            VLine(p, qx + qw / 2f, cr.yMax - 4, qy, Palette.A(Palette.Holo, .6f));
            Panel(p, qx, qy, qw, 42, FrameStyle.Screen, 4);
            T(p, m.Queue[0].Name, qx + 7, qy + 6, Palette.Text, z); T(p, Time(m.Queue[0].Left), qx + qw - 7, qy + 6, Palette.Menu, z, 1);
            Bar(p, qx + 7, qy + 18, qw - 14, 4, m.Queue[0].Share, Palette.Holo);
            T(p, (m.Queue.Count - 1) + " waiting", qx + 7, qy + 28, Palette.Dim, z);
            // the specimen tube: a strip up its glass; the store's cells
            var sp = s.Box("specimen");
            float sx = sp.xMax - 6, sy0 = sp.yMax - 50, sy1 = sp.yMin + 70;
            VLine(p, sx, sy0, sy1, Palette.A(Palette.Good, .3f), 3);
            VLine(p, sx, sy0, Mathf.Lerp(sy0, sy1, m.StudyShare), Palette.Good, 3);
            var ly = Mathf.Lerp(sy0, sy1, m.StudyShare);   // a solid tag at the level the strip reached
            Panel(p, sx + 6, ly - 9, 132, 42, FrameStyle.Screen, 4);
            T(p, m.StudyPercent + " %", sx + 13, ly - 3, Palette.Good, z * 1.4f, 0, TextLook.Glow);
            T(p, Time(m.StudyLeft), sx + 131, ly - 1, Palette.Dim, z, 1);
            T(p, m.Study, sx + 13, ly + 17, Palette.Text, z);
            var st = s.Box("store");
            T(p, m.Cells + "/" + m.CellCap, st.center.x, st.yMax + 4, Palette.Holo, z, .5f, TextLook.Rim);
            T(p, "Away " + Time(m.Away) + ": green is what came in.  Made " + m.Made + ".", 12, s.H - 20, Palette.Dim, z, 0, TextLook.Rim);
        }

        /// <summary>03 Block boards: three boards hang from the ceiling, one over each block (Gas, Craft, Research), each the menu of its block; what came in while away runs under the room.</summary>
        static void BlockBoards(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, pad = 6, line = 11;
            float ceil = s.Box("collector-hydrogen").yMin, y = 36, bh = ceil - y - 10;
            var gasX = new Vector2(s.Box("collector-hydrogen").xMin - 6, s.Box("collector-xenon").xMax + 6);
            var craftX = new Vector2(s.Box("rack").xMin - 6, s.Box("store").xMax + 6);
            var resX = new Vector2(Mathf.Max(s.Box("desk").xMin - 6, craftX.y + 16), s.Box("specimen").xMax + 6);   // never touching the craft board
            Board(s, gasX, y, bh, "Gas", "Lab", out var gx);
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; float tw = (gasX.y - gasX.x - pad * 2) / 4f, tx = gasX.x + pad + i * tw;
                Tube(p, tx + 4, y + 22, 9, bh - 30, g.Fill, g.Colour);
                T(p, g.Symbol + " " + g.Level, tx + 17, y + 24, g == m.UpGas ? Palette.Chosen : Palette.Text, z);
                T(p, Num(g.Amount), tx + 17, y + 24 + line, Palette.Menu, z);
                T(p, g == m.UpGas ? Time(m.UpLeft) : Rate(g), tx + 17, y + 24 + line * 2, g == m.UpGas ? Palette.Chosen : Palette.Dim, z);
            }
            Board(s, craftX, y, bh, "Craft", "Cell", out var cx);
            WordBar(p, craftX.x + pad, y + 22, craftX.y - craftX.x - pad * 2, 10, m.Queue[0].Share, Palette.Holo, m.Queue[0].Name, Time(m.Queue[0].Left), z);
            for (var i = 1; i < m.Queue.Count; i++) T(p, i + 1 + ". " + m.Queue[i].Name, craftX.x + pad, y + 26 + line * i, Palette.Menu, z);
            T(p, QueueLine(m) + "   Cells " + m.Cells + "/" + m.CellCap + "   Parts " + m.Parts, craftX.x + pad, y + bh - 14, Palette.Dim, z);
            Board(s, resX, y, bh, "Research", "Star", out var rx);
            T(p, m.Study, resX.x + pad, y + 24, Palette.Text, z);
            Bar(p, resX.x + pad, y + 24 + line, resX.y - resX.x - pad * 2 - 40, 5, m.StudyShare, Palette.Good);
            T(p, m.StudyPercent + " %", resX.y - pad, y + 23 + line, Palette.Good, z, 1);
            T(p, Time(m.StudyLeft) + " left, then +" + m.StudyGives + " % to every collector", resX.x + pad, y + 26 + line * 2, Palette.Dim, z);
            T(p, "Next: " + m.Topics[2].Name, resX.x + pad, y + bh - 14, Palette.Dim, z);
            // the upgrade line on the gas board and what came in while away, under the room
            Panel(p, 12, s.H - 44, s.W - 24, 32, Row, 4);
            T(p, "While away " + Time(m.Away), 22, s.H - 32, Palette.Good, z);
            T(p, AwayLine(m) + "    Made " + m.Made + "    Research " + m.AwayFrom + " → " + m.StudyPercent + " %", 22 + Wd("While away " + Time(m.Away), z) + 16, s.H - 32, Palette.Text, z);
        }

        /// <summary>A board hanging from the ceiling on two wires over x.x-x.y: glass, corner brackets, its icon and name.</summary>
        static void Board(S s, Vector2 x, float y, float h, string name, string icon, out float right)
        {
            var p = s.Root; var ceil = s.Box("collector-hydrogen").yMin;
            VLine(p, x.x + 14, y + h, ceil, Palette.A(Palette.Holo, .5f)); VLine(p, x.y - 14, y + h, ceil, Palette.A(Palette.Holo, .5f));
            Panel(p, x.x, y, x.y - x.x, h, Glass, 6);
            Kit.Brackets(p, x.x - 3, y - 3, (int)(x.y - x.x + 6), (int)h + 6, 8, Palette.A(Palette.Holo, .8f));
            Ico(p, icon, x.x + 12, y + 10, .55f, Palette.Holo);
            T(p, name, x.x + 22, y + 6, Palette.Label, s.Z);
            right = x.y;
            s.TapAt("board " + name, h);
        }
    }
}
