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

    /// <summary>The graphics numbers, data/graphics.json (one entry, "default"): how much smaller the GUI is on a desktop and for Small and Large, the 3D resolution of each quality, and what a device starts with
    /// (a phone is told by its physical size, <c>Pixel.IsBig</c>).</summary>
    public sealed class GraphicsTuning : IEntry
    {
        public const string Default = "default";
        /// <summary>The names the data and the player's saved choice use, in the order of the buttons.</summary>
        public static string[] Qualities() => new[] { "low", "medium", "high" };
        public static string[] AntiAliasing() => new[] { "off", "fxaa", "msaa2", "msaa4" };

        public string Id { get; }
        /// <summary>The GUI's size on a desktop with the setting on Auto, as a share of the locked pixel size (0.7: 30% smaller). A phone stays at 1.</summary>
        public float DesktopUi { get; }
        public float UiSmall { get; }
        public float UiLarge { get; }
        /// <summary>The 3D picture's resolution as a share of the screen's, by quality (low, medium, high).</summary>
        public Dictionary<string, float> QualityScales { get; }
        public string QualityDesktop { get; }
        public string QualityPhone { get; }
        public string AaDesktop { get; }
        public string AaPhone { get; }

        public GraphicsTuning(Fields f)
        {
            Id = f.String("id"); DesktopUi = f.Float("desktopUi"); UiSmall = f.Float("uiSmall"); UiLarge = f.Float("uiLarge");
            QualityScales = f.Numbers("qualityScales");
            QualityDesktop = f.String("qualityDesktop"); QualityPhone = f.String("qualityPhone"); AaDesktop = f.String("aaDesktop"); AaPhone = f.String("aaPhone");
            if (!(DesktopUi >= 0.3f && DesktopUi <= 1f)) throw f.Bad("desktopUi", $"is {DesktopUi}, must be 0.3 to 1");
            if (!(UiSmall >= 0.3f && UiSmall <= 1f)) throw f.Bad("uiSmall", $"is {UiSmall}, must be 0.3 to 1");
            if (!(UiLarge >= 1f && UiLarge <= 3f)) throw f.Bad("uiLarge", $"is {UiLarge}, must be 1 to 3");
            foreach (var q in Qualities())
                if (!QualityScales.TryGetValue(q, out var s) || !(s >= 0.3f && s <= 1f)) throw f.Bad("qualityScales", $"must have \"{q}\" from 0.3 to 1");
            if (QualityScales.Count != Qualities().Length) throw f.Bad("qualityScales", $"has {QualityScales.Count} entries, must be low, medium and high");
            foreach (var q in new[] { QualityDesktop, QualityPhone }) if (Array.IndexOf(Qualities(), q) < 0) throw f.Bad("qualityDesktop", $"\"{q}\" is not low, medium or high");
            foreach (var a in new[] { AaDesktop, AaPhone }) if (Array.IndexOf(AntiAliasing(), a) < 0) throw f.Bad("aaDesktop", $"\"{a}\" is not off, fxaa, msaa2 or msaa4");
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
