using System;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Graphics section of the Settings screen, two tabs: Picture (anti-aliasing, quality) and Interface (UI scale). Each setting is a row of the table, its name on the left and
    /// its choices on the right, the one in use lit. A press applies at once and writes the choice down (<see cref="GraphicsPrefs"/>). Built from the kit only; the keys are at least
    /// <c>tapMin</c> high on a phone.</summary>
    static class GraphicsPane
    {
        public static readonly string[] Tabs = { "Picture", "Interface" };

        public static void Build(RectTransform pane, bool big, int tapMin, int tab)
        {
            float zf = big ? 1.6f : 1f;
            int bh = big ? tapMin : 24, gap = big ? 8 : 4, y = 0, w = (int)pane.sizeDelta.x;
            if (tab == 0)
            {
                Row(pane, "Anti-aliasing", "Smooth edges", new[] { "Off", "FXAA", "MSAA 2x", "MSAA 4x" }, (int)GraphicsPrefs.AntiAliasing, i => GraphicsPrefs.Set((GraphicsPrefs.Aa)i), ref y, zf, bh, gap, w);
                Row(pane, "Quality", "Sharpness of the 3D", new[] { "Low", "Medium", "High" }, (int)GraphicsPrefs.Detail, i => GraphicsPrefs.Set((GraphicsPrefs.Quality)i), ref y, zf, bh, gap, w);
                Note(pane, "Quality is how sharp the 3D picture is. MSAA smooths edges well and costs more on a phone.", y + gap, zf, w);
                return;
            }
            // on a phone Small is not offered: its keys are already as small as a finger allows (UiScale.Factor)
            var scales = big ? new[] { UiScale.Choice.Auto, UiScale.Choice.Normal, UiScale.Choice.Large } : new[] { UiScale.Choice.Auto, UiScale.Choice.Small, UiScale.Choice.Normal, UiScale.Choice.Large };
            var names = new string[scales.Length];
            for (var i = 0; i < scales.Length; i++) names[i] = scales[i].ToString();
            Row(pane, "UI scale", "Size of the screens", names, Mathf.Max(0, Array.IndexOf(scales, GraphicsPrefs.Gui)), i => GraphicsPrefs.Set(scales[i]), ref y, zf, bh, gap, w);
            Note(pane, "The settings apply at once and stay on this device.", y + gap, zf, w);
        }

        /// <summary>One row of the table: name and a dim line about it on the left, the choices on the right, a rule under it. On a narrow page the choices go under the name.</summary>
        static void Row(RectTransform pane, string title, string about, string[] names, int chosen, Action<int> pick, ref int y, float zf, int bh, int gap, int w)
        {
            var keys = 0;
            foreach (var n in names) keys += Kit.KeyWidth(n, zf, bh * 2) + gap;
            var under = keys > w * .62f;
            int words = Mathf.RoundToInt(20 * zf), rowH = under ? words + gap + bh : Mathf.Max(bh, words) + 2 * gap;
            float ty = y + (under ? gap : (rowH - words) / 2f);
            Kit.Text(pane, title, 4, ty, Palette.Text, zf);
            Kit.Text(pane, about, 4, ty + 11 * zf, Palette.Dim, .9f * zf);
            var top = under ? y + gap + words + gap / 2 : y + (rowH - bh) / 2;
            Kit.Tabs(pane, under ? 4 : w - keys + gap, top, bh, names, chosen, pick, zf, gap);
            y += rowH;
            Kit.Rule(pane, 0, y, w);
            y += gap + 1;
        }

        static void Note(RectTransform pane, string text, int y, float zf, int w)
        {
            foreach (var line in Wrap(text, w - 8, zf))
            {
                Kit.Text(pane, line, 4, y, Palette.Dim, zf);
                y += Mathf.RoundToInt(12 * zf);
            }
        }

        static System.Collections.Generic.List<string> Wrap(string text, int width, float size)
        {
            var lines = new System.Collections.Generic.List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && UiFont.Width(next, size) > width) { lines.Add(line); line = word; }
                else line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
