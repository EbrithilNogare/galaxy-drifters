using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Lab menu designs 04-07.</summary>
    public static partial class LabMenuR5
    {
        /// <summary>04 Ticket rail: a kitchen's order rail under the room. Every job is a ticket clipped to the rail (upgrade, each craft in the queue, research, a free slot to fill);
        /// what finished while you were away is spiked on the right.</summary>
        static void TicketRail(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            float th = s.Big ? 150 : 118, railY = s.H - th - (s.Big ? 18 : 30), gap = s.Big ? 8 : 10;
            HLine(p, 10, s.W - 10, railY, Palette.A(Palette.Holo, .55f), 2);
            Dot(p, 12, railY + 1, 6, Palette.Holo); Dot(p, s.W - 12, railY + 1, 6, Palette.Holo);
            float spikeW = s.Big ? 270 : 236, slotW = s.Big ? 110 : 105, x = 22, tw = s.Big ? (s.W - spikeW - 44 - gap * 4 - slotW) / 3f : 150;
            Ticket(s, x, railY, tw, th, "Upgrade", s.Big ? m.UpGas.Name + " " + m.UpFrom + " → " + m.UpTo : UpTitle(m), m.UpShare, Palette.Chosen, Time(m.UpLeft) + " left", (s.Big ? "" : "Paid ") + UpPaid(m), Chosen); x += tw + gap;
            if (s.Big)
            {
                Ticket(s, x, railY, tw, th, "Craft 1/" + m.Slots, m.Queue[0].Name, m.Queue[0].Share, Palette.Holo, Time(m.Queue[0].Left) + " left", "2 more waiting", Glass); x += tw + gap;
            }
            else
            {
                for (var i = 0; i < m.Queue.Count; i++)
                {
                    var j = m.Queue[i];
                    Ticket(s, x, railY + (i == 0 ? 0 : 6), tw, th - (i == 0 ? 0 : 12), "Craft " + (i + 1) + "/" + m.Slots, j.Name, i == 0 ? j.Share : 0f, Palette.Holo, i == 0 ? Time(j.Left) + " left" : "Waits",
                        i == 0 ? m.RecipeCost[1] : m.RecipeCost[0] + ", " + Time(j.Seconds), i == 0 ? Glass : Row);
                    x += tw + gap;
                }
                // the free slot: a ticket's outline with Add
                Panel(p, x, railY + 6, slotW, th - 12, FrameStyle.Off, 4);
                T(p, "Slot " + m.Slots + " free", x + 8, railY + 16, Palette.Dim, z);
                Key(s, p, x + 8, railY + th - 12 - s.Tap - 8, (int)(slotW - 16), s.Tap, "Add", z);
                x += slotW + gap;
            }
            Ticket(s, x, railY, tw, th, "Research", m.Study, m.StudyShare, Palette.Good, m.StudyPercent + " %  " + Time(m.StudyLeft), "Then +" + m.StudyGives + " % gas", Glass); x += tw + gap;
            if (s.Big) { Panel(p, x, railY + 6, slotW, th - 12, FrameStyle.Off, 4); Key(s, p, x + 8, railY + th - 12 - s.Tap - 8, (int)(slotW - 16), s.Tap, "Add", z); T(p, "Free", x + 8, railY + 16, Palette.Dim, z); }
            // the spike: what finished while you were away, stacked a little crooked
            float sx = s.W - spikeW - 14;
            VLine(p, sx + spikeW / 2f, railY - 26, railY + 10, Palette.A(Palette.Good, .8f), 2);
            for (var k = 2; k >= 0; k--) Panel(p, sx + k * 4, railY + 10 + k * 5, spikeW - 8, th - 16, k == 0 ? new FrameStyle(Palette.A(Palette.Good, .6f), Palette.A(Palette.Glass, .92f)) : Row, 4);
            T(p, (s.Big ? "Away " : "Done while away ") + Time(m.Away), sx + 10, railY + 20, Palette.Good, z);
            float ly = railY + 20 + 13 * z;
            foreach (var g in m.Gases) { T(p, "+" + Num(g.Away) + " " + g.Symbol, sx + 10 + (System.Array.IndexOf(m.Gases, g) % 2) * (spikeW / 2f - 6), ly + (System.Array.IndexOf(m.Gases, g) / 2) * 10 * z, g.Colour, z); }
            ly += 22 * z;
            T(p, s.Big ? "+1 parts  +2 cells" : "Made " + m.Made, sx + 10, ly, Palette.Text, z * (s.Big ? .9f : 1f));
            T(p, "Research " + m.AwayFrom + " → " + m.StudyPercent + " %", sx + 10, ly + 10 * z, Palette.Dim, z * (s.Big ? .9f : 1f));
            s.TapAt("spike", th - 16);
        }

        /// <summary>One ticket on the rail: a clip, the kind (small), the job's name, a bar, its time, one more line.</summary>
        static void Ticket(S s, float x, float rail, float w, float h, string kind, string title, float share, Color32 c, string time, string more, FrameStyle style)
        {
            var p = s.Root; float z = s.Z, pad = 7 * z;
            float y = rail + 8;
            Panel(p, x, y, w, h - 8, style, 4);
            Fill(p, x + w / 2f - 7, rail - 3, 14, 12, Palette.A(c, .9f));
            T(p, kind, x + pad, y + pad, Palette.A(c, .9f), z * .9f);
            T(p, title, x + pad, y + pad + 12 * z, Palette.Text, s.Big ? z * .9f : z);
            if (share > 0) Bar(p, x + pad, y + pad + 25 * z, w - 2 * pad, 5 * z, share, c);
            T(p, time, x + pad, y + pad + 36 * z, share > 0 ? Palette.Text : Palette.Dim, z);
            T(p, more, x + pad, y + pad + 48 * z, Palette.Dim, z * .9f);
            s.TapAt("ticket " + title, h - 8);
        }

        /// <summary>05 Numbered key: a small number on every machine (a diagram's key), the list of numbers in the dark top right corner with each one's state; the chosen line opens in place.</summary>
        static void Callouts(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            var ids = new[] { "collector-hydrogen", "collector-helium", "collector-neon", "collector-xenon", "rack", "crafter", "store", "desk", "scanner", "specimen" };
            float lx = s.W - 268, ly = 40, lw = 256, row = 19;
            Panel(p, lx, ly, lw, row * 13 + 54, Glass, 6);
            Kit.Brackets(p, lx - 3, ly - 3, (int)lw + 6, (int)(row * 13 + 60), 8, Palette.A(Palette.Holo, .8f));
            T(p, "Key", lx + 10, ly + 8, Palette.Label, z);
            T(p, AwayLine(m), lx + lw - 10, ly + 8, Palette.Good, z * .9f, 1);
            var y = ly + 26;
            for (var i = 0; i < ids.Length; i++)
            {
                var id = ids[i]; var n = (i + 1).ToString(); var g = id.StartsWith("collector") ? m.G(id.Substring(10)) : null; var on = g == m.UpGas && g != null;
                // the number on the machine
                var c = id.StartsWith("collector") || id == "specimen" ? s.Point(id) + new Vector2(0, 6) : s.Top(id) + new Vector2(0, 12);   // the tall tube: its middle, clear of the key
                Img(p, Frames.Disc(), c.x - 8, c.y - 8, 16, 16, on ? Palette.Chosen : Palette.Hex("#0a2632"));
                Img(p, Frames.Ring(.2f), c.x - 8, c.y - 8, 16, 16, on ? Palette.White : Palette.Holo);
                T(p, n, c.x, c.y - 3.5f, on ? Palette.Hex("#1a0e04") : Palette.Ink, z, .5f);
                // its line in the key
                if (on) Panel(p, lx + 4, y - 4, lw - 8, row * 3.4f, Chosen, 3);
                T(p, n, lx + 14, y, on ? Palette.Chosen : Palette.Holo, z, .5f);
                string name, state; Color32 sc = Palette.Dim;
                if (g != null) { name = g.Name + " " + g.Level; state = on ? Time(m.UpLeft) : Amount(g); if (!on) sc = g.Colour; }
                else if (id == "crafter") { name = "Crafter " + m.Crafter; state = m.Queue[0].Name + " " + Time(m.Queue[0].Left); sc = Palette.Holo; }
                else if (id == "rack") { name = "Queue rack " + m.Rack; state = QueueLine(m); }
                else if (id == "store") { name = "Cell store " + m.Store; state = "Cells " + m.Cells + "/" + m.CellCap; }
                else if (id == "desk") { name = "Desk " + m.Desk; state = m.Study; sc = Palette.Holo; }
                else if (id == "scanner") { name = "Scanner"; state = "No drop"; }
                else { name = "Specimen"; state = m.StudyPercent + " %  " + Time(m.StudyLeft); sc = Palette.Good; }
                T(p, name, lx + 28, y, on ? Palette.ChosenText : Palette.Text, z);
                T(p, state, lx + lw - 12, y, on ? Palette.Chosen : sc, z, 1);
                if (on)
                {
                    WordBar(p, lx + 28, y + row * .8f, lw - 44, 9, m.UpShare, Palette.Chosen, "Upgrading " + m.UpFrom + " → " + m.UpTo, null, z * .9f);
                    T(p, "Paid " + UpPaid(m), lx + 28, y + row * 1.9f, Palette.Dim, z * .9f);
                    y += row * 2.4f;
                }
                y += row;
            }
            T(p, "Tap a number or a machine.", lx + 10, y + 6, Palette.Dim, z * .9f);
        }

        /// <summary>06 Flow circuit: the room's work as a circuit drawn on its floor: a line of each gas's colour from every tank to the crafter, from it to the store and the rack, the research line from desk to tube.
        /// The values sit on the nodes; the gases the running job takes are lit.</summary>
        static void FlowCircuit(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            var cr = s.Box("crafter");
            float bus = cr.yMax + 22;
            for (var i = 0; i < 4; i++)
            {
                var g = m.Gases[i]; var b = s.Box("tanks-" + g.Id);
                var lit = g.Id == "helium" || g.Id == "neon";   // Module parts take helium and neon
                var c = Palette.A(g.Colour, lit ? 1f : .45f); float off = i * 4, t = lit ? 2 : 1;
                float x = b.center.x;
                VLine(p, x, b.yMax + 4, bus + off, c, t);
                HLine(p, x, cr.xMin + 20 + off, bus + off, c, t);
                VLine(p, cr.xMin + 20 + off, cr.yMax - 6, bus + off, c, t);
                Node(s, x, b.yMax + 4, g.Symbol + " " + Num(g.Amount), g.Colour, lit);
            }
            T(p, "-20 He  -10 Ne a part", s.Box("tanks-hydrogen").center.x + 10, bus + 22, Palette.Text, z, 0, TextLook.Rim);   // under the bus, where no line runs
            // out of the crafter: to the store and to the rack
            var st = s.Box("store"); var rk = s.Box("rack");
            Elbow(p, new Vector2(cr.xMax - 10, cr.yMin + 30), new Vector2(st.center.x, st.yMax + 2), Palette.Holo, true, 2);
            Elbow(p, new Vector2(cr.xMin + 40, cr.yMin + 10), new Vector2(rk.center.x, rk.yMax + 2), Palette.Holo, true, 2);
            Node(s, st.center.x, st.yMax + 2, "Cells " + m.Cells + "/" + m.CellCap, Palette.Holo, false);
            Node(s, rk.center.x, rk.yMax + 2, "Parts " + m.Parts, Palette.Holo, false);
            Dial(p, cr.center.x + 30, cr.yMax + 4, 40, m.Queue[0].Share, Palette.Holo, "Cell", true);
            T(p, m.Queue[0].Name + "  " + Time(m.Queue[0].Left), cr.center.x + 56, cr.yMax - 4, Palette.Text, z, 0, TextLook.Rim);
            T(p, QueueLine(m), cr.center.x + 56, cr.yMax + 7, Palette.Dim, z, 0, TextLook.Rim);
            // research: desk → scanner → specimen
            var dk = s.Box("desk"); var sc = s.Box("scanner"); var sp = s.Box("specimen");
            float ry = dk.yMax + 16;
            HLine(p, dk.center.x, sp.center.x, ry, Palette.A(Palette.Good, .9f), 2);
            VLine(p, dk.center.x, dk.yMax, ry, Palette.Good, 2); VLine(p, sc.center.x, sc.yMax, ry, Palette.A(Palette.Good, .5f)); VLine(p, sp.center.x, sp.yMax - 20, ry, Palette.Good, 2);
            Node(s, sp.center.x, ry, m.StudyPercent + " %  " + Time(m.StudyLeft), Palette.Good, true);
            T(p, m.Study, dk.center.x + 6, ry + 6, Palette.Text, z, 0, TextLook.Rim);
            // the upgrade: the neon tank's node gets a chevron
            var nb = s.Box("tanks-neon");
            Ico(p, "Chevron", nb.center.x, s.Box("collector-neon").yMax - 40, .6f, Palette.Chosen);
            T(p, "Ne " + m.UpFrom + " → " + m.UpTo + "  " + Time(m.UpLeft), nb.center.x, s.Box("collector-neon").yMax - 16, Palette.ChosenText, z, .5f, TextLook.Rim);
            Panel(p, 12, s.H - 40, s.W - 24, 28, Row, 4);
            T(p, "Away " + Time(m.Away) + ":  " + AwayLine(m) + "    Made " + m.Made + "    Tap a node to open its machine.", 22, s.H - 30, Palette.Text, z);
        }

        /// <summary>A node of the circuit: a dot and its value in a small pill under it.</summary>
        static void Node(S s, float x, float y, string text, Color32 c, bool lit)
        {
            Dot(s.Root, x + .5f, y, lit ? 8 : 6, c);
            Kit.Banner(s.Root, text, x, y + 7, lit ? c : Palette.Menu, s.Z * .9f);
            s.TapAt("node " + text, 20);
        }

        /// <summary>07 Side ledger: today's place (the room left, the menu right) without tabs: one column you read top to bottom: what runs, what came in, the gases, crafting, research.</summary>
        static void SideLedger(S s)
        {
            var m = s.M; var p = s.Root; float z = s.Z, rw = 400;
            float k = (s.W - rw - 8) / s.W;
            s.DrawRoom(0, (s.H - s.H * k) / 2f, k); Frame(s);
            float x = s.W - rw, y = 50, w = rw - 10, line = 16;
            Panel(p, x, 38, w, s.H - 46, FrameStyle.Screen, 6);   // under the Close key
            Kit.Brackets(p, x - 3, 35, (int)w + 6, s.H - 40, 10, Palette.A(Palette.Holo, .8f));
            x += 10; w -= 20;
            y = Head(p, x, y, w, "Running now", z);
            WordBar(p, x, y, w, 15, m.UpShare, Palette.Chosen, UpTitle(m), Time(m.UpLeft), z); y += 20;
            WordBar(p, x, y, w, 15, m.Queue[0].Share, Palette.Holo, m.Queue[0].Name + " (" + QueueLine(m) + ")", Time(m.Queue[0].Left), z); y += 20;
            WordBar(p, x, y, w, 15, m.StudyShare, Palette.Good, m.Study, Time(m.StudyLeft), z); y += 28;
            y = Head(p, x, y, w, "Came in while away " + Time(m.Away), z);
            T(p, AwayLine(m), x, y, Palette.Good, z); T(p, "Made " + m.Made, x, y + line, Palette.Dim, z); y += line * 2 + 12;
            y = Head(p, x, y, w, "Gas, " + m.Place + " ×" + m.PlaceX.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ", research +" + m.Gather + " %", z);
            foreach (var g in m.Gases)
            {
                var on = g == m.UpGas;
                if (on) Panel(p, x - 4, y - 5, w + 8, 34, Chosen, 3);
                T(p, g.Symbol + " " + g.Level, x, y, on ? Palette.ChosenText : Palette.Text, z);
                Bar(p, x + 44, y, 110, 7, g.Fill, g.Colour);
                T(p, Amount(g), x + 160, y, Palette.Menu, z);
                T(p, on ? Time(m.UpLeft) : Rate(g), x + w, y, on ? Palette.Chosen : Palette.Dim, z, 1);
                if (on) T(p, "Paid " + UpPaid(m) + ".  " + NextStep(m), x, y + 13, Palette.Dim, z * .9f);
                y += line + (on ? 20 : 6);
            }
            y += 10;
            y = Head(p, x, y, w, "Craft  " + QueueLine(m), z);
            for (var r = 0; r < 2; r++)
            {
                T(p, m.Recipe[r], x, y + 5, Palette.Text, z); T(p, m.RecipeCost[r] + ", " + Time(m.RecipeSeconds[r]), x + 110, y + 5, Palette.Dim, z);
                Key(s, p, x + w - 50, y, 50, 18, "Add", z); y += 26;
            }
            for (var i = 0; i < m.Queue.Count; i++) { T(p, (i + 1) + ". " + m.Queue[i].Name, x, y, i == 0 ? Palette.Text : Palette.Dim, z); T(p, i == 0 ? Time(m.Queue[0].Left) : "Waits", x + w, y, Palette.Dim, z, 1); y += line; }
            y += 12;
            y = Head(p, x, y, w, "Research", z);
            foreach (var t in m.Topics.GetRange(0, 7)) { T(p, t.Name, x, y, t.Running ? Palette.Text : Palette.Dim, z); T(p, t.State, x + w, y, t.Done ? Palette.Good : t.Running ? Palette.Holo : Palette.Bad, z, 1); y += line; }
        }

        static float Head(Transform p, float x, float y, float w, string text, float z)
        {
            T(p, text, x, y, Palette.Label, z);
            Kit.Rule(p, x, y + 10, w, .25f);
            return y + 16;
        }
    }
}
