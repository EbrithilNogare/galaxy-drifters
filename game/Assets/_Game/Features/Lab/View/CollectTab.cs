using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Lab.View
{
    /// <summary>The Collect tab, the user's "Tube bench": four tall glass tubes side by side (the gas in each glows to the height of its tank, with marks at a quarter, a half and three quarters, the symbol above, the amount and level below),
    /// a press chooses one. Under them the chosen collector in words: its rate an hour with the place and the research counted, the time until it is full, and what it does not have yet (a level it opens at). Its next level, cost and the
    /// Upgrade key sit in a card under the list that is always whole (the list above it scrolls).</summary>
    public sealed partial class LabScreen
    {
        int CollectTab(LabRoom room, Transform parent)
        {
            var plan = room.Plan;
            int gap = 6, tubeW = (rw - gap * (plan.Gases + 1)) / plan.Gases, tubeH = big ? 190 : 124;
            for (var g = 0; g < plan.Gases; g++) Tube(room, parent, g, gap + g * (tubeW + gap), tubeW, tubeH);
            var y = tubeH + 8;
            var part = plan.PartOf(chosen);
            if (part < 0 || part >= plan.Gases) return y;
            var colour = GasColor(chosen);
            Txt(parent, plan.GasName[part] + (room.Level[part] == 0 ? "" : "  Level " + room.Level[part]), 6, y, room.Level[part] == 0 ? Palette.Dim : colour);
            y += Line + 2;
            if (room.Level[part] == 0) { Txt(parent, "Opens at level " + plan.Opens[part] + ".", 6, y, Palette.Dim); return y + Line + 4; }
            var rate = Txt(parent, "", 6, y, Palette.White);
            var full = Txt(parent, "", rw - 6, y, Palette.Good, 1f);
            var last = long.MinValue;
            live.Add(r =>
            {
                var perHour = LabText.PerHour(r, part, r.Level[part]);
                var toFull = r.TicksToFull(part);
                var sig = Mix(Mix(perHour, Seconds(toFull)), r.Place);
                if (sig == last) return;
                last = sig;
                rate.Text = "+" + perHour + " an hour";
                full.Text = toFull == 0 ? "Full" : toFull < 0 ? "Not gathering" : "Full in " + LabText.Time(toFull);
            });
            y += Line + 2;
            Txt(parent, "Place " + plan.PlaceId[room.Place] + " x" + (plan.PlacePercent[room.Place] / 100f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ", research +" + room.GatherPercent + " percent", 6, y, Palette.Dim);
            return y + Line + 6;
        }

        /// <summary>One tube of the bench at x: its card, the symbol, the glass with the gas in it and the marks, the amount and the level.</summary>
        void Tube(LabRoom room, Transform parent, int g, int x, int width, int height)
        {
            var plan = room.Plan;
            var id = plan.GasId[g];
            var card = Kit.Card(parent, x, 0, width, height, 4, chosen == id ? Orange : Plain);
            Clickable(card, () => Pick(id));
            var colour = room.Level[g] == 0 ? Palette.Dim : GasColor(id);
            var small = big ? 1.2f : 1f;
            Kit.Text(card.transform, symbols.TryGetValue(id, out var sym) ? sym : plan.GasName[g], width / 2f, 5, colour, small, .5f);
            int top = 5 + Line + 2, glassW = Mathf.Min(width - 16, 30 * z), glassH = height - top - 2 * Line - 10;
            var glass = Kit.Card(card.transform, (width - glassW) / 2, top, glassW, glassH, 4, FrameStyle.Field);
            var fill = Kit.Rect("Gas", glass.transform, 1, 1, glassW - 2, glassH - 2).gameObject.AddComponent<UiRects>();
            fill.raycastTarget = false;
            var marks = Kit.Rect("Marks", glass.transform, 1, 1, glassW - 2, glassH - 2).gameObject.AddComponent<UiRects>();
            marks.raycastTarget = false;
            for (var k = 1; k <= 3; k++) marks.Add(glassW - 2 - 7, (glassH - 2) * k / 4, 6, 1, Palette.A(Palette.Ink, .55f));   // the marks on the glass
            var amount = Kit.Text(card.transform, "", width / 2f, height - 2 * Line - 4, room.Level[g] == 0 ? Palette.Dim : Palette.White, small, .5f);
            Kit.Text(card.transform, room.Level[g] == 0 ? "Level " + plan.Opens[g] : "L" + room.Level[g], width / 2f, height - Line - 3, Palette.Dim, small, .5f);
            var last = -1; var lastUnits = -1;
            live.Add(r =>
            {
                var share = r.Capacity(g) == 0 ? 0f : (float)((double)r.Gas[g] / r.Capacity(g));
                var filled = Mathf.RoundToInt((glassH - 2) * Mathf.Clamp01(share));
                if (filled != last)
                {
                    last = filled;
                    fill.Clear();
                    if (filled > 0)
                    {
                        fill.Add(0, glassH - 2 - filled, glassW - 2, filled, Palette.A(GasColor(id), .78f));
                        fill.Add(0, glassH - 2 - filled, glassW - 2, Mathf.Min(2, filled), Color32.Lerp(GasColor(id), Palette.White, .6f));   // the surface
                    }
                }
                var units = r.Units(g);
                if (units != lastUnits) { lastUnits = units; amount.Text = r.Level[g] == 0 ? "" : units + "/" + (int)(r.Capacity(g) / LabPlan.Unit); }
            });
        }
    }
}
