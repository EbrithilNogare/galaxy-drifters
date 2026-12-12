using System;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Graphics section of the Settings screen: one row of buttons for each choice (anti-aliasing, quality, UI scale), the one in use lit. A press applies at once and writes the choice down
    /// (<see cref="GraphicsPrefs"/>). Built from the kit only; the buttons are at least <c>tapMin</c> high on a phone.</summary>
    static class GraphicsPane
    {
        public static void Build(RectTransform pane, bool big, int tapMin)
        {
            int z = big ? 2 : 1, bh = big ? tapMin : 24, gap = 4 * z, y = 0;
            Row(pane, "Anti-aliasing", new[] { "Off", "FXAA", "MSAA 2x", "MSAA 4x" }, (int)GraphicsPrefs.AntiAliasing, i => GraphicsPrefs.Set((GraphicsPrefs.Aa)i), ref y, z, bh, gap);
            Row(pane, "Quality", new[] { "Low", "Medium", "High" }, (int)GraphicsPrefs.Detail, i => GraphicsPrefs.Set((GraphicsPrefs.Quality)i), ref y, z, bh, gap);
            // on a phone Small is not offered: its buttons are already as small as a finger allows (UiScale.Factor)
            var scales = big ? new[] { UiScale.Choice.Auto, UiScale.Choice.Normal, UiScale.Choice.Large } : new[] { UiScale.Choice.Auto, UiScale.Choice.Small, UiScale.Choice.Normal, UiScale.Choice.Large };
            var names = new string[scales.Length];
            for (var i = 0; i < scales.Length; i++) names[i] = scales[i].ToString();
            Row(pane, "UI scale", names, Mathf.Max(0, System.Array.IndexOf(scales, GraphicsPrefs.Gui)), i => GraphicsPrefs.Set(scales[i]), ref y, z, bh, gap);
            var chars = Mathf.Max(10, (int)pane.sizeDelta.x / (7 * z));
            foreach (var line in Wrap("Quality is how sharp the 3D picture is. MSAA smooths edges well and costs more on a phone.", chars))
            {
                Kit.Text(pane, line, 0, y + gap, Palette.Dim, z);
                y += 9 * z;
            }
        }

        static System.Collections.Generic.List<string> Wrap(string text, int chars)
        {
            var lines = new System.Collections.Generic.List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > chars) { lines.Add(line); line = word; }
                else line = line.Length == 0 ? word : line + " " + word;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        static void Row(RectTransform pane, string title, string[] names, int chosen, Action<int> pick, ref int y, int z, int bh, int gap)
        {
            Kit.Text(pane, title, 0, y, Palette.CoinText, z);
            y += 7 * z + gap;
            var x = 0;
            for (var i = 0; i < names.Length; i++)
            {
                var index = i;
                int w = PixelFont.Width(PixelFont.Normalize(names[i]), z) + 2 * (Shapes.Tip(0, bh) + 8 * z);
                var button = Kit.Button(pane, x, y, w, bh, names[i], () => pick(index), z);
                button.SetOn(i == chosen);
                x += w + gap;
            }
            y += bh + 3 * gap;
        }
    }
}
