using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Graphics section of the Settings screen, one list (decisions 2026-12-13 "Settings are one level"): the preset (Low, Medium, High, Ultra, Custom), anti-aliasing, quality, glow and UI scale. A preset sets
    /// anti-aliasing, quality and glow together; a change of one of those alone lights the preset that matches, or Custom. Each setting is a row of the table, its name on the left and
    /// its choices on the right, the one in use lit at once. A press applies at once and writes the choice down (<see cref="GraphicsPrefs"/>). Built from the kit only; the keys are at least
    /// <c>tapMin</c> high on a phone.</summary>
    static class GraphicsPane
    {
        static List<UiButton> presetKeys, aaKeys, qualityKeys, glowKeys;

        /// <summary>Lights the keys of what is chosen now: a preset changes three rows, a row changes the preset.</summary>
        static void Sync()
        {
            var p = GraphicsPrefs.Preset();
            Light(presetKeys, p < 0 ? presetKeys.Count - 1 : p);
            Light(aaKeys, (int)GraphicsPrefs.AntiAliasing);
            Light(qualityKeys, (int)GraphicsPrefs.Detail);
            Light(glowKeys, (int)GraphicsPrefs.Glow);
        }

        static void Light(List<UiButton> keys, int on) { for (var i = 0; i < keys.Count; i++) if (keys[i]) keys[i].SetOn(i == on); }
        public static void Build(RectTransform pane, bool big, int tapMin)
        {
            float zf = big ? 1.6f : 1f;
            int bh = big ? tapMin : 24, gap = big ? 8 : 4, y = 0, w = (int)pane.sizeDelta.x;
            var presets = GraphicsPrefs.PresetNames();
            var keys = new string[presets.Length + 1];
            for (var i = 0; i < presets.Length; i++) keys[i] = char.ToUpperInvariant(presets[i][0]) + presets[i].Substring(1);
            keys[presets.Length] = "Custom";
            presetKeys = Row(pane, "Preset", "All of the three below at once", keys, 0, i => { if (i < presets.Length) GraphicsPrefs.SetPreset(i); Sync(); }, ref y, zf, bh, gap, w);
            aaKeys = Row(pane, "Anti-aliasing", "Smooth edges", new[] { "Off", "FXAA", "MSAA 2x", "MSAA 4x" }, 0, i => { GraphicsPrefs.Set((GraphicsPrefs.Aa)i); Sync(); }, ref y, zf, bh, gap, w);
            qualityKeys = Row(pane, "Quality", "Sharpness of the 3D", new[] { "Low", "Medium", "High" }, 0, i => { GraphicsPrefs.Set((GraphicsPrefs.Quality)i); Sync(); }, ref y, zf, bh, gap, w);
            glowKeys = Row(pane, "Glow", "Soft light round what shines", new[] { "Off", "Low", "High" }, 0, i => { GraphicsPrefs.Set((GlowLevel)i); Sync(); }, ref y, zf, bh, gap, w);
            Sync();
            // on a phone Small is not offered: its keys are already as small as a finger allows (UiScale.Factor)
            var scales = big ? new[] { UiScale.Choice.Auto, UiScale.Choice.Normal, UiScale.Choice.Large } : new[] { UiScale.Choice.Auto, UiScale.Choice.Small, UiScale.Choice.Normal, UiScale.Choice.Large };
            var names = new string[scales.Length];
            for (var i = 0; i < scales.Length; i++) names[i] = scales[i].ToString();
            Row(pane, "UI scale", "Size of the screens", names, Mathf.Max(0, Array.IndexOf(scales, GraphicsPrefs.Gui)), i => GraphicsPrefs.Set(scales[i]), ref y, zf, bh, gap, w);
            Note(pane, "The settings apply at once and stay on this device, not in your account. MSAA and High glow cost more on a phone.", y + gap, zf, w);
        }

        /// <summary>One row of the table: name and a dim line about it on the left, the choices on the right, a rule under it. On a narrow page the choices go under the name.</summary>
        static List<UiButton> Row(RectTransform pane, string title, string about, string[] names, int chosen, Action<int> pick, ref int y, float zf, int bh, int gap, int w)
        {
            var keys = 0;
            foreach (var n in names) keys += Kit.KeyWidth(n, zf, bh * 2) + gap;
            var under = keys > w * .62f;
            int words = Mathf.RoundToInt(20 * zf), rowH = under ? words + gap + bh : Mathf.Max(bh, words) + 2 * gap;
            float ty = y + (under ? gap : (rowH - words) / 2f);
            Kit.Text(pane, title, 4, ty, Palette.Text, zf);
            Kit.Text(pane, about, 4, ty + 11 * zf, Palette.Dim, .9f * zf);
            var top = under ? y + gap + words + gap / 2 : y + (rowH - bh) / 2;
            var made = Kit.Tabs(pane, under ? 4 : w - keys + gap, top, bh, names, chosen, pick, zf, gap);
            y += rowH;
            Kit.Rule(pane, 0, y, w);
            y += gap + 1;
            return made;
        }

        static void Note(RectTransform pane, string text, int y, float zf, int w)
        {
            foreach (var line in UiWords.Wrap(text, w - 8, zf))
            {
                Kit.Text(pane, line, 4, y, Palette.Dim, zf);
                y += Mathf.RoundToInt(12 * zf);
            }
        }
    }
}
