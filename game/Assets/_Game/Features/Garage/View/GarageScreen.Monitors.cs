using System.Globalization;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Garage.View
{
    /// <summary>What the Dry dock's three monitors show (world-space canvases over their faces, <see cref="GarageDock.Monitor"/>): the main one the class shown against the ship you fly, stat by stat as bars whose end is the best any class has
    /// (grey your ship's value, then green where the one shown is better, red where it is worse); the left one what it is (name, size and role, its state, its length, the level it needs); the right one your hangar (level, lode, ships) and what is going on
    /// (the robots at work, the Sim's refusal, the line about the loss).</summary>
    public sealed partial class GarageScreen
    {
        /// <summary>The canvases' widths in their own units: the main monitor is 2 : 1, the side ones 4 : 3 (art/specs/place_garage.md).</summary>
        const float MainUnits = 160f, SideUnits = 100f;
        const int StatRows = 5;

        void Monitors()
        {
            if (dock == null || !dock.Alive) return;
            var ship = Find(chosen);
            var flown = Find(Flying) ?? ship;
            Compare(dock.Monitor("main", MainUnits), ship, flown);
            About(dock.Monitor("left", SideUnits), ship);
            Yours(dock.Monitor("right", SideUnits));
            dock.Layer();
        }

        /// <summary>The class's numbers as the old requisition form listed them, all of them more is better: HP, cargo, how many modules' cells its grid has, engine slots, laser slots. No speed: a ship has none without engines (the user, card #479).</summary>
        (string name, float value, string text)[] Stats(ShipClass c)
        {
            var s = c.Shape;
            var cells = s.W * s.H * Mathf.Max(1, s.Floors);
            return new (string, float, string)[]
            {
                ("HP", c.Hull, c.Hull.ToString(CultureInfo.InvariantCulture)), ("Cargo", c.Cargo, UiWords.Spaced(c.Cargo)),
                ("Grid", cells, cells.ToString(CultureInfo.InvariantCulture)), ("Engines", s.Engines, s.Engines.ToString(CultureInfo.InvariantCulture)),
                ("Laser slots", s.Outer, s.Outer.ToString(CultureInfo.InvariantCulture)),
            };
        }

        /// <summary>Each stat's best over all classes: where its bar ends, so the bars keep their scale while the classes are stepped through.</summary>
        float[] Best()
        {
            var best = new float[StatRows];
            foreach (var c in classes) { var s = Stats(c); for (var i = 0; i < best.Length; i++) best[i] = Mathf.Max(best[i], s[i].value); }
            return best;
        }

        void Compare(RectTransform into, ShipClass ship, ShipClass flown)
        {
            if (into == null) return;
            float mw = into.sizeDelta.x, mh = into.sizeDelta.y;
            Frame(into, mw, mh);
            var title = ship.Id == flown.Id ? "The ship you fly" : "Against your " + flown.Name;
            Kit.Text(into, title, 6, 5, Palette.Label, Fit(title, mw - 12f, .9f));
            float top = 18f, step = (mh - top - 4f) / StatRows;
            Bars(into, Stats(ship), Stats(flown), Best(), StatRows, 6f, top, mw - 12f, step, Mathf.Min(.85f, (step - 4f) / UiFont.Cap), 1f, true);
        }

        /// <summary>The first <paramref name="rows"/> numbers of the class shown against the ship you fly, a row each from (x, top), <paramref name="width"/> wide, <paramref name="step"/> apart: the name, a bar ending at <paramref name="best"/> (grey your ship's value,
        /// then green where the one shown is longer, red where it is shorter) and its value in the same colour, with the difference after it; <paramref name="stacked"/>: the bar under the name and the value, as wide as the row. <paramref name="unit"/> is how many units the bars' fixed sizes are (the GUI's size factor).</summary>
        static void Bars(RectTransform into, (string name, float value, string text)[] mine, (string name, float value, string text)[] yours, float[] best, int rows, float x, float top, float width, float step, float size, float unit, bool stacked = false)
        {
            rows = Mathf.Min(rows, mine.Length);
            float barH = Mathf.Max(2f, Mathf.Round(Mathf.Min(step * .45f, UiFont.Cap * size * .8f))), labelW = 0f, valueW = 0f;
            var values = new string[rows];
            for (var i = 0; i < rows; i++) { labelW = Mathf.Max(labelW, UiFont.Width(mine[i].name, size)); 
                var more = Mathf.RoundToInt(mine[i].value) - Mathf.RoundToInt(yours[i].value);
                values[i] = more == 0 ? mine[i].text : mine[i].text + (more > 0 ? " +" : " -") + UiWords.Spaced(Mathf.Abs(more));
                if (stacked && UiFont.Width(mine[i].name, size) + UiFont.Width(values[i], size) + 4f * unit > width) values[i] = mine[i].text;   // a narrow card: no room for the difference
                valueW = Mathf.Max(valueW, UiFont.Width(values[i], size));
            }
            var gap = 3f * unit;
            if (stacked && UiFont.Cap * size + gap + barH > step) { gap = unit; barH = Mathf.Max(2f, step - UiFont.Cap * size - 2f * unit); }   // a low monitor: a thinner bar, closer under its words
            float x0 = stacked ? x : x + labelW + 5f * unit, bw = stacked ? width : x + width - x0 - valueW - 5f * unit;
            for (var i = 0; i < rows; i++)
            {
                float y = top + i * step, a = mine[i].value, b = yours[i].value, most = Mathf.Max(1e-3f, best[i]), by = stacked ? y + UiFont.Cap * size + gap : y + (UiFont.Cap * size - barH) / 2f;
                Kit.Text(into, mine[i].name, x, y, Palette.Dim, size);
                Bar(into, x0, by, bw, barH, Palette.A(Palette.Dim, .25f));   // the track
                Bar(into, x0, by, bw * b / most, barH, Palette.A(Palette.Text, .55f));   // grey: the ship you fly
                if (a > b) Bar(into, x0 + bw * b / most, by, bw * (a - b) / most, barH, Palette.Good);
                else if (a < b) Bar(into, x0 + bw * a / most, by, bw * (b - a) / most, barH, Palette.Bad);
                Kit.Text(into, values[i], x + width, y, a > b ? Palette.Good : a < b ? Palette.Bad : Palette.Text, size, 1f);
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
            var need = lost ? "Repair " + UiWords.Spaced(GarageFeature.PriceFor(view.Driver.Sim.World, view.Player, ship, true, GarageTuning.Of(view.Data))) + UiWords.LD : locked ? "Needs level " + ship.Level : "Level " + ship.Level;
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
