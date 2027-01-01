using System;
using GD.Core.View;
using GD.Features.Settings.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Settings.View
{
    /// <summary>The player's graphics choices: anti-aliasing, the 3D picture's resolution, the glow, the space dust, the frame limit, the FPS number and the GUI's size, and the presets that set the first three together
    /// (Low, Medium, High, Ultra; whatever mix matches none is the player's own, Custom). Kept in PlayerPrefs (IndexedDB on the web), so on this device and never in the account; read and applied when the game starts,
    /// applied again at every change. A device that has never chosen starts with the preset the quick test of its graphics card finds (<see cref="GpuTest"/>, <see cref="GraphicsTuning.Best"/>), and keeps it; when the
    /// test cannot tell, with the one data/graphics.json names for its kind (a phone by its physical size, <see cref="Pixel.IsBig"/>). A choice made by hand is never changed.
    /// MSAA and the 3D resolution are the render pipeline asset's: a copy of it is made once and changed, never the asset on disk; FXAA is the camera's (post-processing on, which it needs).
    /// The Editor reads and writes no PlayerPrefs (its test runs must not leak into each other).</summary>
    public static class GraphicsPrefs
    {
        public enum Aa { Off, Fxaa, Msaa2, Msaa4 }

        public const string AaKey = "gd.aa", ResolutionKey = "gd.resolution", OldQualityKey = "gd.quality", DustKey = "gd.dust", LimitKey = "gd.fpslimit", FpsKey = "gd.fps", GlowKey = "gd.glow", UiKey = "gd.uisize", SliderUiKey = "gd.uiscale", OldUiKey = "gd.ui";

        static GraphicsTuning tuning;
        static UniversalRenderPipelineAsset copy;

        public static Aa AntiAliasing { get; private set; } = Aa.Off;
        /// <summary>The 3D picture's resolution in percent of the screen's.</summary>
        public static int Resolution { get; private set; } = 100;
        /// <summary>Space dust: 0 off, 1 normal, 2 more.</summary>
        public static int Dust { get; private set; } = 1;
        /// <summary>The place of the frame limit in the data's list.</summary>
        public static int Limit { get; private set; }
        public static bool Fps { get; private set; }
        /// <summary>The preset the quick test chose at this start; null when it did not.</summary>
        public static string Found { get; private set; }
        public static GlowLevel Glow { get; private set; } = GlowLevel.On;
        /// <summary>The numbers of data/graphics.json; null before the game started.</summary>
        public static GraphicsTuning Tuning => tuning;

        static bool Persist => !Application.isEditor;

        /// <summary>Reads the data and the saved choices, then applies them (the game's start). <paramref name="isPhone"/>: this device's kind.</summary>
        public static void Start(GraphicsTuning data, bool isPhone)
        {
            tuning = data;
            UiScale.Use(data.DesktopUi);
            var start = data.Named(isPhone ? data.PresetPhone : data.PresetDesktop);
            Found = null;
            if (Persist && !Chosen && data.Best(GpuTest.Run(false), Pixels) is { } best) { start = best; Found = best.Name; }
            AntiAliasing = Read(AaKey, start.Aa, GraphicsTuning.AntiAliasing(), v => (Aa)v);
            Resolution = Mathf.Clamp(Persist && PlayerPrefs.HasKey(ResolutionKey) ? PlayerPrefs.GetInt(ResolutionKey) : Persist && PlayerPrefs.HasKey(OldQualityKey) ? OldQuality(PlayerPrefs.GetString(OldQualityKey)) : start.Resolution, data.ResolutionLeast, 100);
            Glow = Read(GlowKey, start.Glow, GraphicsTuning.Glows(), v => (GlowLevel)v);
            Dust = Persist ? Mathf.Clamp(PlayerPrefs.GetInt(DustKey, 1), 0, data.Dust.Length - 1) : 1;
            var limit = Array.IndexOf(data.FrameLimits, Persist ? PlayerPrefs.GetInt(LimitKey, 0) : 0);
            Limit = limit >= 0 ? limit : data.FrameLimits.Length - 1;
            Fps = Persist && PlayerPrefs.GetInt(FpsKey, 0) == 1;
            if (Found != null) Write();   // kept: the next start needs no test
            var ui = UiScale.Normal;
            if (Persist && PlayerPrefs.HasKey(UiKey)) ui = PlayerPrefs.GetInt(UiKey);
            else if (Persist && PlayerPrefs.HasKey(SliderUiKey)) ui = UiScale.FromBefore(PlayerPrefs.GetInt(SliderUiKey), isPhone, data.UiStep);   // the slider while a desktop's 100% was smaller
            else if (Persist && PlayerPrefs.HasKey(OldUiKey)) ui = UiScale.FromChoice(PlayerPrefs.GetInt(OldUiKey), Screen.width, Screen.height, isPhone, data.UiStep);   // the four choices before the slider
            UiScale.Percent = Mathf.Clamp(ui, data.UiLeast, data.UiMost);
            Apply();
        }

        /// <summary>Whether the player (or an earlier test) has chosen on this device.</summary>
        static bool Chosen => PlayerPrefs.HasKey(AaKey) || PlayerPrefs.HasKey(ResolutionKey) || PlayerPrefs.HasKey(OldQualityKey) || PlayerPrefs.HasKey(GlowKey);

        static long Pixels => (long)Screen.width * Screen.height;

        /// <summary>The resolution of a choice kept before the slider (2026-12-30): low, medium or high.</summary>
        static int OldQuality(string kept) => kept == "low" ? 65 : kept == "medium" ? 80 : 100;

        /// <summary>Tests the graphics card now and sets the best preset for it; false when it cannot tell.</summary>
        public static bool FindBest()
        {
            if (tuning?.Best(GpuTest.Run(true), Pixels) is not { } best) return false;
            SetPreset(Array.IndexOf(tuning.Presets, best));
            return true;
        }

        static T Read<T>(string key, string fallback, string[] names, Func<int, T> make)
        {
            var name = Persist && PlayerPrefs.HasKey(key) ? GraphicsTuning.Today(PlayerPrefs.GetString(key), names) : fallback;
            var i = Array.IndexOf(names, name);
            return make(i >= 0 ? i : Array.IndexOf(names, fallback));
        }

        public static void Set(Aa value) { AntiAliasing = value; Save(AaKey, GraphicsTuning.AntiAliasing()[(int)value]); Apply(); }
        public static void SetResolution(int percent) { Resolution = percent; Save(ResolutionKey, percent); Apply(); }
        public static void SetDust(int choice) { Dust = choice; Save(DustKey, choice); Apply(); }
        public static void SetLimit(int choice) { Limit = choice; Save(LimitKey, tuning.FrameLimits[choice]); Apply(); }
        public static void SetFps(bool on) { Fps = on; Save(FpsKey, on ? 1 : 0); Apply(); }
        public static void Set(GlowLevel value) { Glow = value; Save(GlowKey, GraphicsTuning.Glows()[(int)value]); Apply(); }

        /// <summary>The presets of the data, in the order of the keys.</summary>
        public static string[] PresetNames()
        {
            var names = new string[tuning?.Presets.Length ?? 0];
            for (var i = 0; i < names.Length; i++) names[i] = tuning.Presets[i].Name;
            return names;
        }

        /// <summary>Which preset the three choices are exactly, or -1 for a mix of the player's own (Custom).</summary>
        public static int Preset()
        {
            if (tuning == null) return -1;
            for (var i = 0; i < tuning.Presets.Length; i++)
            {
                var p = tuning.Presets[i];
                if (p.Aa == GraphicsTuning.AntiAliasing()[(int)AntiAliasing] && p.Resolution == Resolution && p.Glow == GraphicsTuning.Glows()[(int)Glow]) return i;
            }
            return -1;
        }

        /// <summary>All three choices at once, as preset <paramref name="index"/> of the data says; one write and one apply.</summary>
        public static void SetPreset(int index)
        {
            if (tuning == null || index < 0 || index >= tuning.Presets.Length) return;
            var p = tuning.Presets[index];
            AntiAliasing = (Aa)Array.IndexOf(GraphicsTuning.AntiAliasing(), p.Aa);
            Resolution = p.Resolution;
            Glow = (GlowLevel)Array.IndexOf(GraphicsTuning.Glows(), p.Glow);
            Write();
            Apply();
        }

        /// <summary>Writes the three choices of a preset down.</summary>
        static void Write()
        {
            if (!Persist) return;
            PlayerPrefs.SetString(AaKey, GraphicsTuning.AntiAliasing()[(int)AntiAliasing]); PlayerPrefs.SetInt(ResolutionKey, Resolution); PlayerPrefs.SetString(GlowKey, GraphicsTuning.Glows()[(int)Glow]);
            PlayerPrefs.Save();
        }

        /// <summary>Writes the UI scale in use down: the player keeps it.</summary>
        public static void KeepGui()
        {
            if (Persist) { PlayerPrefs.SetInt(UiKey, UiScale.Percent); PlayerPrefs.Save(); }
        }

        static void Save(string key, string value)
        {
            if (!Persist) return;
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        static void Save(string key, int value)
        {
            if (!Persist) return;
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        /// <summary>The share of the screen's resolution the 3D picture is drawn at now.</summary>
        public static float RenderScale => Resolution / 100f;

        public static int Samples => AntiAliasing == Aa.Msaa4 ? 4 : AntiAliasing == Aa.Msaa2 ? 2 : 1;

        /// <summary>Puts the choices into the render pipeline and the game camera. Only while playing: an edit-mode test or picture leaves the project's assets alone.</summary>
        public static void Apply()
        {
            if (tuning == null || !Application.isPlaying) return;
            WorldLook.SetGlow(Glow);
            Showroom.Mirrors = Resolution >= tuning.MirrorFrom;
            GD.Core.View.Dust.Share = tuning.Dust[Dust];
            FrameRate.Limit(tuning.FrameLimits[Limit]);
            FpsCounter.Show(Fps);
            if (copy == null && Pipeline() is { } source) copy = UnityEngine.Object.Instantiate(source);
            if (copy != null)
            {
                copy.msaaSampleCount = Samples;
                copy.renderScale = RenderScale;
                if (QualitySettings.renderPipeline != copy) QualitySettings.renderPipeline = copy;
            }
            var game = UnityEngine.Object.FindAnyObjectByType<GameCamera>();
            if (!game) return;
            var data = game.Camera.GetUniversalAdditionalCameraData();
            var fxaa = AntiAliasing == Aa.Fxaa;
            data.antialiasing = fxaa ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            data.renderPostProcessing = fxaa || WorldLook.Grades;   // FXAA is a post-processing pass, and so is the world's colour grade (Core.View's WorldLook)
        }

        static UniversalRenderPipelineAsset Pipeline() => (QualitySettings.renderPipeline ?? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
    }
}
