using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Graphics section of the Settings screen, one list (decisions 2026-12-13 "Settings are one level"): the preset (Low, Medium, High, Ultra, Custom) with a key that tests the graphics card and takes the best
    /// one, anti-aliasing, 3D resolution, glow, space dust, frame limit, the FPS number and UI scale. A preset sets anti-aliasing, resolution and glow together; a change of one of those alone lights the preset that
    /// matches, or Custom. Each setting is a row, its name on the left and its choices on the right, the one in use lit at once. A press applies at once and writes the choice down (<see cref="GraphicsPrefs"/>).
    /// Built from the kit only; the keys are at least <c>tapMin</c> high on a phone.</summary>
    static class GraphicsPane
    {
        static List<UiButton> presetKeys, aaKeys, glowKeys, dustKeys, limitKeys, fpsKeys, bestKeys;
        static UiSlider resolution;

        /// <summary>Lights the keys of what is chosen now: a preset changes three rows, a row changes the preset.</summary>
        static void Sync()
        {
            var p = GraphicsPrefs.Preset();
            Light(presetKeys, p < 0 ? presetKeys.Count - 1 : p);
            Light(bestKeys, -1);   // a key to press, not a choice
            Light(aaKeys, (int)GraphicsPrefs.AntiAliasing);
            if (resolution) resolution.Show(GraphicsPrefs.Resolution);
            Light(glowKeys, (int)GraphicsPrefs.Glow);
            Light(dustKeys, GraphicsPrefs.Dust);
            Light(limitKeys, GraphicsPrefs.Limit);
            Light(fpsKeys, GraphicsPrefs.Fps ? 1 : 0);
        }

        static void Light(List<UiButton> keys, int on) { if (keys == null) return; for (var i = 0; i < keys.Count; i++) if (keys[i]) keys[i].SetOn(i == on); }
        public static void Build(RectTransform pane, bool big, int tapMin)
        {
            float zf = big ? 1.6f : 1f;
            int bh = big ? tapMin : 24, gap = big ? 8 : 4, y = 0, w = (int)pane.sizeDelta.x;
            var presets = GraphicsPrefs.PresetNames();
            var keys = new string[presets.Length + 1];
            for (var i = 0; i < presets.Length; i++) keys[i] = char.ToUpperInvariant(presets[i][0]) + presets[i].Substring(1);
            keys[presets.Length] = "Custom";
            presetKeys = Kit.Choices(pane, "Preset", keys, 0, i => { if (i < presets.Length) GraphicsPrefs.SetPreset(i); Sync(); }, ref y, zf, bh, gap, w);
            bestKeys = !GpuTest.Can ? null : Kit.Choices(pane, "This device", new[] { "Find the best" }, -1, _ => { GraphicsPrefs.FindBest(); Sync(); }, ref y, zf, bh, gap, w);
            aaKeys = Kit.Choices(pane, "Anti-aliasing", new[] { "Off", "FXAA", "MSAA 2x", "MSAA 4x" }, 0, i => { GraphicsPrefs.Set((GraphicsPrefs.Aa)i); Sync(); }, ref y, zf, bh, gap, w);
            var tuning = GraphicsPrefs.Tuning;
            resolution = Kit.SliderRow(pane, "Resolution", tuning?.ResolutionLeast ?? 50, 100, tuning?.ResolutionStep ?? 5, GraphicsPrefs.Resolution, ref y, zf, bh, gap, w, v => v + "%");
            resolution.name = "Resolution";
            resolution.Chosen = v => { GraphicsPrefs.SetResolution(v); Sync(); };   // on letting go: every step makes the picture's textures again
            glowKeys = Kit.Choices(pane, "Glow", new[] { "Off", "On" }, 0, i => { GraphicsPrefs.Set((GlowLevel)i); Sync(); }, ref y, zf, bh, gap, w);
            dustKeys = Kit.Choices(pane, "Space dust", new[] { "Off", "Normal", "More" }, 0, i => { GraphicsPrefs.SetDust(i); Sync(); }, ref y, zf, bh, gap, w);
            if (tuning == null) { Sync(); return; }
            var limits = new string[tuning.FrameLimits.Length];
            for (var i = 0; i < limits.Length; i++) limits[i] = tuning.FrameLimits[i] == 0 ? "None" : tuning.FrameLimits[i].ToString(System.Globalization.CultureInfo.InvariantCulture);
            limitKeys = Kit.Choices(pane, "Frame limit", limits, 0, i => { GraphicsPrefs.SetLimit(i); Sync(); }, ref y, zf, bh, gap, w);
            fpsKeys = Kit.Choices(pane, "Show FPS", new[] { "Off", "On" }, 0, i => { GraphicsPrefs.SetFps(i == 1); Sync(); }, ref y, zf, bh, gap, w);
            Sync();
            var scale = Kit.SliderRow(pane, "UI scale", tuning.UiLeast, tuning.UiMost, tuning.UiStep, UiScale.Percent, ref y, zf, bh, gap, w, v => v + "%");
            scale.name = "UI scale";
            scale.Chosen = v => KeepSize.Try(v, tuning.UiAsk);   // on letting go, not under the finger
        }
    }
}
