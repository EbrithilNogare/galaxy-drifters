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
        public static string[] Glows() => new[] { "off", "low", "high" };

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
        /// <summary>The GUI's size on a desktop with the setting on Auto, as a share of the locked pixel size (0.7: 30% smaller). A phone stays at 1.</summary>
        public float DesktopUi { get; }
        public float UiSmall { get; }
        public float UiLarge { get; }
        /// <summary>The 3D picture's resolution as a share of the screen's, by quality (low, medium, high).</summary>
        public Dictionary<string, float> QualityScales { get; }
        public Preset[] Presets { get; }
        /// <summary>The preset a device that has never chosen starts with.</summary>
        public string PresetDesktop { get; }
        public string PresetPhone { get; }

        public Preset Named(string name) { foreach (var p in Presets) if (p.Name == name) return p; return Presets[0]; }

        public GraphicsTuning(Fields f)
        {
            Id = f.String("id"); DesktopUi = f.Float("desktopUi"); UiSmall = f.Float("uiSmall"); UiLarge = f.Float("uiLarge");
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
                if (Array.IndexOf(Glows(), glow[k]) < 0) throw f.Bad("presetGlow", $"\"{glow[k]}\" is not off, low or high");
                Presets[k] = new Preset(names[k], aa[k], quality[k], glow[k]);
            }
            foreach (var p in new[] { PresetDesktop, PresetPhone }) if (Array.IndexOf(names, p) < 0) throw f.Bad("presetDesktop", $"\"{p}\" is not one of the presets");
            if (!(DesktopUi >= 0.3f && DesktopUi <= 1f)) throw f.Bad("desktopUi", $"is {DesktopUi}, must be 0.3 to 1");
            if (!(UiSmall >= 0.3f && UiSmall <= 1f)) throw f.Bad("uiSmall", $"is {UiSmall}, must be 0.3 to 1");
            if (!(UiLarge >= 1f && UiLarge <= 3f)) throw f.Bad("uiLarge", $"is {UiLarge}, must be 1 to 3");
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
