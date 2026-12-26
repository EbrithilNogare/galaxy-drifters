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
    /// the render pipeline has its shadow maps switched off (Editor/ProjectSetup). Everything solid is lit by the painted light (<see cref="PaintLook"/>); Unity's own key light, gradient ambient and small
    /// studio sky, made here too, light only the see-through materials on glTFast's shader. The camera grades the picture (exposure, contrast, saturation, tone mapping, a soft bloom on the glows) through a volume
    /// whose profile is Resources/WorldLook.asset (an asset so the build keeps those post-processing shaders; its numbers are set from the data). The models' materials
    /// get their finish by name (metal, smoothness, glow, shade) when the project is set up (Editor/LookSetup bakes <see cref="FinishInto"/> into Art/Finishes/*.mat and lists them in
    /// Resources/WorldFinishes.asset); at run time <see cref="Finish"/> only swaps a model's imported materials for their finished ones, so every view of a model (space, Fit, Garage) matches.</summary>
    public static class WorldLook
    {
        public const string Profile = "WorldLook";
        /// <summary>The shader of every opaque model material (Art/Shaders/GDModel.shader). The other "GD/" shaders are effects (fire, beams, dust).</summary>
        public const string ModelShader = "GD/Model";
        static readonly int BaseId = Shader.PropertyToID("baseColorFactor"), MetallicId = Shader.PropertyToID("metallicFactor"), RoughnessId = Shader.PropertyToID("roughnessFactor"), EmissiveId = Shader.PropertyToID("emissiveFactor"), KindId = Shader.PropertyToID("kind"), PictureId = Shader.PropertyToID("picture");

        static Light sun;   // the key light
        static bool dimmed;
        static SphericalHarmonicsL2 probe;   // the world's light while it is dimmed
        static float mirrored, shine;
        static LightTuning tuned;
        static GlowLevel glow = GlowLevel.Low;
        static Cubemap sky;
        static VolumeProfile profile;
        static WorldFinishes finishes;
        static readonly List<Material> shared = new List<Material>();

        /// <summary>True when the camera grades the picture (post-processing must be on: the Settings' anti-aliasing choice keeps it on).</summary>
        public static bool Grades { get; private set; }

        /// <summary>The key light, the ambient and the reflections, from the data. Returns the key light.</summary>
        public static Light Apply(LightTuning t, Light key = null)
        {
            if (!key) key = new GameObject("Sun").AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(t.SunPitch, t.SunYaw, 0f);
            key.color = Hex(t.Sun);
            key.intensity = t.Brightness * t.SunShare;
            key.shadows = LightShadows.None;
            sun = key;
            var fill = t.Brightness * (1f - t.SunShare);
            RenderSettings.ambientMode = AmbientMode.Custom;   // the probe is made here: the engine's own gradient is only baked by the lighting window
            RenderSettings.ambientProbe = Gradient(Hex(t.Sky) * fill, Hex(t.Equator) * fill, Hex(t.Ground) * fill);
            RenderSettings.ambientIntensity = 1f;
            if (sky) Object.DestroyImmediate(sky);
            sky = Studio(t.Studio);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = sky;
            RenderSettings.reflectionIntensity = t.Reflect;
            RenderSettings.skybox = null;
            PaintLook.Apply(t.Paint);
            return key;
        }

        /// <summary>Less of the world's light (shares of the ambient, the sun and the reflections) for a room lit by its own lamps, until <see cref="Undim"/>: around one camera's drawing (<see cref="PictureStudio.Around"/>).</summary>
        public static void Dim(float ambient, float sunShare, float reflect)
        {
            if (dimmed) return;
            dimmed = true;
            (probe, mirrored, shine) = (RenderSettings.ambientProbe, RenderSettings.reflectionIntensity, sun ? sun.intensity : 0f);
            RenderSettings.ambientProbe = probe * ambient;
            RenderSettings.reflectionIntensity = mirrored * reflect;
            if (sun) sun.intensity = shine * sunShare;
            PaintLook.Dim(ambient, sunShare);
        }

        public static void Undim()
        {
            if (!dimmed) return;
            dimmed = false;
            RenderSettings.ambientProbe = probe;
            RenderSettings.reflectionIntensity = mirrored;
            if (sun) sun.intensity = shine;
            PaintLook.Dim(1f, 1f);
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

        /// <summary>The ambient light of a sky that is <paramref name="sky"/> straight up, <paramref name="equator"/> at the sides and <paramref name="ground"/> below, as the light probe
        /// every surface reads: the sphere sampled in 256 directions, each added as a small directional light, then scaled so that a sky of one flat colour gives that colour back.</summary>
        static SphericalHarmonicsL2 Gradient(Color sky, Color equator, Color ground)
        {
            const int n = 256;
            var sh = new SphericalHarmonicsL2();
            var white = new SphericalHarmonicsL2();
            var golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (int i = 0; i < n; i++)
            {
                var y = 1f - (i + 0.5f) * 2f / n;
                var r = Mathf.Sqrt(1f - y * y);
                var d = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                var c = y >= 0f ? Color.Lerp(equator, sky, y) : Color.Lerp(equator, ground, -y);
                sh.AddDirectionalLight(d, c, 1f / n);
                white.AddDirectionalLight(d, Color.white, 1f / n);
            }
            var one = new Color[1];
            white.Evaluate(new[] { Vector3.up }, one);
            return sh * (1f / Mathf.Max(1e-4f, one[0].r));
        }

        /// <summary>The studio sky the see-through materials mirror (<see cref="LightTuning.StudioSky"/>): dark below, blue above, a bright band round the horizon and a lamp overhead on the sun's side
        /// (+x, the key light's side). One small cube map (32 px a face, half floats so the band and lamp keep their brightness, with mips for the rough surfaces) made once: the only reflection source, so reflections cost no extra pass.</summary>
        static Cubemap Studio(LightTuning.StudioSky s)
        {
            const int size = 32;
            Color low = Hex(s.Low), high = Hex(s.High), band = Hex(s.Band) * s.BandGain, lamp = Hex(s.Lamp) * s.LampGain;
            var cube = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "World studio sky" };   // half floats: the band and the lamp may be brighter than 1
            var pixels = new Color[size * size];
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        var d = Direction((CubemapFace)face, u, -v).normalized;
                        var along = (d.y - s.BandAt) / s.BandWidth;
                        var above = (d.y - 0.9f) / 0.06f;
                        var c = Color.Lerp(low, high, Mathf.Clamp01(d.y)) + band * Mathf.Exp(-along * along) + lamp * (Mathf.Exp(-above * above) * Mathf.Clamp01(0.5f + d.x));
                        pixels[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                    }
                cube.SetPixels(pixels, (CubemapFace)face);
            }
            cube.Apply(true, true);
            return cube;
        }

        static Vector3 Direction(CubemapFace face, float u, float v) => face switch
        {
            CubemapFace.PositiveX => new Vector3(1f, v, -u),
            CubemapFace.NegativeX => new Vector3(-1f, v, u),
            CubemapFace.PositiveY => new Vector3(u, 1f, -v),
            CubemapFace.NegativeY => new Vector3(u, -1f, v),
            CubemapFace.PositiveZ => new Vector3(u, v, 1f),
            _ => new Vector3(-u, v, -1f),
        };

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
