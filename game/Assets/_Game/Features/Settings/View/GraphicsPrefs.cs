using System;
using GD.Core.View;
using GD.Features.Settings.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Features.Settings.View
{
    /// <summary>The player's graphics choices: anti-aliasing, the 3D picture's quality and the GUI's size. Kept in PlayerPrefs (IndexedDB on the web), read and applied when the game starts, applied again at every change.
    /// A device that has never chosen starts with what data/graphics.json says for its kind (a phone by its physical size, <see cref="Pixel.IsBig"/>): the desktop gets MSAA 4x, the phone MSAA 2x.
    /// MSAA and the 3D resolution are the render pipeline asset's: a copy of it is made once and changed, never the asset on disk; FXAA is the camera's (post-processing on, which it needs).
    /// The Editor reads and writes no PlayerPrefs (its test runs must not leak into each other).</summary>
    public static class GraphicsPrefs
    {
        public enum Aa { Off, Fxaa, Msaa2, Msaa4 }
        public enum Quality { Low, Medium, High }

        public const string AaKey = "gd.aa", QualityKey = "gd.quality", UiKey = "gd.ui";

        static GraphicsTuning tuning;
        static UniversalRenderPipelineAsset copy;

        public static Aa AntiAliasing { get; private set; } = Aa.Off;
        public static Quality Detail { get; private set; } = Quality.Medium;
        public static UiScale.Choice Gui => UiScale.Current;

        static bool Persist => !Application.isEditor;

        /// <summary>Reads the data and the saved choices, then applies them (the game's start). <paramref name="isPhone"/>: this device's kind.</summary>
        public static void Start(GraphicsTuning data, bool isPhone)
        {
            tuning = data;
            UiScale.Use(data.DesktopUi, data.UiSmall, data.UiLarge);
            AntiAliasing = Read(AaKey, isPhone ? data.AaPhone : data.AaDesktop, GraphicsTuning.AntiAliasing(), v => (Aa)v);
            Detail = Read(QualityKey, isPhone ? data.QualityPhone : data.QualityDesktop, GraphicsTuning.Qualities(), v => (Quality)v);
            var ui = Persist && PlayerPrefs.HasKey(UiKey) ? PlayerPrefs.GetInt(UiKey) : 0;
            UiScale.Current = ui >= 0 && ui <= (int)UiScale.Choice.Large ? (UiScale.Choice)ui : UiScale.Choice.Auto;
            Apply();
        }

        static T Read<T>(string key, string fallback, string[] names, Func<int, T> make)
        {
            var name = Persist && PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : fallback;
            var i = Array.IndexOf(names, name);
            return make(i >= 0 ? i : Array.IndexOf(names, fallback));
        }

        public static void Set(Aa value) { AntiAliasing = value; Save(AaKey, GraphicsTuning.AntiAliasing()[(int)value]); Apply(); }
        public static void Set(Quality value) { Detail = value; Save(QualityKey, GraphicsTuning.Qualities()[(int)value]); Apply(); }

        public static void Set(UiScale.Choice value)
        {
            UiScale.Current = value;
            if (Persist) { PlayerPrefs.SetInt(UiKey, (int)value); PlayerPrefs.Save(); }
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
