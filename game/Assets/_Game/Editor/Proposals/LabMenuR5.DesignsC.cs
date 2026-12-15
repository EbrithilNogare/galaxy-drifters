using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Lab menu designs 08-11: panels over the room.</summary>
    public static partial class LabMenuR5
    {
        /// <summary>08 Welcome back: the first thing on opening after time away is one card in the middle: what came in (the four gases rising in their tubes), what was made, and the three jobs still running.</summary>
        static void WelcomeBack(S s)
        {
            s.DrawRoom(); Kit.Dim(s.Root, .55f); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, cw = 600, ch = 404, x = (s.W - cw) / 2f, y = (s.H - ch) / 2f;
            Panel(p, x, y, cw, ch, FrameStyle.Screen, 6);
            Kit.Brackets(p, x - 4, y - 4, (int)cw + 8, (int)ch + 8, 12, Palette.Holo);
            T(p, "While you were away", x + 20, y + 18, Palette.Label, z);
            T(p, Time(m.Away), x + 20, y + 32, Palette.Text, 2.4f, 0, TextLook.Glow);
            T(p, "The lab ran in the " + m.Place + " (×" + m.PlaceX.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ")", x + cw - 20, y + 18, Palette.Dim, z, 1);
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; float tx = x + 20 + i * 140, ty = y + 70;
                var before = Mathf.Max(0f, (g.Amount - g.Away) / (float)g.Cap);
                Tube(p, tx, ty, 26, 120, g.Fill, g.Colour);
                Fill(p, tx + 1, ty + 119 - Mathf.Round(118 * before), 24, 1, Palette.A(Palette.Hex("#000000"), .8f));
                T(p, "+" + Num(g.Away), tx + 36, ty + 6, Palette.Good, 2, 0, TextLook.Glow);
                T(p, g.Name, tx + 36, ty + 30, g.Colour, z);
                T(p, Amount(g), tx + 36, ty + 42, Palette.Menu, z);
                T(p, Rate(g), tx + 36, ty + 54, Palette.Dim, z);
            }
            T(p, "Made " + m.Made + ".   Research " + m.AwayFrom + " → " + m.StudyPercent + " %.", x + 20, y + 206, Palette.Text, z);
            Kit.Rule(p, x + 20, y + 224, cw - 40, .3f);
            T(p, "Still running", x + 20, y + 234, Palette.Label, z);
            float lw = (cw - 40 - 20) / 3f;
            Lane(p, x + 20, y + 250, lw, "Upgrade", UpTitle(m), m.UpShare, Palette.Chosen, Time(m.UpLeft) + " left", z);
            Lane(p, x + 30 + lw, y + 250, lw, "Craft " + QueueLine(m), m.Queue[0].Name, m.Queue[0].Share, Palette.Holo, Time(m.Queue[0].Left) + ", then 2 fuel cells", z);
            Lane(p, x + 40 + lw * 2, y + 250, lw, "Research", m.Study, m.StudyShare, Palette.Good, m.StudyPercent + " %, " + Time(m.StudyLeft) + " left", z);
            Key(s, p, x + cw / 2f - 90, y + ch - 46, 180, 28, "To the lab", 1.2f, null, true);
        }

        /// <summary>A job in a column: its kind (small), its name, a bar, its time.</summary>
        static void Lane(Transform p, float x, float y, float w, string kind, string name, float share, Color32 c, string time, float z)
        {
            Panel(p, x, y, w, 64, Row, 4);
            T(p, kind, x + 8, y + 8, Palette.A(c, .9f), z * .9f);
            T(p, name, x + 8, y + 20, Palette.Text, z);
            Bar(p, x + 8, y + 33, w - 16, 5, share, c);
            T(p, time, x + 8, y + 45, Palette.Dim, z);
        }

        /// <summary>09 Timeline: under the room, one time axis from when you left, through now, to eight hours on (a square-root scale, so minutes and hours both show). Every job is a bar that ends
        /// when it finishes; a tank is a diamond where it fills up; left of now, what came in.</summary>
        static void Timeline(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            float lane = s.Big ? 58 : 26, axis = s.Big ? 30 : 24, lanes = s.Big ? 3 : 4, ph = axis + lane * lanes + 12, py = s.H - ph - 8, px = 8, pw = s.W - 16;
            Panel(p, px, py, pw, ph, Glass, 6);
            float labelW = s.Big ? 170 : 110, past = s.Big ? 170 : 210, x0 = px + labelW, now = x0 + past, x1 = px + pw - 16;
            float X(long sec) => now + (x1 - now) * Mathf.Sqrt(Mathf.Clamp01(sec / (8f * 3600f)));
            // the axis
            foreach (var (sec, txt) in new[] { (600L, "10 M"), (1800L, "30 M"), (3600L, "1 H"), (7200L, "2 H"), (14400L, "4 H"), (28800L, "8 H") })
            {
                VLine(p, X(sec), py + axis - 4, py + ph - 6, Palette.A(Palette.Holo, .12f));
                T(p, txt, sec == 28800L ? X(sec) - 2 : X(sec), py + 8, Palette.Dim, z, sec == 28800L ? 1 : .5f);   // the last mark ends at the axis's end
            }
            Fill(p, x0, py + axis - 4, past, ph - axis - 2, Palette.A(Palette.Good, .07f));
            T(p, "Away " + Time(m.Away), x0 + 8, py + 8, Palette.Good, z);
            VLine(p, now, py + 4, py + ph - 4, Palette.Holo, 2);
            T(p, "Now", now + 4, py + 8, Palette.Holo, z);
            var y = py + axis;
            float bh = s.Big ? 30 : 14, ty = (lane - UiFont.Cap * z) / 2f;
            if (!s.Big)
            {
                LaneName(s, px, y, labelW, lane, "Tanks full", z);
                T(p, AwayLine(m), x0 + 8, y + ty, Palette.Good, z * .9f);
                foreach (var g in m.Gases)
                {
                    var full = (long)((g.Cap - g.Amount) * 3600L / Mathf.Max(1, g.PerHour)); var gx = X(full);
                    Img(p, Frames.Hex(12, new FrameStyle(g.Colour, Palette.A(g.Colour, .5f))), gx - 5, y + lane / 2f - 6, 10.4f, 12, Color.white);
                    var end = gx + 8 + Wd(g.Symbol, z) > x1; T(p, g.Symbol, end ? gx - 8 : gx + 8, y + ty, g.Colour, z, end ? 1 : 0);   // at the end of the axis the name goes left of its diamond
                }
                y += lane;
            }
            else
            {
                foreach (var g in m.Gases) { var gx = X((long)((g.Cap - g.Amount) * 3600L / Mathf.Max(1, g.PerHour))); Img(p, Frames.Hex(14, new FrameStyle(g.Colour, Palette.A(g.Colour, .5f))), gx - 6, py + axis + 3, 12, 14, Color.white); }   // under the marks' row
            }
            LaneName(s, px, y, labelW, lane, "Upgrade", z);
            WordBar(p, now, y + (lane - bh) / 2f, X(m.UpLeft) - now, bh, 1f, Palette.Chosen, "Ne " + m.UpFrom + " → " + m.UpTo, null, z * .9f);
            T(p, Time(m.UpLeft), X(m.UpLeft) + 6, y + ty, Palette.ChosenText, z);
            y += lane;
            LaneName(s, px, y, labelW, lane, "Craft " + m.Queue.Count + "/" + m.Slots, z);
            T(p, s.Big ? "+1 parts +2 cells" : m.Made, x0 + 8, y + ty + (s.Big ? 3 : 0), Palette.Good, z * (s.Big ? .7f : .9f));
            long t = 0;
            for (var i = 0; i < m.Queue.Count; i++)
            {
                var j = m.Queue[i]; float a = X(t), b = X(t + j.Left);
                Bar(p, a + 1, y + (lane - bh) / 2f, b - a - 2, bh, 1f, i == 0 ? Palette.Holo : Palette.A(Palette.Holo, .55f));
                t += j.Left;
            }
            T(p, m.Queue[0].Name + " " + Time(m.Queue[0].Left) + ", 2 cells, done in " + Time(t), X(t) + 6, y + ty, Palette.Text, z);
            y += lane;
            LaneName(s, px, y, labelW, lane, "Research", z);
            T(p, m.AwayFrom + " → " + m.StudyPercent + " %", x0 + 8, y + ty, Palette.Good, z * .9f);
            WordBar(p, now, y + (lane - bh) / 2f, X(m.StudyLeft) - now, bh, 1f, Palette.Good, m.Study, null, z * .9f);
            T(p, Time(m.StudyLeft), X(m.StudyLeft) + 6, y + ty, Palette.Text, z);
        }

        /// <summary>A lane's name on the left of the timeline (a tap on it opens that machine).</summary>
        static void LaneName(S s, float x, float y, float w, float h, string name, float z)
        {
            Kit.Rule(s.Root, x + 8, y, s.W - 2 * x - 16, .14f);
            T(s.Root, name, x + 14, y + (h - UiFont.Cap * z) / 2f, Palette.Label, z);
            s.TapAt("lane " + name, h);
        }

        /// <summary>10 Three dials: the three jobs as three hexagons over the room, each with its progress as light round its edge (as the level badge's XP); under the room the chosen machine's card.</summary>
        static void ThreeDials(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, cy = 66, gap = 200;
            (string name, string icon, float share, Color32 c, string a, string b)[] dials =
            {
                ("Collect", "Lab", m.UpShare, Palette.Chosen, "Ne " + m.UpFrom + " → " + m.UpTo, Time(m.UpLeft)),
                ("Craft", "Cell", m.Queue[0].Share, Palette.Holo, m.Queue[0].Name, Time(m.Queue[0].Left)),
                ("Research", "Star", m.StudyShare, Palette.Good, m.StudyPercent + " %", Time(m.StudyLeft)),
            };
            for (var i = 0; i < 3; i++)
            {
                var d = dials[i]; float x = s.W / 2f + (i - 1) * gap;
                Dial(p, x, cy, 84, d.share, d.c, d.icon, i == 0);
                T(p, d.b, x, cy + 10, Palette.Text, z, .5f);
                T(p, d.name, x + 44, cy - 24, i == 0 ? Palette.ChosenText : Palette.Label, z);
                T(p, d.a, x + 44, cy - 12, Palette.Dim, z);
                s.TapAt("dial " + d.name, 84);
            }
            T(p, "Away " + Time(m.Away) + ":  " + AwayLine(m), s.W / 2f, cy + 50, Palette.Good, z * .9f, .5f);
            // the chosen machine's card under the room: the neon collector, its ten levels, the upgrade
            float cw = 560, ch = 150, x0 = (s.W - cw) / 2f, y0 = s.H - ch - 14; var g = m.UpGas;
            Panel(p, x0, y0, cw, ch, Glass, 6);
            Kit.Brackets(p, x0 - 3, y0 - 3, (int)cw + 6, (int)ch + 6, 10, Palette.Chosen);
            var nb = s.Box("tanks-neon");
            Elbow(p, new Vector2(nb.center.x, nb.yMax + 4), new Vector2(x0 + 40, y0), Palette.A(Palette.Chosen, .7f), false);
            Tube(p, x0 + 16, y0 + 16, 36, ch - 32, g.Fill, g.Colour);
            T(p, g.Name + " collector", x0 + 68, y0 + 16, Palette.ChosenText, 1.4f);
            for (var l = 1; l <= 10; l++) Fill(p, x0 + 68 + (l - 1) * 15, y0 + 36, 11, 6, l <= g.Level ? g.Colour : l == g.Level + 1 ? Palette.A(Palette.White, .55f) : Palette.A(Palette.Holo, .15f));
            T(p, Amount(g) + "   " + Rate(g) + "   full in " + g.FullIn, x0 + 68, y0 + 50, Palette.Text, z);
            WordBar(p, x0 + 68, y0 + 66, cw - 84, 12, m.UpShare, Palette.Chosen, "Upgrading to " + m.UpTo, Time(m.UpLeft) + " left", z);
            T(p, "Paid " + UpPaid(m) + ".  Next: " + NextStep(m).Substring(9) + ", needs level " + m.NextNeeds, x0 + 68, y0 + 88, Palette.Dim, z);
            Key(s, p, x0 + 68, y0 + ch - 38, 120, 22, "Flow", z);
            Key(s, p, x0 + 196, y0 + ch - 38, 120, 22, "Room", z);
        }

        /// <summary>11 Drawer: a drawer pulled out under the room with three compartments, each under its own block: Collect under the gas, Craft under the crafter, Research under the desk. All three open at once.</summary>
        static void Drawer(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, dh = s.Big ? 250 : 176, y = s.H - dh - 6, pad = s.Big ? 10 : 8;
            float a = (s.Box("collector-xenon").xMax + s.Box("rack").xMin) / 2f, b = (s.Box("store").xMax + s.Box("desk").xMin) / 2f;
            if (s.Big) { a = s.W * .36f; b = s.W * .64f; }
            Panel(p, 6, y, s.W - 12, dh, FrameStyle.Screen, 6);
            Fill(p, s.W / 2f - 40, y - 4, 80, 4, Palette.Holo);
            VLine(p, a, y + 8, y + dh - 8, Palette.A(Palette.Holo, .3f)); VLine(p, b, y + 8, y + dh - 8, Palette.A(Palette.Holo, .3f));
            float line = 11 * z, ky = y + dh - s.Tap - pad;
            // Collect
            float x = 6 + pad;
            T(p, "Collect", x, y + pad, Palette.Label, z);
            T(p, "+" + m.Gather + " % research, " + m.Place, a - pad, y + pad, Palette.Dim, z * .9f, 1);
            float tw = (a - x - pad) / 4f;
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; float tx = x + i * tw; var on = g == m.UpGas;
                if (on) Panel(p, tx - 3, y + pad + line - 3, tw - 2, dh - line - pad * 2 - s.Tap - 2, Chosen, 3);
                Tube(p, tx + 2, y + pad + line + 2, s.Big ? 18 : 14, s.Big ? 92 : 84, g.Fill, g.Colour);
                float lx = tx + (s.Big ? 26 : 20);
                T(p, g.Symbol + " " + g.Level, lx, y + pad + line + 4, on ? Palette.ChosenText : Palette.Text, z);
                T(p, Num(g.Amount), lx, y + pad + line * 2 + 6, Palette.Menu, z);
                T(p, on ? Time(m.UpLeft) : s.Big ? "+" + g.PerHour : Rate(g), lx, y + pad + line * 3 + 8, on ? Palette.Chosen : Palette.Dim, z);
                if (!s.Big) T(p, "+" + g.Away, lx, y + pad + line * 4 + 10, Palette.Good, z);
            }
            Key(s, p, x, ky, (int)(a - x - pad), s.Tap, s.Big ? "Ne " + m.UpFrom + " → " + m.UpTo + "  " + Time(m.UpLeft) : UpTitle(m) + "  ·  " + Time(m.UpLeft) + " left", z);
            // Craft
            x = a + pad; float cw = b - a - pad * 2;
            T(p, "Craft", x, y + pad, Palette.Label, z);
            T(p, QueueLine(m), b - pad, y + pad, Palette.Dim, z, 1);
            WordBar(p, x, y + pad + line + 2, cw, 10 * z, m.Queue[0].Share, Palette.Holo, m.Queue[0].Name, Time(m.Queue[0].Left), z);
            for (var i = 1; i < m.Queue.Count; i++) T(p, (i + 1) + ". " + m.Queue[i].Name, x, y + pad + line * (i + 1) + 10 * z, Palette.Dim, z);
            T(p, "Cells " + m.Cells + "/" + m.CellCap + "   Parts " + m.Parts, x, y + pad + line * 4 + 10 * z, Palette.Menu, z);
            float kw = (cw - 6) / 2f;
            Key(s, p, x, ky, (int)kw, s.Tap, "+ Cell", z);
            Key(s, p, x + kw + 6, ky, (int)kw, s.Tap, "+ Parts", z);
            // Research
            x = b + pad; var rw = s.W - 6 - pad - x;
            T(p, "Research", x, y + pad, Palette.Label, z);
            T(p, "Desk " + m.Desk, s.W - 6 - pad, y + pad, Palette.Dim, z, 1);
            WordBar(p, x, y + pad + line + 2, rw, 10 * z, m.StudyShare, Palette.Good, m.Study, m.StudyPercent + " %", z);
            T(p, Time(m.StudyLeft) + " left, then +" + m.StudyGives + " % to every collector", x, y + pad + line * 2 + 10 * z, Palette.Dim, z * (s.Big ? .8f : 1f));
            var rows = s.Big ? 2 : 4;
            for (var i = 0; i < rows; i++) { var t = m.Topics[i == 0 ? 0 : i + 1]; T(p, t.Name, x, y + pad + line * (3 + i) + 10 * z, Palette.Dim, z); T(p, t.State, s.W - 6 - pad, y + pad + line * (3 + i) + 10 * z, t.Done ? Palette.Good : Palette.Bad, z, 1); }
            Key(s, p, x, ky, (int)rw, s.Tap, "All topics", z);
            var away = "Away " + Time(m.Away) + ":  " + AwayLine(m) + ".  Made " + m.Made + ".";   // a solid pill: readable over the busy room
            Kit.Banner(p, away, 10 + (Wd(away, z * .9f) + 14 * z * .9f) / 2f, y - 16 * z - 4, Palette.Good, z * .9f);
        }
    }
}
