using GD.UI;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Lab menu designs 12-15.</summary>
    public static partial class LabMenuR5
    {
        /// <summary>12 Shift board: a board of three columns, Waiting, Running, Done, on the left; the room moves right. Every job of the lab is a card that walks from left to right.</summary>
        static void ShiftBoard(S s)
        {
            var m = s.M; var p = s.Root; float z = s.Z, bw = 470;
            float k = (s.W - bw) / s.W;
            s.DrawRoom(bw - 10, (s.H - s.H * k) / 2f, k); Frame(s);
            var bh = 400f;
            Panel(p, 8, 36, bw - 16, bh, FrameStyle.Screen, 6);
            Kit.Brackets(p, 5, 33, (int)bw - 10, (int)bh + 6, 10, Palette.A(Palette.Holo, .8f));
            float cw = (bw - 16 - 32) / 3f, top = 50;
            string[] heads = { "Waiting", "Running", "Done" };
            for (var c = 0; c < 3; c++) { T(p, heads[c], 16 + c * (cw + 8) + 4, top, c == 1 ? Palette.Holo : c == 2 ? Palette.Good : Palette.Label, z); Kit.Rule(p, 16 + c * (cw + 8), top + 11, cw, .3f); }
            float X(int c) => 16 + c * (cw + 8);
            var y = new float[] { top + 18, top + 18, top + 18 };
            void Card(int c, string kind, string name, string line, float share, Color32 col, FrameStyle st)
            {
                var h = share >= 0 ? 58f : 46f;
                Panel(p, X(c), y[c], cw, h, st, 4);
                T(p, kind, X(c) + 7, y[c] + 7, Palette.A(col, .9f), z * .9f);
                T(p, name, X(c) + 7, y[c] + 19, Palette.Text, z);
                if (share >= 0) Bar(p, X(c) + 7, y[c] + 32, cw - 14, 5, share, col);
                T(p, line, X(c) + 7, y[c] + h - 14, Palette.Dim, z * .9f);
                s.TapAt("card " + name, h);
                y[c] += h + 6;
            }
            Card(0, "Craft 2/" + m.Slots, m.Queue[1].Name, m.RecipeCost[0], -1, Palette.Holo, Row);
            Card(0, "Craft 3/" + m.Slots, m.Queue[2].Name, m.RecipeCost[0], -1, Palette.Holo, Row);
            Card(0, "Upgrade", m.UpGas.Name + " " + m.UpTo + " → " + (m.UpTo + 1), "Needs level " + m.NextNeeds, -1, Palette.Chosen, FrameStyle.Off);
            Card(0, "Research", m.Topics[2].Name, m.Topics[2].State, -1, Palette.Good, FrameStyle.Off);
            Card(1, "Upgrade", UpTitle(m), Time(m.UpLeft) + " left", m.UpShare, Palette.Chosen, Chosen);
            Card(1, "Craft 1/" + m.Slots, m.Queue[0].Name, Time(m.Queue[0].Left) + " left", m.Queue[0].Share, Palette.Holo, Glass);
            Card(1, "Research", m.Study, m.StudyPercent + " %, " + Time(m.StudyLeft), m.StudyShare, Palette.Good, Glass);
            var gas = new FrameStyle(Palette.A(Palette.Good, .5f), Palette.A(Palette.Glass, .9f));
            Panel(p, X(2), y[2], cw, 74, gas, 4);
            T(p, "Away " + Time(m.Away), X(2) + 7, y[2] + 7, Palette.Good, z * .9f);
            for (var i = 0; i < 4; i++) T(p, "+" + Num(m.Gases[i].Away) + " " + m.Gases[i].Symbol, X(2) + 7, y[2] + 20 + i * 12, m.Gases[i].Colour, z);
            y[2] += 80;
            Card(2, "Craft", m.Recipe[1] + " ×1", "Parts " + m.Parts + "/" + m.PartsMax, -1, Palette.Holo, Row);
            Card(2, "Craft", m.Recipe[0] + " ×2", "Cells " + m.Cells + "/" + m.CellCap, -1, Palette.Holo, Row);
            Card(2, "Research", m.Topics[0].Name, "+" + m.Gather + " % gas", -1, Palette.Good, Row);
            var ky = 36 + bh - 12 - 24;
            Key(s, p, 16, ky, (int)cw, 24, "+ Craft", z); Key(s, p, X(1), ky, (int)cw, 24, "+ Study", z); Key(s, p, X(2), ky, (int)cw, 24, "Clear done", z);
        }

        /// <summary>13 Close-up: the room's picture zoomed onto the chosen machine fills the left; on the right the whole room small to pick another, the machine's card, and the three jobs in one line each.</summary>
        static void CloseUp(S s)
        {
            var m = s.M; var p = s.Root; float z = s.Z, rw = Mathf.Round(s.W * (s.Big ? .44f : .36f)), lw = s.W - rw;
            // the small room at the top right: every machine can be tapped there
            float mk = (rw - 20) / s.W, mx = lw + 10, my = 6 - s.H * mk * .12f;
            s.DrawRoom(mx, my, mk, new Rect(lw, 0, rw, s.H * mk * .74f));
            var nb = s.GasBox("neon");
            Kit.Brackets(p, nb.x - 2, nb.y - 2, (int)nb.width + 4, (int)nb.height + 4, 5, Palette.Chosen);
            foreach (var id in new[] { "tanks-xenon", "crafter", "desk", "specimen" }) s.TapAt("small " + id, s.Box(id).height);
            var miniBottom = s.H * mk * .74f;
            // the zoom: the neon collector and its tank in the middle of the left
            var a = s.Px("collector-neon"); var b = s.Px("tanks-neon");
            float cxp = (a.center.x + b.center.x) / 2f, cyp = (a.yMin + b.yMax) / 2f, zk = s.H / (b.yMax - a.yMin + 60) * s.Scale;
            s.DrawRoom(lw / 2f - cxp * zk / s.Scale, s.H / 2f - cyp * zk / s.Scale, zk, new Rect(0, 0, lw, s.H), true);
            Fill(p, lw - 1, 0, 1, s.H, Palette.A(Palette.Holo, .4f));
            Frame(s, !s.Big);
            var nbig = s.GasBox("neon");
            Kit.Brackets(p, nbig.x - 6, nbig.y + 40, (int)nbig.width + 12, (int)nbig.height - 40, 16, Palette.Chosen, 2);
            // the card
            float x = lw + 12, y = miniBottom + 8, w = rw - 24, line = 11 * z; var g = m.UpGas;
            T(p, g.Name + " collector", x, y, Palette.ChosenText, s.Big ? 2 : 1.6f); y += 18 * z;
            for (var l = 1; l <= 10; l++) Fill(p, x + (l - 1) * (w / 10f), y, w / 10f - 3, 5 * z, l <= g.Level ? g.Colour : l == g.Level + 1 ? Palette.A(Palette.White, .55f) : Palette.A(Palette.Holo, .15f));
            y += 8 * z;
            T(p, Amount(g) + "  " + Rate(g), x, y, Palette.Text, z); T(p, "Full in " + g.FullIn, x + w, y, Palette.Dim, z, 1); y += line + 2;
            WordBar(p, x, y, w, 11 * z, m.UpShare, Palette.Chosen, "Level " + m.UpFrom + " → " + m.UpTo, Time(m.UpLeft) + " left", z); y += 15 * z;
            T(p, "Paid " + UpPaid(m), x, y, Palette.Dim, z); y += line;
            if (!s.Big) { T(p, NextStep(m) + ", needs " + m.NextNeeds, x, y, Palette.Dim, z); y += line; }
            y += 4;
            float kw = (w - 6) / 2f;
            Key(s, p, x, y, (int)kw, s.Tap, "Flow", z); Key(s, p, x + kw + 6, y, (int)kw, s.Tap, "Room", z); y += s.Tap + 8;
            Kit.Rule(p, x, y, w, .3f); y += 6;
            T(p, "Craft  " + m.Queue[0].Name + "  " + Time(m.Queue[0].Left), x, y, Palette.Holo, z); y += line;
            T(p, "Research  " + m.StudyPercent + " %  " + Time(m.StudyLeft), x, y, Palette.Good, z); y += line;
            T(p, "Away " + Time(m.Away) + ": " + AwayLine(m), x, y, Palette.Good, z * (s.Big ? .8f : 1f));
        }

        /// <summary>14 Ring: a press on a machine puts a ring of hexagon keys round it (its upgrade, its tank, the flow, back to the room); every other machine shows only a small number.</summary>
        static void Ring(S s)
        {
            s.DrawRoom(); Kit.Dim(s.Root, .25f); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z;
            var c = s.GasBox("neon").center; float r = 92; int hh = 54;
            Img(p, Frames.Ring(.02f), c.x - r, c.y - r, r * 2, r * 2, Palette.A(Palette.Chosen, .55f));
            (string label, string icon, float ang, bool on)[] keys = { ("Upgrade", "Chevron", -120, true), ("Tank", "Lab", -30, false), ("Flow", "Right", 60, false), ("Room", "Close", 150, false) };
            foreach (var (label, icon, ang, on) in keys)
            {
                float kx = c.x + Mathf.Cos(ang * Mathf.Deg2Rad) * r, ky = c.y + Mathf.Sin(ang * Mathf.Deg2Rad) * r, kw = Frames.HexWidth(hh);
                var b = Kit.HexButton(p, kx - kw / 2f, ky - hh / 2f, hh, label, null, z * .9f, icon, .8f);
                b.SetOn(on); s.TapAt("hex " + label, hh);
            }
            // the upgrade key's words
            float ux = c.x + Mathf.Cos(-120 * Mathf.Deg2Rad) * r, uy = c.y + Mathf.Sin(-120 * Mathf.Deg2Rad) * r - hh / 2f - 40;
            Panel(p, ux - 90, uy, 180, 36, Chosen, 4);
            T(p, "Ne " + m.UpFrom + " → " + m.UpTo + ", " + Time(m.UpLeft) + " left", ux, uy + 7, Palette.ChosenText, z, .5f);
            Bar(p, ux - 80, uy + 22, 160, 5, m.UpShare, Palette.Chosen);
            // every other machine: one small number on it
            void Tag(Vector2 at, string text, Color32 col) { if ((at - c).magnitude < r + 40) return; Kit.Banner(p, text, at.x, at.y, col, z * .9f); s.TapAt("tag " + text, 16); }   // none under the ring
            foreach (var g in m.Gases) if (g != m.UpGas) Tag(s.Top("tanks-" + g.Id) - new Vector2(0, 16), Num(g.Amount), g.Colour);
            Tag(s.Top("crafter"), Time(m.Queue[0].Left), Palette.Holo);
            Tag(s.Top("rack") + new Vector2(0, 30), m.Queue.Count + "/" + m.Slots, Palette.Menu);
            Tag(s.Top("store") + new Vector2(0, 30), m.Cells + "/" + m.CellCap, Palette.Menu);
            Tag(s.Top("desk"), m.Study, Palette.Holo);
            Tag(s.Top("specimen") + new Vector2(-30, 60), m.StudyPercent + " %", Palette.Good);
            T(p, "Away " + Time(m.Away) + ":  " + AwayLine(m) + "    Made " + m.Made, 14, s.H - 22, Palette.Good, z, 0, TextLook.Rim);
        }

        /// <summary>15 Radio log: the lab talks to you in a log in the bottom left corner, newest at the bottom: what happened while away, what runs now, what comes next; three soft keys under it.</summary>
        static void RadioLog(S s)
        {
            s.DrawRoom(); Frame(s);
            var m = s.M; var p = s.Root; float z = s.Z, w = 470, h = 200, x = 8, y = s.H - h - 8, line = 13;
            Panel(p, x, y, w, h, FrameStyle.Screen, 6);
            Kit.Brackets(p, x - 3, y - 3, (int)w + 6, (int)h + 6, 10, Palette.A(Palette.Holo, .8f));
            Ico(p, "Lab", x + 14, y + 13, .55f, Palette.Holo); T(p, "Lab log", x + 26, y + 9, Palette.Label, z);
            T(p, "Ch 1   " + m.Place, x + w - 12, y + 9, Palette.Dim, z, 1);
            Kit.Rule(p, x + 10, y + 24, w - 20, .3f);
            (string t, string text, Color32 c)[] log =
            {
                ("-" + Time(m.Away), "You left the lab.", Palette.Dim),
                ("-58 M", m.Recipe[0] + " made (cells " + (m.Cells - 1) + "/" + m.CellCap + ").", Palette.Menu),
                ("-56 M", m.Recipe[0] + " made (cells " + m.Cells + "/" + m.CellCap + ").", Palette.Menu),
                ("-17 M", m.Recipe[1] + " made (parts " + m.Parts + ").", Palette.Menu),
                ("Now", "Came in: " + AwayLine(m), Palette.Good),
                ("Now", UpTitle(m) + ": " + Time(m.UpLeft) + " left.", Palette.Chosen),
                ("Now", m.Queue[0].Name + ": " + Time(m.Queue[0].Left) + " left, 2 waiting.", Palette.Holo),
                ("Now", m.Study + ": " + m.StudyPercent + " %, " + Time(m.StudyLeft) + ".", Palette.Good),
                ("+" + m.G("hydrogen").FullIn, "Hydrogen tank full. Craft cells or it stops.", Palette.Dim),
            };
            var ly = y + 32;
            foreach (var (t, text, c) in log) { T(p, t, x + 66, ly, Palette.A(c, .8f), z, 1); T(p, text, x + 76, ly, c, z); ly += line; }
            T(p, ">", x + 66, ly + 2, Palette.Holo, z, 1); Fill(p, x + 76, ly + 1, 6, 9, Palette.Holo);
            float kw = (w - 20 - 12) / 3f, ky = y + h - 32;
            Key(s, p, x + 10, ky, (int)kw, 24, "Upgrade", z); Key(s, p, x + 16 + kw, ky, (int)kw, 24, "Craft", z, null, true); Key(s, p, x + 22 + kw * 2, ky, (int)kw, 24, "Research", z);
        }
    }
}
