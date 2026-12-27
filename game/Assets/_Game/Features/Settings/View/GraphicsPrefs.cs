using System;
using GD.Core.View;
using GD.Features.Settings.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Settings.View
{
    /// <summary>The player's graphics choices: anti-aliasing, the 3D picture's quality, the glow and the GUI's size, and the presets that set the first three together (Low, Medium, High, Ultra; whatever mix matches none is Custom).
    /// Kept in PlayerPrefs (IndexedDB on the web), so on this device and never in the account; read and applied when the game starts, applied again at every change.
    /// A device that has never chosen starts with the preset data/graphics.json names for its kind (a phone by its physical size, <see cref="Pixel.IsBig"/>): the desktop gets Ultra, the phone Medium.
    /// MSAA and the 3D resolution are the render pipeline asset's: a copy of it is made once and changed, never the asset on disk; FXAA is the camera's (post-processing on, which it needs).
    /// The Editor reads and writes no PlayerPrefs (its test runs must not leak into each other).</summary>
    public static class GraphicsPrefs
    {
        public enum Aa { Off, Fxaa, Msaa2, Msaa4 }
        public enum Quality { Low, Medium, High }

        public const string AaKey = "gd.aa", QualityKey = "gd.quality", GlowKey = "gd.glow", UiKey = "gd.uiscale", OldUiKey = "gd.ui";

        static GraphicsTuning tuning;
        static UniversalRenderPipelineAsset copy;

        public static Aa AntiAliasing { get; private set; } = Aa.Off;
        public static Quality Detail { get; private set; } = Quality.Medium;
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
            AntiAliasing = Read(AaKey, start.Aa, GraphicsTuning.AntiAliasing(), v => (Aa)v);
            Detail = Read(QualityKey, start.Quality, GraphicsTuning.Qualities(), v => (Quality)v);
            Glow = Read(GlowKey, start.Glow, GraphicsTuning.Glows(), v => (GlowLevel)v);
            var ui = UiScale.Normal;
            if (Persist && PlayerPrefs.HasKey(UiKey)) ui = PlayerPrefs.GetInt(UiKey);
            else if (Persist && PlayerPrefs.HasKey(OldUiKey)) ui = UiScale.FromChoice(PlayerPrefs.GetInt(OldUiKey), Screen.width, Screen.height, isPhone, data.UiStep);   // the four choices before the slider
            UiScale.Percent = Mathf.Clamp(ui, data.UiLeast, data.UiMost);
            Apply();
        }

        static T Read<T>(string key, string fallback, string[] names, Func<int, T> make)
        {
            var name = Persist && PlayerPrefs.HasKey(key) ? GraphicsTuning.Today(PlayerPrefs.GetString(key), names) : fallback;
            var i = Array.IndexOf(names, name);
            return make(i >= 0 ? i : Array.IndexOf(names, fallback));
        }

        public static void Set(Aa value) { AntiAliasing = value; Save(AaKey, GraphicsTuning.AntiAliasing()[(int)value]); Apply(); }
        public static void Set(Quality value) { Detail = value; Save(QualityKey, GraphicsTuning.Qualities()[(int)value]); Apply(); }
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
                if (p.Aa == GraphicsTuning.AntiAliasing()[(int)AntiAliasing] && p.Quality == GraphicsTuning.Qualities()[(int)Detail] && p.Glow == GraphicsTuning.Glows()[(int)Glow]) return i;
            }
            return -1;
        }

        /// <summary>All three choices at once, as preset <paramref name="index"/> of the data says; one write and one apply.</summary>
        public static void SetPreset(int index)
        {
            if (tuning == null || index < 0 || index >= tuning.Presets.Length) return;
            var p = tuning.Presets[index];
            AntiAliasing = (Aa)Array.IndexOf(GraphicsTuning.AntiAliasing(), p.Aa);
            Detail = (Quality)Array.IndexOf(GraphicsTuning.Qualities(), p.Quality);
            Glow = (GlowLevel)Array.IndexOf(GraphicsTuning.Glows(), p.Glow);
            if (Persist)
            {
                PlayerPrefs.SetString(AaKey, p.Aa); PlayerPrefs.SetString(QualityKey, p.Quality); PlayerPrefs.SetString(GlowKey, p.Glow);
                PlayerPrefs.Save();
            }
            Apply();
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

        /// <summary>The share of the screen's resolution the 3D picture is drawn at now.</summary>
        public static float RenderScale => tuning == null ? 1f : tuning.QualityScales[GraphicsTuning.Qualities()[(int)Detail]];

        public static int Samples => AntiAliasing == Aa.Msaa4 ? 4 : AntiAliasing == Aa.Msaa2 ? 2 : 1;

        /// <summary>Puts the choices into the render pipeline and the game camera. Only while playing: an edit-mode test or picture leaves the project's assets alone.</summary>
        public static void Apply()
        {
            if (tuning == null || !Application.isPlaying) return;
            WorldLook.SetGlow(Glow);
            Showroom.Mirrors = Detail != Quality.Low;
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
