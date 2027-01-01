using System.Globalization;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>What the Dry dock's three monitors show (world-space canvases over their faces, <see cref="GarageDock.Monitor"/>): the main one the class shown against the ship you fly, number by number: from yours, to its own, and the change (after a loss why it was lost, <see cref="Report"/>);
    /// the left one what it is (name, size and role, its state, its length, the level it needs); the right one your hangar (level, lode, ships) and what is going on
    /// (the robots at work, the Sim's refusal, the line about the loss).</summary>
    public sealed partial class GarageScreen
    {
        /// <summary>The canvases' widths in their own units: the main monitor is 2 : 1, the side ones 4 : 3 (art/specs/place_garage.md).</summary>
        const float MainUnits = 160f, SideUnits = 100f;
        const int StatRows = 4;

        void Monitors()
        {
            if (dock == null || !dock.Alive) return;
            var ship = Find(chosen);
            var flown = Find(Flying) ?? ship;
            if (GarageLoss.Why(chosen, Hangar.Version) is { } why) Report(dock.Monitor("main", MainUnits), why);
            else Compare(dock.Monitor("main", MainUnits), ship, flown);
            About(dock.Monitor("left", SideUnits), ship);
            Yours(dock.Monitor("right", SideUnits));
            dock.Layer();
        }

        /// <summary>The class's numbers as the old requisition form listed them, all of them more is better: HP, how many modules' cells its grid has, engine slots, laser slots. No speed and no cargo: those come from modules (the user, card #479).</summary>
        (string icon, string name, float value, string text)[] Stats(ShipClass c)
        {
            var s = c.Shape;
            var cells = s.W * s.H * Mathf.Max(1, s.Floors);
            return new (string, string, float, string)[]
            {
                ("Hp", "HP", c.Hull, UiWords.Spaced(c.Hull)),
                ("Grid", "Grid", cells, cells.ToString(CultureInfo.InvariantCulture)), ("Engine", "Engines", s.Engines, s.Engines.ToString(CultureInfo.InvariantCulture)),
                ("Laser", "Laser slots", s.Outer, s.Outer.ToString(CultureInfo.InvariantCulture)),
            };
        }

        /// <summary>Each stat's best over all classes: where its bar ends, so the bars keep their scale while the classes are stepped through.</summary>
        float[] Best()
        {
            var best = new float[StatRows];
            foreach (var c in classes) { var s = Stats(c); for (var i = 0; i < best.Length; i++) best[i] = Mathf.Max(best[i], s[i].value); }
            return best;
        }

        /// <summary>The class shown against the ship you fly (the user's pick, card #484), a row per number: icon and name, your ship's value, an arrow, the new value large (green better, red worse, white the same) and the change at the end.
        /// The ship you fly itself: only its values. The two columns on the right get smaller together when the longest pair would touch.</summary>
        void Compare(RectTransform into, ShipClass ship, ShipClass flown)
        {
            if (into == null) return;
            float mw = into.sizeDelta.x, mh = into.sizeDelta.y;
            Frame(into, mw, mh);
            var own = ship.Id == flown.Id;
            var title = own ? "The ship you fly" : "Against your " + flown.Name;
            Kit.Text(into, title, 7, 6, Palette.Label, Fit(title, mw - 14f, .85f));
            var mine = Stats(ship);
            var yours = Stats(flown);
            const float top = 16f, from = 78f, to = 95f, name = .6f, old = .75f, change = .7f;
            float step = (mh - top - 5f) / StatRows, right = mw - 7f, big = Mathf.Min(1.05f, (step - 4f) / UiFont.Cap), k = 1f;
            for (var i = 0; i < StatRows; i++) k = Mathf.Min(k, (right - to - 4f) / (UiFont.Width(mine[i].text, big) + UiFont.Width(Change(mine[i].value, yours[i].value), change)));
            for (var i = 0; i < StatRows; i++)
            {
                var more = mine[i].value - yours[i].value;
                var colour = own || more == 0f ? Palette.White : more > 0f ? Palette.Good : Palette.Bad;
                var middle = top + (i + .5f) * step;
                void Word(string text, float x, float size, Color32 c, float align = 0f) => Kit.Text(into, text, x, middle - UiFont.Cap * size / 2f, c, size, align);
                if (i > 0) Bar(into, 6f, top + i * step - .2f, mw - 12f, .4f, Palette.A(Palette.Holo, .2f));
                Kit.Icon(into, mine[i].icon, 10.5f, middle, 8f / Icons.Size).color = Palette.Label;
                Word(mine[i].name, 17f, name, Palette.Label);
                if (own) { Word(mine[i].text, right, big, colour, 1f); continue; }
                Word(yours[i].text, from, old, Palette.Dim, 1f);
                Kit.Icon(into, "Arrow", (from + to) / 2f, middle, 11f / Icons.Size).color = Palette.Dim;
                Word(mine[i].text, to, big * k, colour);
                Word(Change(mine[i].value, yours[i].value), right, change * k, more == 0f ? Palette.Dim : colour, 1f);
            }
        }

        /// <summary>How much more (or less) <paramref name="mine"/> is, in words.</summary>
        static string Change(float mine, float yours)
        {
            var more = Mathf.RoundToInt(mine) - Mathf.RoundToInt(yours);
            return more == 0 ? "same" : (more > 0 ? "+" : "-") + UiWords.Spaced(Mathf.Abs(more));
        }

        /// <summary>The first <paramref name="rows"/> numbers of the class shown against the ship you fly on a small card, a row each from (x, top), <paramref name="width"/> wide, <paramref name="step"/> apart: the name, its value with the difference after it, and under them
        /// a bar ending at <paramref name="best"/> (grey your ship's value, then green where the one shown is longer, red where it is shorter). <paramref name="unit"/> is how many units the bars' fixed sizes are (the GUI's size factor).</summary>
        static void Bars(RectTransform into, (string icon, string name, float value, string text)[] mine, (string icon, string name, float value, string text)[] yours, float[] best, int rows, float x, float top, float width, float step, float size, float unit)
        {
            float barH = Mathf.Max(2f, Mathf.Round(Mathf.Min(step * .45f, UiFont.Cap * size * .8f))), gap = 3f * unit;
            if (UiFont.Cap * size + gap + barH > step) { gap = unit; barH = Mathf.Max(2f, step - UiFont.Cap * size - 2f * unit); }   // a low card: a thinner bar, closer under its words
            for (var i = 0; i < rows; i++)
            {
                float y = top + i * step, a = mine[i].value, b = yours[i].value, most = Mathf.Max(1e-3f, best[i]), by = y + UiFont.Cap * size + gap;
                var text = a == b ? mine[i].text : mine[i].text + " " + Change(a, b);
                if (UiFont.Width(mine[i].name, size) + UiFont.Width(text, size) + 4f * unit > width) text = mine[i].text;   // a narrow card: no room for the difference
                Kit.Text(into, mine[i].name, x, y, Palette.Dim, size);
                Bar(into, x, by, width, barH, Palette.A(Palette.Dim, .25f));   // the track
                Bar(into, x, by, width * b / most, barH, Palette.A(Palette.Text, .55f));   // grey: the ship you fly
                if (a > b) Bar(into, x + width * b / most, by, width * (a - b) / most, barH, Palette.Good);
                else if (a < b) Bar(into, x + width * a / most, by, width * (b - a) / most, barH, Palette.Bad);
                Kit.Text(into, text, x + width, y, a > b ? Palette.Good : a < b ? Palette.Bad : Palette.Text, size, 1f);
            }
        }

        void About(RectTransform into, ShipClass ship)
        {
            if (into == null) return;
            float mw = into.sizeDelta.x, mh = into.sizeDelta.y;
            Frame(into, mw, mh);
            var g = Hangar;
            var locked = Level < ship.Level && !g.Owns(ship.Id) && !g.HasLost(ship.Id);
            var status = Status(ship, out var colour);
            if (locked) { status = UiWords.Spaced(ship.Price) + UiWords.LD; colour = Palette.Dim; }   // the level it needs has its own line
            var lost = g.HasLost(ship.Id);
            var metres = Mathf.Round(ship.Length * LampTuning.Of(view.Data).CellMetres);
            float y = 5f, nameSize = Fit(ship.Name, mw - 12f, 1.8f);
            Kit.Text(into, "Vessel", 6, y, Palette.Label, .7f); y += 9f;
            Kit.Text(into, ship.Name, 6, y, Palette.White, nameSize, 0, TextLook.Glow); y += UiFont.Cap * nameSize + 4f;
            var kind = ship.Size + " / " + ship.Role;
            Kit.Text(into, kind, 6, y, Palette.Label, Fit(kind, mw - 12f, .8f)); y += 11f;
            Kit.Text(into, status, 6, y, colour, Fit(status, mw - 12f, 1.1f)); y += 12f;
            var size = metres.ToString("0", CultureInfo.InvariantCulture) + " m long";
            Kit.Text(into, size, 6, y, Palette.Dim, Fit(size, mw - 12f, .75f)); y += 9f;
            var need = lost ? "Back " + WaitWords(ship.Id) : locked ? "Needs level " + ship.Level : "Level " + ship.Level;
            Kit.Text(into, need, 6, y, lost || locked ? Palette.Bad : Palette.Dim, Fit(need, mw - 12f, .75f));
        }

        void Yours(RectTransform into)
        {
            if (into == null) return;
            float mw = into.sizeDelta.x, mh = into.sizeDelta.y;
            Frame(into, mw, mh);
            var g = Hangar;
            float y = 5f;
            Kit.Text(into, "Your hangar", 6, y, Palette.Label, .7f); y += 12f;
            var rows = new (string, string, Color32)[] { ("Level", Level.ToString(CultureInfo.InvariantCulture), Palette.Text), ("Lode", UiWords.Spaced(Lode) + UiWords.LD, Palette.LodeText), ("Ships", (g.Owned == null ? 0 : g.Owned.Count).ToString(CultureInfo.InvariantCulture), Palette.Text) };
            foreach (var (name, value, colour) in rows)
            {
                Kit.Text(into, name, 6, y, Palette.Dim, .8f);
                Kit.Text(into, value, mw - 6f, y, colour, Fit(value, mw - 40f, .8f), 1f);
                y += 10f;
            }
            y += 4f;
            string line; Color32 tone;
            if (Working(out _)) { line = "Robots at work"; tone = Palette.AmberInk; }
            else if (g.Message != null) { line = g.Message; tone = Palette.Bad; }
            else { line = GarageLoss.Shown(chosen, g.Version); tone = Palette.Normal; }
            if (line == null) return;
            var size = .7f;
            while (size > .5f && y + UiWords.Wrap(line, mw - 12f, size).Count * 13f * size > mh - 2f) size -= .05f;   // a long line is written smaller, so all of it is on the monitor
            foreach (var l in UiWords.Wrap(line, mw - 12f, size)) { if (y > mh - 13f * size) break; Kit.Text(into, l, 6, y, tone, size); y += 13f * size; }
        }

        /// <summary>Thin brackets in the corners of a monitor, the GUI's mark on the room's screens.</summary>
        static void Frame(RectTransform into, float mw, float mh) => Kit.Brackets(into, 2, 2, (int)mw - 4, (int)mh - 4, 6, Palette.A(Palette.Holo, .6f), 1);

        static float Fit(string text, float width, float most) => Mathf.Min(most, width / Mathf.Max(1f, UiFont.Width(text, 1f)));

        static void Bar(RectTransform into, float x, float y, float bw, float bh, Color32 colour)
        {
            if (bw <= 0f) return;
            var image = Kit.Rect("Bar", into, x, y, Mathf.Max(1.5f, bw), bh).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
        }
    }
}
