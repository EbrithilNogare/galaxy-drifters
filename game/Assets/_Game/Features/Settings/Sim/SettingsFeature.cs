using System;
using System.Collections.Generic;
using GD.Data;

namespace GD.Features.Settings.Sim
{
    /// <summary>The Settings feature (task settings-rebuild; docs/design/07-ui-controls.md → GUI): the screen behind the gear in the menu row, with Graphics of its own and the screens other features add as sections
    /// (Achievements, Account, the Debug menu). It has no rules, so its Sim folder holds only the data it reads, data/graphics.json. Its line in App/Sim/FeatureList.cs is <see cref="Topics"/>; its View is SettingsView.</summary>
    public static class SettingsFeature
    {
        public static Topic[] Topics() => new Topic[] { GraphicsTuning.Topic() };
    }

    /// <summary>The graphics numbers, data/graphics.json (one entry, "default"): how much smaller the GUI is on a desktop and for Small and Large, the 3D resolution of each quality, the presets (Low, Medium, High,
    /// Ultra: each one sets anti-aliasing, quality and glow together; the player's own mix is Custom) and the preset a device starts with (a phone is told by its physical size, <c>Pixel.IsBig</c>).</summary>
    public sealed class GraphicsTuning : IEntry
    {
        public const string Default = "default";
        /// <summary>The names the data and the player's saved choice use, in the order of the buttons.</summary>
        public static string[] Qualities() => new[] { "low", "medium", "high" };
        public static string[] AntiAliasing() => new[] { "off", "fxaa", "msaa2", "msaa4" };
        /// <summary>The glow (bloom on what shines): off, a cheap one, a smoother and wider one.</summary>
        public static string[] Glows() => new[] { "off", "on" };

        /// <summary>A choice kept on the device under a name the game no longer has: glow was off, low or high until 2026-12-27, and both are "on" now.</summary>
        public static string Today(string kept, string[] names) => Array.IndexOf(names, "on") >= 0 && (kept == "low" || kept == "high") ? "on" : kept;

        /// <summary>One preset: the names of the choices it sets.</summary>
        public sealed class Preset
        {
            public string Name { get; }
            public string Aa { get; }
            public string Quality { get; }
            public string Glow { get; }
            public Preset(string name, string aa, string quality, string glow) { Name = name; Aa = aa; Quality = quality; Glow = glow; }
        }

        public string Id { get; }
        /// <summary>The GUI's size on a desktop at a UI scale of 100%, as a share of the locked pixel size. A phone's is 1.</summary>
        public float DesktopUi { get; }
        /// <summary>The UI scale's slider, in percent: its ends and its step.</summary>
        public int UiLeast { get; }
        public int UiMost { get; }
        public int UiStep { get; }
        /// <summary>Seconds the question "Keep this size?" waits before the old size comes back.</summary>
        public float UiAsk { get; }
        /// <summary>The 3D picture's resolution as a share of the screen's, by quality (low, medium, high).</summary>
        public Dictionary<string, float> QualityScales { get; }
        public Preset[] Presets { get; }
        /// <summary>The preset a device that has never chosen starts with.</summary>
        public string PresetDesktop { get; }
        public string PresetPhone { get; }

        public Preset Named(string name) { foreach (var p in Presets) if (p.Name == name) return p; return Presets[0]; }

        public GraphicsTuning(Fields f)
        {
            Id = f.String("id"); DesktopUi = f.Float("desktopUi"); UiLeast = f.Int("uiLeast"); UiMost = f.Int("uiMost"); UiStep = f.Int("uiStep"); UiAsk = f.Float("uiAsk");
            QualityScales = f.Numbers("qualityScales");
            var names = f.Strings("presets"); var aa = f.Strings("presetAa"); var quality = f.Strings("presetQuality"); var glow = f.Strings("presetGlow");
            PresetDesktop = f.String("presetDesktop"); PresetPhone = f.String("presetPhone");
            if (names.Length == 0) throw f.Bad("presets", $"is empty");
            if (aa.Length != names.Length || quality.Length != names.Length || glow.Length != names.Length) throw f.Bad("presets", $"presetAa, presetQuality and presetGlow must each have one entry per preset");
            Presets = new Preset[names.Length];
            for (var k = 0; k < names.Length; k++)
            {
                if (Array.IndexOf(names, names[k]) != k || names[k] == "custom") throw f.Bad("presets", $"\"{names[k]}\" is listed twice or is the player's own mix (custom)");
                if (Array.IndexOf(AntiAliasing(), aa[k]) < 0) throw f.Bad("presetAa", $"\"{aa[k]}\" is not off, fxaa, msaa2 or msaa4");
                if (Array.IndexOf(Qualities(), quality[k]) < 0) throw f.Bad("presetQuality", $"\"{quality[k]}\" is not low, medium or high");
                if (Array.IndexOf(Glows(), glow[k]) < 0) throw f.Bad("presetGlow", $"\"{glow[k]}\" is not off or on");
                Presets[k] = new Preset(names[k], aa[k], quality[k], glow[k]);
            }
            foreach (var p in new[] { PresetDesktop, PresetPhone }) if (Array.IndexOf(names, p) < 0) throw f.Bad("presetDesktop", $"\"{p}\" is not one of the presets");
            if (!(DesktopUi >= 0.3f && DesktopUi <= 1f)) throw f.Bad("desktopUi", $"is {DesktopUi}, must be 0.3 to 1");
            if (UiLeast < 10 || UiLeast > 100) throw f.Bad("uiLeast", $"is {UiLeast}, must be 10 to 100");
            if (UiMost < 100 || UiMost > 800) throw f.Bad("uiMost", $"is {UiMost}, must be 100 to 800");
            if (UiStep < 1 || UiStep > 50 || (100 - UiLeast) % UiStep != 0 || (UiMost - UiLeast) % UiStep != 0) throw f.Bad("uiStep", $"is {UiStep}, must be 1 to 50 and reach 100 and both ends");
            if (!(UiAsk >= 3f && UiAsk <= 60f)) throw f.Bad("uiAsk", $"is {UiAsk}, must be 3 to 60 seconds");
            foreach (var q in Qualities())
                if (!QualityScales.TryGetValue(q, out var s) || !(s >= 0.3f && s <= 1f)) throw f.Bad("qualityScales", $"must have \"{q}\" from 0.3 to 1");
            if (QualityScales.Count != Qualities().Length) throw f.Bad("qualityScales", $"has {QualityScales.Count} entries, must be low, medium and high");
        }

        public static Topic<GraphicsTuning> Topic() => new Topic<GraphicsTuning>("graphics", f => new GraphicsTuning(f));

        /// <summary>The "default" entry.</summary>
        public static GraphicsTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "graphics.json: no entry \"default\"" });
        }
    }
}
