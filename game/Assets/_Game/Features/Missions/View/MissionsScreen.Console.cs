using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Missions.Sim;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.View
{
    /// <summary>The right side of the Active tab on a desktop: the holo table on top, under it which order this is, its title, the briefing in two columns (Situation and Mission; Conditions, Support and Payment)
    /// and the keys at the foot of the left one. The picture takes the height the tallest briefing of the orders taken leaves, so choosing another one changes only its words and the hologram. A column longer
    /// than its room scrolls (a low window); with no room for the table the briefing is one column (MissionsDetail.cs).</summary>
    public sealed partial class MissionsScreen
    {
        const int Over = 32;   // the lines over the columns: which order, its title

        /// <summary>The height of the table's picture: what the tallest briefing of the orders taken leaves of the page, in steps so a line more or less does not move it, never under 120 nor over 62 %.</summary>
        int TableHeight(in Orders o, int page, int w)
        {
            var need = 40 * z;
            if (MissionsFeature.Current(view.Data, o) != null) need = Mathf.Max(need, Tall(o, MissionsFeature.Main, w));
            for (var i = 0; i < o.Active.Count; i++) need = Mathf.Max(need, Tall(o, MissionsFeature.Contract(i), w));
            var free = (page - 6 * z - need - Over * z) / (8 * z) * (8 * z);
            return Mathf.Clamp(free, 120 * z, page * 62 / 100);
        }

        /// <summary>How high the two columns of an order are: written into a rect that is thrown away at once.</summary>
        int Tall(in Orders o, string key, int w)
        {
            var b = Read(o, key);
            int gap = 16 * z, cw = (w - gap) / 2;
            var page = Kit.Rect("Measure", root, 0, 0, w, 0);
            into = page;
            var left = Story(o, b, 0, 0, cw) + 2 * z + KeysHigh(Keys(o, b), cw, out _);
            var right = Terms(o, b, 0, 0, w - cw - gap);
            into = null;
            DestroyImmediate(page.gameObject);
            return Mathf.Max(left, right);
        }

        /// <summary>The height the keys take under a column <paramref name="cw"/> wide, and how many stand in a row.</summary>
        int KeysHigh(List<Act> keys, int cw, out int perRow)
        {
            var gap = 6 * z;
            var longest = 0;
            foreach (var k in keys) longest = Mathf.Max(longest, UiFont.WidthUnits(k.Label, z) + 8 * z);
            perRow = Mathf.Clamp((cw + gap) / (longest + gap), 1, keys.Count);
            if (perRow < keys.Count) perRow = (keys.Count + 1) / 2;   // two even rows
            var rows = (keys.Count + perRow - 1) / perRow;
            return rows * rh + (rows - 1) * gap;
        }

        /// <summary>From x to the right edge (w wide): <paramref name="top"/> is under the tabs, <paramref name="bottom"/> the foot of the page.</summary>
        void Console(in Orders o, int x, int top, int w, int bottom)
        {
            var high = TableHeight(o, bottom, w);
            var shown = ShowTable(o, x, 0, w, high);
            var y = shown ? high + 6 * z : top;
            if (chosen == null)
            {
                if (shown) BuildPlates();
                NoOrder(x, y, w);
                return;
            }
            if (!shown) { Detail(o, x, top, w, bottom - top); return; }
            var b = Read(o, chosen);
            BuildPlates();
            Kit.Text(root, Crumb(b), x, y, Palette.Dim, z);
            Kit.Text(root, b.Title, x, y + 11 * z, Palette.White, 2 * z);
            y += Over * z;

            int gap = 16 * z, cw = (w - gap) / 2;
            var keys = Keys(o, b);
            var kgap = 6 * z;
            var keysHigh = KeysHigh(keys, cw, out var perRow);
            var bw = Mathf.Min(110 * z, (cw - (perRow - 1) * kgap) / perRow);
            for (var i = 0; i < keys.Count; i++)
            {
                var k = keys[i];
                var key = Kit.Button(root, x + i % perRow * (bw + kgap), bottom - keysHigh + i / perRow * (rh + kgap), bw, rh, k.Label, k.Click, z);
                if (!k.Enabled) key.Interactable = false;
                key.SetOn(k.On);
            }

            var left = Column("Briefing left", x, y, cw, bottom - keysHigh - 2 * z - y);
            into = left.Content;
            left.SetContentHeight(Story(o, b, 0, 0, cw) - 4 * z);
            var right = Column("Briefing right", x + cw + gap, y, w - cw - gap, bottom - y);
            into = right.Content;
            right.SetContentHeight(Terms(o, b, 0, 0, w - cw - gap) - 4 * z);
            into = null;
        }

        UiScroll Column(string name, int x, int y, int w, int h)
        {
            var scroll = UiScroll.Make(root, x, y, w, Mathf.Max(0, h));
            scroll.Viewport.name = name;
            return scroll;
        }

        void NoOrder(int x, int y, int w)
        {
            Kit.Text(root, "No orders. Take a contract.", x + w / 2f, y + 8 * z, Palette.Dim, 2 * z, .5f);
            Kit.Button(root, x + w / 2 - 70 * z, y + 34 * z, 140 * z, rh, "Contracts", () => Show(TabContracts), z);
        }
    }
}
