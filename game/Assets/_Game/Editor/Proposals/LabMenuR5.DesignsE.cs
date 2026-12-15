using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Lab menu designs 16-20.</summary>
    public static partial class LabMenuR5
    {
        /// <summary>16 Desk ledger: the research desk keeps the books: a two-page ledger tied to the desk, what came in on the left page, what went out and runs on the right.</summary>
        static void DeskLedger(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, w = 640, h = 196, x = s.W - w - 8, y = s.H - h - 8, pw = w / 2f, line = 14;
            var dk = s.Box("desk");
            Elbow(p, new Vector2(dk.center.x, dk.yMax), new Vector2(x + w * .62f, y), Palette.A(Palette.Holo, .7f), false);
            Dot(p, dk.center.x + .5f, dk.yMax, 5, Palette.Holo);
            Panel(p, x, y, w, h, FrameStyle.Screen, 6);
            Kit.Brackets(p, x - 3, y - 3, (int)w + 6, (int)h + 6, 10, Palette.A(Palette.Holo, .8f));
            VLine(p, x + pw, y + 10, y + h - 10, Palette.A(Palette.Holo, .4f));
            // left page: in
            float lx = x + 12, ly = y + 10, lw = pw - 24;
            T(p, "In  ·  away " + Time(m.Away), lx, ly, Palette.Label, z);
            ly += 16;
            float[] col = { 0, 46, 112, 160, lw };
            string[] head = { "Gas", "Lv", "Now", "/H", "Away" };
            for (var i = 0; i < 5; i++) T(p, head[i], lx + col[i], ly, Palette.Dim, z * .9f, i == 0 ? 0 : 1);
            ly += 12;
            foreach (var g in m.Gases)
            {
                Kit.Rule(p, lx, ly - 3, lw, .15f);
                T(p, g.Symbol, lx, ly, g.Colour, z); T(p, g == m.UpGas ? g.Level + "→" + m.UpTo : g.Level.ToString(), lx + col[1], ly, g == m.UpGas ? Palette.Chosen : Palette.Text, z, 1);
                T(p, Num(g.Amount), lx + col[2], ly, Palette.Text, z, 1); T(p, g.PerHour.ToString(), lx + col[3], ly, Palette.Menu, z, 1); T(p, "+" + Num(g.Away), lx + col[4], ly, Palette.Good, z, 1);
                ly += line;
            }
            Kit.Rule(p, lx, ly - 3, lw, .3f);
            T(p, "Made " + m.Made, lx, ly + 2, Palette.Text, z * .9f); ly += line;
            T(p, "Research " + m.AwayFrom + " → " + m.StudyPercent + " %", lx, ly + 2, Palette.Text, z * .9f); ly += line;
            T(p, m.Place + " ×" + m.PlaceX.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "  ·  research +" + m.Gather + " %", lx, ly + 6, Palette.Dim, z * .9f);
            // right page: out and running
            float rx = x + pw + 12, ry = y + 10, rw = pw - 24;
            T(p, "Out  ·  running", rx, ry, Palette.Label, z);
            T(p, Ld(m.Lode), rx + rw, ry, Palette.LodeText, z, 1);
            ry += 18;
            void Entry(string a, string cost, string time, float share, Color32 c)
            {
                Kit.Rule(p, rx, ry - 3, rw, .15f);
                T(p, a, rx, ry, Palette.Text, z); T(p, time, rx + rw, ry, Palette.A(c, 1f), z, 1);
                T(p, cost, rx, ry + 11, Palette.Dim, z * .9f);
                if (share > 0) Bar(p, rx + rw - 60, ry + 12, 60, 4, share, c);
                ry += 26; s.TapAt("entry " + a, 26);
            }
            Entry(UpTitle(m), "-" + UpPaid(m), Time(m.UpLeft), m.UpShare, Palette.Chosen);
            Entry(m.Queue[0].Name, "-" + m.RecipeCost[1], Time(m.Queue[0].Left), m.Queue[0].Share, Palette.Holo);
            Entry(m.Queue[1].Name + " ×2", "-80 H2 + 20 He, waiting", Time(m.Queue[1].Seconds * 2), 0, Palette.Dim);
            Entry(m.Study, "Desk " + m.Desk + ", then +" + m.StudyGives + " %", Time(m.StudyLeft), m.StudyShare, Palette.Good);
            Key(s, p, rx, y + h - 34, (int)(rw / 2f - 3), 24, "+ Entry", z); Key(s, p, rx + rw / 2f + 3, y + h - 34, (int)(rw / 2f - 3), 24, "Upgrades", z);
        }

        /// <summary>17 Honeycomb: the room as a map of hexagons in the dark top left corner, one cell per machine where it stands (gas row, craft row, research row), each with its state as light round its edge;
        /// the chosen cell opens a card beside it.</summary>
        static void Honeycomb(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z; int hh = 50; float hw = Frames.HexWidth(hh), x0 = 18, y0 = 52;
            void Cell(int row, float col, string label, string sub, float share, Color32 c, bool lit, string icon = null)
            {
                float cx = x0 + hw / 2f + col * hw + (row % 2) * hw / 2f, cy = y0 + hh / 2f + row * hh * .75f;
                Dial(p, cx, cy, hh, share, c, icon, lit);
                T(p, label, cx, cy - (icon == null ? 8 : -6), lit ? Palette.ChosenText : Palette.Text, z, .5f);
                if (sub != null) T(p, sub, cx, cy + 4, Palette.Dim, z * .7f, .5f);
                s.TapAt("cell " + label, hh);
            }
            for (var i = 0; i < 4; i++) { var g = m.Gases[i]; Cell(0, i, g.Symbol, "L" + g.Level, g == m.UpGas ? m.UpShare : g.Fill, g == m.UpGas ? Palette.Chosen : g.Colour, g == m.UpGas); }
            Cell(1, 0, "Rack", m.Queue.Count + "/" + m.Slots, (float)m.Queue.Count / m.Slots, Palette.Holo, false);
            Cell(1, 1, "Craft", Time(m.Queue[0].Left), m.Queue[0].Share, Palette.Holo, false);
            Cell(1, 2, "Store", m.Cells + "/" + m.CellCap, (float)m.Cells / m.CellCap, Palette.Holo, false);
            Cell(2, 1, "Desk", Time(m.StudyLeft), m.StudyShare, Palette.Good, false);
            Cell(2, 2, "Tube", m.StudyPercent + " %", m.StudyShare, Palette.Good, false);
            Cell(2, 3, "Scan", "No drop", 0, Palette.Dim, false);
            // the card of the chosen cell, beside the comb
            float cx0 = x0 + hw * 4.7f, cyy = y0 - 4, cw = 330, ch = 108; var n = m.UpGas;
            Panel(p, cx0, cyy, cw, ch, Chosen, 4);
            T(p, UpTitle(m), cx0 + 10, cyy + 9, Palette.ChosenText, z);
            WordBar(p, cx0 + 10, cyy + 24, cw - 20, 11, m.UpShare, Palette.Chosen, "Upgrading", Time(m.UpLeft) + " left", z);
            T(p, "Paid " + UpPaid(m), cx0 + 10, cyy + 42, Palette.Dim, z);
            T(p, Amount(n) + "  " + Rate(n) + "  full in " + n.FullIn, cx0 + 10, cyy + 55, Palette.Text, z);
            T(p, NextStep(m), cx0 + 10, cyy + 68, Palette.Dim, z);
            Key(s, p, cx0 + 10, cyy + ch - 28, 100, 20, "Flow", z); Key(s, p, cx0 + 116, cyy + ch - 28, 100, 20, "Tank", z);
            T(p, "Away " + Time(m.Away) + ":  " + AwayLine(m) + "    Made " + m.Made, 14, s.H - 22, Palette.Good, z, 0, TextLook.Rim);
        }

        /// <summary>18 Pneumatic tubes: three glass tubes down the right edge, one per job. Waiting jobs are capsules queued in the tube, the one that runs sits in the chamber at the bottom and fills;
        /// what arrived while away lies in the tray under them.</summary>
        static void PneumaticTube(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, tw = 50, top = 300, bottom = s.H - 120, gap = 26;
            (string name, Color32 c, string[] wait, string run, float share, string time)[] tubes =
            {
                ("Upgrade", Palette.Chosen, new[] { m.UpGas.Symbol + " " + (m.UpTo + 1) }, "Ne " + m.UpTo, m.UpShare, Time(m.UpLeft)),
                ("Craft", Palette.Holo, new[] { "Cell", "Cell", "" }, "Parts", m.Queue[0].Share, Time(m.Queue[0].Left)),
                ("Research", Palette.Good, new[] { "III" }, "II", m.StudyShare, Time(m.StudyLeft)),
            };
            for (var i = 0; i < 3; i++)
            {
                var t = tubes[i]; float x = s.W - 26 - (3 - i) * (tw + gap) + gap;
                Panel(p, x, top, tw, bottom - top, new FrameStyle(Palette.A(Palette.Holo, .45f), Palette.A(Palette.Glass, .55f)), 18);
                T(p, t.name, x + tw / 2f, top - 12, Palette.Label, z * .9f, .5f);
                // the chamber at the bottom: the running job's capsule, filling
                float ch = 84, cy = bottom - ch - 4;
                Kit.Card(p, x + 4, cy, tw - 8, ch, 14, new FrameStyle(t.c, Palette.Hex("#03090de8")));
                var fh = Mathf.Round((ch - 4) * t.share);
                Kit.Card(p, x + 6, cy + ch - 2 - fh, tw - 12, fh, 12, new FrameStyle(Palette.A(t.c, .9f), Palette.A(t.c, .75f)));
                Kit.Glow(p, x + 4, cy, tw - 8, ch, 14, Palette.A(t.c, .35f), 5);
                T(p, t.run, x + tw / 2f, cy + 10, Palette.Text, z, .5f, TextLook.Rim);
                T(p, t.time, x + tw / 2f, bottom + 6, Palette.Text, z, .5f);
                s.TapAt("tube " + t.name, bottom - top);
                // waiting capsules stacked above it
                var y = cy - 6;
                foreach (var wname in t.wait)
                {
                    var empty = wname.Length == 0;
                    y -= 50;
                    Kit.Card(p, x + 6, y, tw - 12, 46, 14, empty ? FrameStyle.Off : new FrameStyle(Palette.A(t.c, .6f), Palette.A(t.c, .22f)));
                    T(p, empty ? "+" : wname, x + tw / 2f, y + 17, empty ? Palette.Dim : Palette.Text, z * .9f, .5f);
                    y -= 4;
                }
            }
            // what each tube's capsules are, in words, left of the tubes
            float lx = s.W - 26 - 3 * (tw + gap) + gap - 12;
            T(p, UpTitle(m), lx, bottom - 50, Palette.ChosenText, z, 1, TextLook.Rim);
            T(p, m.Queue[0].Name + ", then 2 fuel cells", lx, bottom - 38, Palette.Holo, z, 1, TextLook.Rim);
            T(p, m.Study + " " + m.StudyPercent + " %", lx, bottom - 26, Palette.Good, z, 1, TextLook.Rim);
            // the tray: what arrived while away
            float trayW = 3 * (tw + gap) - gap + 24, trayX = s.W - 14 - trayW, trayY = s.H - 92;
            Panel(p, trayX - 260, trayY + 22, trayW + 260, 62, new FrameStyle(Palette.A(Palette.Good, .55f), Palette.A(Palette.Glass, .92f)), 6);
            T(p, "Arrived while away " + Time(m.Away), trayX - 250, trayY + 32, Palette.Good, z);
            T(p, AwayLine(m), trayX - 250, trayY + 46, Palette.Text, z);
            T(p, "Made " + m.Made, trayX - 250, trayY + 60, Palette.Dim, z);
        }

        /// <summary>19 Spotlight: the room goes dark except a pool of light round the machine you chose, its card beside it; the rest of the lab is three short lines at the bottom.</summary>
        static void Spotlight(S s)
        {
            s.DrawRoom();
            var m = s.M; var p = s.Root; float z = s.Z;
            var box = s.GasBox("neon"); var c = box.center;
            var tex = new Texture2D(240, 135, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[240 * 135];
            float sx = c.x / s.W * 240, sy = (1 - c.y / s.H) * 135, rx = box.width * 1.7f / s.W * 240, ry = box.height * .8f / s.H * 135;
            for (var j = 0; j < 135; j++) for (var i = 0; i < 240; i++)
            {
                float d = Mathf.Sqrt(Mathf.Pow((i - sx) / rx, 2) + Mathf.Pow((j - sy) / ry, 2));
                px[j * 240 + i] = new Color32(2, 6, 9, (byte)(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - .75f) / .5f)) * 215));
            }
            tex.SetPixels32(px); tex.Apply();
            var dim = Kit.Rect("Spot", p, 0, 0, s.W, s.H).gameObject.AddComponent<RawImage>(); dim.texture = tex; dim.raycastTarget = false;
            Frame(s);   // the screen's title and Close stay out of the dark
            Kit.Brackets(p, box.xMin - 8, box.yMin + 36, (int)box.width + 16, (int)box.height - 30, 12, Palette.Chosen, 2);
            float cx = box.xMax + 24, cy = c.y - 80, cw = 300, ch = 160; var g = m.UpGas;
            HLine(p, box.xMax + 8, cx, c.y, Palette.A(Palette.Chosen, .7f));
            Panel(p, cx, cy, cw, ch, Glass, 6);
            T(p, g.Name, cx + 12, cy + 12, Palette.ChosenText, 2);
            T(p, "Collector " + g.Level + " of 10", cx + cw - 12, cy + 16, Palette.Dim, z, 1);
            T(p, Amount(g), cx + 12, cy + 36, Palette.Text, 1.4f); T(p, Rate(g) + "   full in " + g.FullIn, cx + 12, cy + 52, Palette.Dim, z);
            WordBar(p, cx + 12, cy + 68, cw - 24, 12, m.UpShare, Palette.Chosen, "Level " + m.UpFrom + " → " + m.UpTo, Time(m.UpLeft) + " left", z);
            T(p, "Paid " + UpPaid(m), cx + 12, cy + 88, Palette.Dim, z);
            T(p, NextStep(m), cx + 12, cy + 100, Palette.Dim, z);
            Key(s, p, cx + 12, cy + ch - 32, 132, 22, "Flow", z); Key(s, p, cx + 156, cy + ch - 32, 132, 22, "Room", z);
            float y = s.H - 52;
            (string a, string b, Color32 c)[] rows = { ("Craft", m.Queue[0].Name + "  " + Time(m.Queue[0].Left) + "   " + QueueLine(m), Palette.Holo), ("Research", m.Study + "  " + m.StudyPercent + " %  " + Time(m.StudyLeft), Palette.Good), ("Away " + Time(m.Away), AwayLine(m), Palette.Dim) };
            for (var i = 0; i < 3; i++) { T(p, rows[i].a, 16, y + i * 12, rows[i].c, z, 0, TextLook.Rim); T(p, rows[i].b, 100, y + i * 12, rows[i].c, z, 0, TextLook.Rim); }
        }

        /// <summary>20 Gas column: the Tube bench down the dark left edge, four tall tubes; crafting and research as two small cards in the top right.</summary>
        static void GasColumn(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, th = 210, ty = 60, tx = 14, step = 52;
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; float x = tx + i * step; var on = g == m.UpGas;
                if (on) Panel(p, x - 5, ty - 18, step - 2, th + 70, Chosen, 4);
                T(p, g.Symbol, x + 10, ty - 12, on ? Palette.ChosenText : g.Colour, z, .5f);
                Tube(p, x, ty, 20, th, g.Fill, g.Colour);
                T(p, "L" + g.Level, x, ty + th + 6, on ? Palette.Chosen : Palette.Text, z);
                T(p, Num(g.Amount), x, ty + th + 18, Palette.Menu, z * .9f);
                T(p, on ? Time(m.UpLeft) : "+" + g.PerHour, x, ty + th + 30, on ? Palette.Chosen : Palette.Dim, z * .9f);
                s.TapAt("tube " + g.Symbol, th);
            }
            float cy = ty + th + 52;
            Panel(p, tx - 4, cy, 4 * step + 4, 70, Chosen, 4);
            T(p, UpTitle(m), tx + 4, cy + 8, Palette.ChosenText, z * .9f);
            Bar(p, tx + 4, cy + 22, 4 * step - 12, 5, m.UpShare, Palette.Chosen);
            T(p, Time(m.UpLeft) + " left", tx + 4, cy + 32, Palette.Text, z * .9f);
            T(p, "Paid " + UpPaid(m), tx + 4, cy + 44, Palette.Dim, z * .8f);
            T(p, "+" + Num(m.Gases[0].Away) + " H2 since you left", tx + 4, cy + 56, Palette.Good, z * .8f);
            // craft and research, top right
            float rx = s.W - 300, ry = 44, rw = 260;
            Panel(p, rx, ry, rw, 62, Glass, 4);
            T(p, "Craft  " + QueueLine(m), rx + 10, ry + 8, Palette.Label, z);
            WordBar(p, rx + 10, ry + 22, rw - 20, 11, m.Queue[0].Share, Palette.Holo, m.Queue[0].Name, Time(m.Queue[0].Left), z);
            T(p, "Then 2 fuel cells.  Cells " + m.Cells + "/" + m.CellCap, rx + 10, ry + 42, Palette.Dim, z);
            Panel(p, rx, ry + 70, rw, 62, Glass, 4);
            T(p, "Research", rx + 10, ry + 78, Palette.Label, z);
            WordBar(p, rx + 10, ry + 92, rw - 20, 11, m.StudyShare, Palette.Good, m.Study, m.StudyPercent + " %", z);
            T(p, Time(m.StudyLeft) + " left, then +" + m.StudyGives + " % gas", rx + 10, ry + 112, Palette.Dim, z);
            s.TapAt("card craft", 62); s.TapAt("card research", 62);
        }
    }
}
