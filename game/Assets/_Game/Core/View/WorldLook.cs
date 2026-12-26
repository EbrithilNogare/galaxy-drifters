using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Core.View
{
    /// <summary>How much glow (bloom on what shines) the player wants: Settings → Graphics (data/graphics.json presets). Low hugs what shines and is cheap, High spreads wider (more steps).</summary>
    public enum GlowLevel { Off, Low, High }

    /// <summary>How the world is lit, graded and finished, from data/light.json (<see cref="LightTuning"/>; docs/design/06-art-style.md → Camera and light). No shadow in flight (the menus' rooms: <see cref="Showroom"/>):
    /// the render pipeline has its shadow maps switched off (Editor/ProjectSetup). Everything is lit by the painted light
    /// (<see cref="PaintLook"/>); Unity's own lights are only the lamps of the menus' rooms. The camera grades the picture (exposure, contrast, saturation, tone mapping, a soft bloom on the glows) through a volume
    /// whose profile is Resources/WorldLook.asset (an asset so the build keeps those post-processing shaders; its numbers are set from the data). The models' materials
    /// get their finish by name (metal, smoothness, glow, shade) when the project is set up (Editor/LookSetup bakes <see cref="FinishInto"/> into Art/Finishes/*.mat and lists them in
    /// Resources/WorldFinishes.asset); at run time <see cref="Finish"/> only swaps a model's imported materials for their finished ones, so every view of a model (space, Fit, Garage) matches.</summary>
    public static class WorldLook
    {
        public const string Profile = "WorldLook";
        /// <summary>The shaders of every opaque and of every see-through model material (Art/Shaders/GDModel.shader, GDClear.shader). The other "GD/" shaders are effects (fire, beams, dust).</summary>
        public const string ModelShader = "GD/Model", ClearShader = "GD/Clear";
        static readonly int BaseId = Shader.PropertyToID("baseColorFactor"), MetallicId = Shader.PropertyToID("metallicFactor"), RoughnessId = Shader.PropertyToID("roughnessFactor"), EmissiveId = Shader.PropertyToID("emissiveFactor"), KindId = Shader.PropertyToID("kind"), PictureId = Shader.PropertyToID("picture");

        static LightTuning tuned;
        static GlowLevel glow = GlowLevel.Low;
        static VolumeProfile profile;
        static WorldFinishes finishes;
        static readonly List<Material> shared = new List<Material>();

        /// <summary>True when the camera grades the picture (post-processing must be on: the Settings' anti-aliasing choice keeps it on).</summary>
        public static bool Grades { get; private set; }

        /// <summary>Lights the world, from the data.</summary>
        public static void Apply(LightTuning t)
        {
            RenderSettings.skybox = null;
            PaintLook.Apply(t.Paint);
        }

        /// <summary>Grades what <paramref name="camera"/> draws: a global volume from Resources/WorldLook.asset with the data's numbers. False when the profile is missing.</summary>
        public static bool Grade(Camera camera, LightTuning t)
        {
            var source = Resources.Load<VolumeProfile>(Profile);
            if (!source) { Debug.LogError($"WorldLook: Resources/{Profile}.asset is missing: run ProjectSetup"); return Grades = false; }
            profile = Object.Instantiate(source);
            Tune(t);
            var go = new GameObject("World look");
            go.transform.SetParent(camera.transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return Grades = true;
        }

        /// <summary>Sets the grade's numbers from the data (again: a picture that compares looks).</summary>
        public static void Tune(LightTuning t)
        {
            if (!profile) return;
            if (profile.TryGet<Tonemapping>(out var tone))
            {
                tone.active = t.Tonemap != "none";
                tone.mode.Override(t.Tonemap == "aces" ? TonemappingMode.ACES : t.Tonemap == "neutral" ? TonemappingMode.Neutral : TonemappingMode.None);
            }
            if (profile.TryGet<ColorAdjustments>(out var adjust))
            {
                adjust.active = true;
                adjust.postExposure.Override(t.Exposure); adjust.contrast.Override(t.Contrast); adjust.saturation.Override(t.Saturation);
            }
            if (profile.TryGet<ColorCurves>(out var curves)) { curves.active = true; curves.master.Override(Shoulder(t)); }
            if (profile.TryGet<Vignette>(out var corners)) { corners.active = t.Vignette > 0f; corners.intensity.Override(t.Vignette); corners.smoothness.Override(t.VignetteSmooth); }
            tuned = t;
            ShowGlow();
        }

        /// <summary>The picture's brightness as it is up to the data's shoulder, then softly toward white, as the curve of URP's colour lookup: no pass of its own. The lookup only reaches 1, so the data's exposure
        /// first makes the picture darker by a stop or more and the curve is that much steeper.</summary>
        static TextureCurve Shoulder(LightTuning t)
        {
            float reach = Mathf.Pow(2f, -t.Exposure), knee = t.Shoulder, room = 1f - knee;
            var keys = new List<Keyframe> { new Keyframe(0f, 0f, reach, reach) };
            const int steps = 12;
            for (var i = 0; i <= steps; i++)
            {
                var x = Mathf.Lerp(knee, reach, i / (float)steps);
                var left = Mathf.Exp((knee - x) / room);
                keys.Add(new Keyframe(x / reach, knee + room * (1f - left), reach * left, reach * left));
            }
            return new TextureCurve(keys.ToArray(), 0f, false, new Vector2(0f, 1f));
        }

        /// <summary>The player's glow level (the Settings): bloom off, or on at the data's strength Low blurs with the dual filter: the plain Gaussian spread faint square blocks over the dark sky.</summary>
        public static void SetGlow(GlowLevel level)
        {
            glow = level;
            ShowGlow();
        }

        static void ShowGlow()
        {
            if (!profile || tuned == null || !profile.TryGet<Bloom>(out var bloom)) return;
            bloom.active = glow != GlowLevel.Off && tuned.Bloom > 0f;
            bloom.intensity.Override(tuned.Bloom); bloom.threshold.Override(tuned.BloomThreshold); bloom.highQualityFiltering.Override(false);
            bloom.filter.Override(glow == GlowLevel.High ? BloomFilterMode.Gaussian : BloomFilterMode.Dual);   // both are passes of the one bloom shader: the build keeps them
            bloom.downscale.Override(BloomDownscaleMode.Half);
            bloom.maxIterations.Override(glow == GlowLevel.High ? 6 : 4);
        }

        /// <summary>Swaps every imported material of <paramref name="model"/> for its finished one (Resources/WorldFinishes.asset). Materials made at run time (a tinted copy) are left as they are:
        /// <see cref="ModelTint"/> copies the finished material already.</summary>
        public static void Finish(GameObject model)
        {
            if (!model || !Finishes()) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(shared);
                var changed = false;
                for (int i = 0; i < shared.Count; i++)
                    if (finishes.Of(shared[i]) is { } done) { shared[i] = done; changed = true; }
                if (changed) r.sharedMaterials = shared.ToArray();
            }
        }

        /// <summary>The finished material of an imported one, or null (not imported, or not listed).</summary>
        public static Material Finished(Material imported) => imported && Finishes() ? finishes.Of(imported) : null;

        static bool Finishes()
        {
            if (!finishes) finishes = Resources.Load<WorldFinishes>(WorldFinishes.Resource);
            return finishes;
        }

        /// <summary>Gives <paramref name="m"/> (a fresh copy of an imported material, named like it) the finish the data names for it: metal, smoothness, its glow times the data's, its colour times the shade. The editor bakes it.</summary>
        public static void FinishInto(Material m, LightTuning t)
        {
            var f = t.Of(m.name);
            var metal = f != null && f.Metal >= 0f ? f.Metal : t.Metal;
            var smooth = f != null && f.Smooth >= 0f ? f.Smooth : t.Smooth;
            if (metal >= 0f && m.HasProperty(MetallicId)) m.SetFloat(MetallicId, metal);
            if (smooth >= 0f && m.HasProperty(RoughnessId)) m.SetFloat(RoughnessId, 1f - smooth);
            if (m.HasProperty(KindId)) m.SetFloat(KindId, (float)t.Paint.Of(m.name));
            if (m.HasProperty(PictureId)) m.SetFloat(PictureId, t.Paint.PictureOf(m.name));
            if (f == null) return;
            if (m.HasProperty(BaseId)) { var c = m.GetColor(BaseId); m.SetColor(BaseId, new Color(c.r * f.Shade, c.g * f.Shade, c.b * f.Shade, c.a)); }
            if (m.HasProperty(EmissiveId)) m.SetColor(EmissiveId, m.GetColor(EmissiveId) * f.Glow);
        }
    }
}
