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

    /// <summary>The graphics numbers, data/graphics.json (one entry, "default"): how much smaller the GUI is on a desktop and for Small and Large, the presets (Low, Medium, High,
    /// Ultra: each one sets anti-aliasing, 3D resolution and glow together; the player's own mix is Custom), what each costs so that the quick test of the graphics card can choose one (<see cref="Best"/>), and the
    /// preset a device starts with when the test cannot tell (a phone is told by its physical size, <c>Pixel.IsBig</c>).</summary>
    public sealed class GraphicsTuning : IEntry
    {
        public const string Default = "default";
        /// <summary>The names the data and the player's saved choice use, in the order of the buttons.</summary>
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
            /// <summary>The 3D picture's resolution in percent of the screen's.</summary>
            public int Resolution { get; }
            public string Glow { get; }
            /// <summary>What a pixel of this preset costs against a pixel of the test's drawing.</summary>
            public float Cost { get; }
            public Preset(string name, string aa, int resolution, string glow, float cost) { Name = name; Aa = aa; Resolution = resolution; Glow = glow; Cost = cost; }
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
        /// <summary>The Resolution slider in percent of the screen's: its low end (the other is 100) and its step.</summary>
        public int ResolutionLeast { get; }
        public int ResolutionStep { get; }
        /// <summary>From this resolution on the Lab's floor shimmers.</summary>
        public int MirrorFrom { get; }
        /// <summary>The longest a picture may take by the quick test, in milliseconds: half of what 60 a second leave, the rest is for the game itself.</summary>
        public float TestBudget { get; }
        /// <summary>Space dust: how many of the data's specks each choice shows (Off, Normal, More).</summary>
        public float[] Dust { get; }
        /// <summary>The frame limits to choose from, in pictures a second; 0: none.</summary>
        public int[] FrameLimits { get; }
        /// <summary>Seconds the line about the graphics found stays.</summary>
        public float FoundSeconds { get; }
        public Preset[] Presets { get; }
        /// <summary>The preset a device that has never chosen starts with.</summary>
        public string PresetDesktop { get; }
        public string PresetPhone { get; }

        public Preset Named(string name) { foreach (var p in Presets) if (p.Name == name) return p; return Presets[0]; }

        /// <summary>The richest preset whose picture a device draws in time: <paramref name="speed"/> is the quick test's result (milliseconds for a million pixels), <paramref name="pixels"/> how many the screen has. The first preset
        /// when none does; null when the test could not tell.</summary>
        public Preset Best(float speed, long pixels)
        {
            if (!(speed > 0f)) return null;
            var best = Presets[0];
            foreach (var p in Presets)
                if (speed * p.Cost * (pixels / 1e6f) * (p.Resolution / 100f) * (p.Resolution / 100f) <= TestBudget) best = p;
            return best;
        }

        public GraphicsTuning(Fields f)
        {
            Id = f.String("id"); DesktopUi = f.Float("desktopUi"); UiLeast = f.Int("uiLeast"); UiMost = f.Int("uiMost"); UiStep = f.Int("uiStep"); UiAsk = f.Float("uiAsk");
            ResolutionLeast = f.Int("resolutionLeast"); ResolutionStep = f.Int("resolutionStep"); MirrorFrom = f.Int("mirrorFrom"); TestBudget = f.Float("testBudget"); FoundSeconds = f.Float("foundSeconds");
            Dust = f.Floats("dust"); FrameLimits = f.Ints("frameLimits");
            var names = f.Strings("presets"); var aa = f.Strings("presetAa"); var resolution = f.Ints("presetResolution"); var glow = f.Strings("presetGlow"); var cost = f.Floats("presetCost");
            PresetDesktop = f.String("presetDesktop"); PresetPhone = f.String("presetPhone");
            if (ResolutionLeast < 25 || ResolutionLeast > 90 || ResolutionStep < 1 || (100 - ResolutionLeast) % ResolutionStep != 0) throw f.Bad("resolutionLeast", $"must be 25 to 90 and a whole number of steps under 100");
            if (names.Length == 0) throw f.Bad("presets", $"is empty");
            if (aa.Length != names.Length || resolution.Length != names.Length || glow.Length != names.Length || cost.Length != names.Length) throw f.Bad("presets", $"presetAa, presetResolution, presetGlow and presetCost must each have one entry per preset");
            Presets = new Preset[names.Length];
            for (var k = 0; k < names.Length; k++)
            {
                if (Array.IndexOf(names, names[k]) != k || names[k] == "custom") throw f.Bad("presets", $"\"{names[k]}\" is listed twice or is the player's own mix (custom)");
                if (Array.IndexOf(AntiAliasing(), aa[k]) < 0) throw f.Bad("presetAa", $"\"{aa[k]}\" is not off, fxaa, msaa2 or msaa4");
                if (resolution[k] < ResolutionLeast || resolution[k] > 100 || (100 - resolution[k]) % ResolutionStep != 0) throw f.Bad("presetResolution", $"{resolution[k]} is not on the slider");
                if (!(cost[k] > 0f && cost[k] <= 20f)) throw f.Bad("presetCost", $"{cost[k]} must be above 0 and at most 20");
                if (Array.IndexOf(Glows(), glow[k]) < 0) throw f.Bad("presetGlow", $"\"{glow[k]}\" is not off or on");
                Presets[k] = new Preset(names[k], aa[k], resolution[k], glow[k], cost[k]);
            }
            foreach (var p in new[] { PresetDesktop, PresetPhone }) if (Array.IndexOf(names, p) < 0) throw f.Bad("presetDesktop", $"\"{p}\" is not one of the presets");
            if (!(DesktopUi >= 0.3f && DesktopUi <= 1f)) throw f.Bad("desktopUi", $"is {DesktopUi}, must be 0.3 to 1");
            if (UiLeast < 10 || UiLeast > 100) throw f.Bad("uiLeast", $"is {UiLeast}, must be 10 to 100");
            if (UiMost < 100 || UiMost > 800) throw f.Bad("uiMost", $"is {UiMost}, must be 100 to 800");
            if (UiStep < 1 || UiStep > 50 || (100 - UiLeast) % UiStep != 0 || (UiMost - UiLeast) % UiStep != 0) throw f.Bad("uiStep", $"is {UiStep}, must be 1 to 50 and reach 100 and both ends");
            if (!(UiAsk >= 3f && UiAsk <= 60f)) throw f.Bad("uiAsk", $"is {UiAsk}, must be 3 to 60 seconds");
            if (Dust.Length != 3 || Dust[0] != 0f || !(Dust[2] > Dust[1] && Dust[1] > 0f && Dust[2] <= 4f)) throw f.Bad("dust", $"must be three numbers: 0, normal, more (at most 4)");
            foreach (var limit in FrameLimits) if (limit != 0 && (limit < 20 || limit > 240)) throw f.Bad("frameLimits", $"{limit} is not 0 or 20 to 240");
            if (MirrorFrom < 25 || MirrorFrom > 100) throw f.Bad("mirrorFrom", $"is {MirrorFrom}, must be 25 to 100");
            if (!(FoundSeconds >= 1f && FoundSeconds <= 60f)) throw f.Bad("foundSeconds", $"is {FoundSeconds}, must be 1 to 60");
            if (!(TestBudget > 0f && TestBudget <= 33f)) throw f.Bad("testBudget", $"is {TestBudget}, must be up to 33 ms");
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
