using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Mining.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GD.Proposals
{
    /// <summary>Light, round 4: ten ways to light the whole flight view, each on the same moment (the player's Nano beside a crew ship at Earth Station, a few rocks round them) →
    /// out/unity/r4/light/NN-id.png at 1920 × 1080. Each variant changes lights, materials or the grade for its picture only.</summary>
    public static class LightR4
    {
        const string Topic = "light";
        static readonly int BaseId = Shader.PropertyToID("baseColorFactor"), EmitId = Shader.PropertyToID("emissiveFactor"), MetalId = Shader.PropertyToID("metallicFactor"), RoughId = Shader.PropertyToID("roughnessFactor");

        public static void Shots(GameRoot root, Camera cam)
        {
            var at = LookShot.Place(root);
            Rocks(root, at);
            var view = Object.FindAnyObjectByType<GameCamera>();
            view.SetZoom(view.ZoomMin);
            Snapshot.DrawAll(root);
            view.LookAt(SimSpace.ToWorld(at + new Vec2(3.5f, 0.5f)));
            var lit = R4.Lit();
            var sun = Sun();
            var volume = cam.GetComponentInChildren<Volume>();
            var profile = volume ? volume.sharedProfile : null;
            var probe = RenderSettings.ambientProbe;
            Shot(cam, "00-today", () => null);
            Shot(cam, "01-rim", () => Rim(lit));
            Shot(cam, "02-baked-shade", () => Shade(lit));
            Shot(cam, "03-depth-haze", () => Haze(cam));
            Shot(cam, "04-warm-key-cool-fill", () => KeyFill(sun, probe));
            Shot(cam, "05-shiny-metal", () => Metal(lit));
            Shot(cam, "06-glow-bloom", () => Glow(lit, profile));
            Shot(cam, "07-point-lights", () => Points(at, probe));
            Shot(cam, "08-colour-grade", () => Grade(profile));
            Shot(cam, "09-matcap", () => Matcap(lit));
            Shot(cam, "10-ink-outline", () => Outline(lit));
            Shot(cam, "11-mix", () => { var a = KeyFill(sun, probe); var b = Rim(lit); var c = Haze(cam); return () => { c(); b(); a(); }; });
        }

        static void Shot(Camera cam, string name, System.Func<System.Action> setUp)
        {
            var undo = setUp();
            R4.Render(cam, 1920, 1080, Topic, name);
            undo?.Invoke();
        }

        /// <summary>Four rocks of the field moved round the ships, so the picture has the third material (stone) next to hull and station.</summary>
        static void Rocks(GameRoot root, Vec2 at)
        {
            var sim = root.Driver.Sim;
            var rocks = sim.World.Find<Rock>();
            var spots = new[] { new Vec2(-6f, -5f), new Vec2(-3.5f, -8f), new Vec2(12f, -7f), new Vec2(-7f, 3f), new Vec2(3f, -9f) };
            var n = 0;
            for (var id = 1; rocks != null && id < sim.World.NextId && n < spots.Length; id++)
                if (rocks.Has(id) && sim.World.Bodies.Has(id)) sim.World.Bodies.Get(id) = Body.At(at + spots[n++]);
            root.Driver.Step(1);
        }

        static Light Sun()
        {
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) return l;
            return null;
        }

        static System.Action Rim(List<MeshRenderer> lit)
        {
            var m = new Material(R4.Shader("R4Rim"));
            m.SetColor("_Color", new Color(0.42f, 0.62f, 1f) * 1.3f);
            m.SetFloat("_Power", 3.2f);
            var undo = R4.Overlay(lit, m);
            return () => { undo(); Object.DestroyImmediate(m); };
        }

        static System.Action Shade(List<MeshRenderer> lit)
        {
            var m = new Material(R4.Shader("R4Shade"));
            m.SetFloat("_Low", 0.12f); m.SetFloat("_Down", 0.3f);
            var boxes = new Dictionary<Transform, Bounds>();
            var undo = R4.Overlay(lit, m, null, (r, block) =>
            {
                var top = r.transform;
                if (!boxes.TryGetValue(top, out var b))
                {
                    b = Box(top);
                    for (var p = top.parent; p; p = p.parent) { var pb = Box(p); if (Mathf.Max(pb.size.x, pb.size.z) > 40f) break; b = pb; }   // the whole model (a ship, a rock), not the world round it
                    boxes[top] = b;
                }
                block.SetFloat("_MinY", b.min.y);
                block.SetFloat("_MaxY", b.max.y);
            });
            return () => { undo(); Object.DestroyImmediate(m); };
        }

        static Bounds Box(Transform t)
        {
            var b = new Bounds(t.position, Vector3.zero); var first = true;
            foreach (var o in t.GetComponentsInChildren<MeshRenderer>()) { if (first) { b = o.bounds; first = false; } else b.Encapsulate(o.bounds); }
            return b;
        }

        static System.Action Haze(Camera cam)
        {
            var d = cam.transform.position.y / Mathf.Cos(24f * Mathf.Deg2Rad);   // the camera's distance to the play plane
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.05f, 0.08f, 0.15f);
            RenderSettings.fogStartDistance = d - 9f;
            RenderSettings.fogEndDistance = d + 30f;
            return () => RenderSettings.fog = false;
        }

        static System.Action KeyFill(Light sun, SphericalHarmonicsL2 probe)
        {
            if (!sun) return null;
            var (c, i) = (sun.color, sun.intensity);
            sun.color = new Color(1f, 0.76f, 0.5f);
            sun.intensity = 3.8f * 0.55f;
            const float fill = 3.8f * 0.5f;
            RenderSettings.ambientProbe = Ambient(new Color(0.5f, 0.68f, 1f) * fill, new Color(0.22f, 0.3f, 0.45f) * fill, new Color(0.10f, 0.06f, 0.04f) * fill);
            return () => { sun.color = c; sun.intensity = i; RenderSettings.ambientProbe = probe; };
        }

        static System.Action Metal(List<MeshRenderer> lit)
        {
            var undo = R4.Own(lit, m =>
            {
                var n = m.name;
                if (n.Contains("glass") || n.Contains("solar")) { Set(m, 0.9f, 0.96f); return; }
                if (n.StartsWith("metal") || n.Contains("hull_mid") || n.Contains("hull_dark")) Set(m, 0.92f, 0.82f);
                else if (n.StartsWith("rock") || n.Contains("wreck")) Set(m, 0f, 0.05f);
            });
            var (tex, mode, k) = (RenderSettings.customReflectionTexture, RenderSettings.defaultReflectionMode, RenderSettings.reflectionIntensity);
            var sky = Studio();
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = sky;
            RenderSettings.reflectionIntensity = 1.6f;
            return () => { undo(); RenderSettings.customReflectionTexture = tex; RenderSettings.defaultReflectionMode = mode; RenderSettings.reflectionIntensity = k; Object.DestroyImmediate(sky); };
        }

        static void Set(Material m, float metal, float smooth)
        {
            if (m.HasProperty(MetalId)) m.SetFloat(MetalId, metal);
            if (m.HasProperty(RoughId)) m.SetFloat(RoughId, 1f - smooth);
        }

        static System.Action Glow(List<MeshRenderer> lit, VolumeProfile profile)
        {
            var undo = R4.Own(lit, m => { if (m.HasProperty(EmitId) && !m.name.Contains("vein") && !m.name.StartsWith("rock")) m.SetColor(EmitId, m.GetColor(EmitId) * 3f); });
            if (profile && profile.TryGet<Bloom>(out var bloom))
            {
                var (on, inten, thr) = (bloom.active, bloom.intensity.value, bloom.threshold.value);
                bloom.active = true; bloom.intensity.Override(0.9f); bloom.threshold.Override(0.85f); bloom.scatter.Override(0.6f);
                return () => { undo(); bloom.active = on; bloom.intensity.Override(inten); bloom.threshold.Override(thr); };
            }
            return undo;
        }

        static System.Action Points(Vec2 at, SphericalHarmonicsL2 probe)
        {
            var made = new List<GameObject>();
            void Add(Vector3 p, Color c, float range, float intensity)
            {
                var go = new GameObject("R4 point");
                go.transform.position = p;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
                made.Add(go);
            }
            var p0 = SimSpace.ToWorld(at);
            Add(p0 + new Vector3(0.5f, 11f, -1.5f), new Color(1f, 0.95f, 0.85f), 16f, 18f);     // the ship's own work lamp: what is near it is lit
            Add(p0 + new Vector3(8f, 8f, 4f), new Color(0.4f, 0.9f, 1f), 13f, 16f);            // the crew ship's lamp
            Add(p0 + new Vector3(14f, 7f, 7f), new Color(1f, 0.7f, 0.38f), 20f, 26f);         // the station's floodlights
            Add(p0 + new Vector3(22f, 7f, -6f), new Color(1f, 0.7f, 0.38f), 20f, 26f);
            RenderSettings.ambientProbe = probe * 0.55f;
            return () => { foreach (var g in made) Object.DestroyImmediate(g); RenderSettings.ambientProbe = probe; };
        }

        static System.Action Grade(VolumeProfile profile)
        {
            if (!profile) return null;
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.35f, 0.55f, 0.7f));
            split.highlights.Override(new Color(1f, 0.72f, 0.42f));
            split.balance.Override(-15f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.28f); vig.color.Override(new Color(0.02f, 0.03f, 0.08f));
            profile.TryGet<ColorAdjustments>(out var adj);
            var (con, sat) = adj ? (adj.contrast.value, adj.saturation.value) : (0f, 0f);
            if (adj) { adj.contrast.Override(38f); adj.saturation.Override(32f); }
            return () => { profile.Remove<SplitToning>(); profile.Remove<Vignette>(); if (adj) { adj.contrast.Override(con); adj.saturation.Override(sat); } };
        }

        static System.Action Matcap(List<MeshRenderer> lit)
        {
            var shader = R4.Shader("R4Matcap");
            return R4.Own(lit, m =>
            {
                if (m.renderQueue >= 2900) return;   // glass and clouds stay as they are
                var c = m.HasProperty(BaseId) ? m.GetColor(BaseId) : Color.grey;
                var e = m.HasProperty(EmitId) ? m.GetColor(EmitId) : Color.black;
                m.shader = shader;
                m.SetColor("_BaseColor", c);
                m.SetColor("_Emission", e);
                m.SetFloat("_Shine", m.name.StartsWith("metal") || m.name.Contains("glass") ? 0.7f : 0.25f);
            });
        }

        static System.Action Outline(List<MeshRenderer> lit)
        {
            var m = new Material(R4.Shader("R4Outline"));
            m.SetColor("_Color", new Color(0.015f, 0.02f, 0.035f));
            m.SetFloat("_Width", 0.0032f);
            return R4.Overlay(lit, m, (r, mesh) => mesh.isReadable ? R4.Smooth(mesh) : mesh);
        }

        /// <summary>An ambient light probe of a sky gradient (as WorldLook makes it: a flat colour comes back as itself).</summary>
        static SphericalHarmonicsL2 Ambient(Color sky, Color equator, Color ground)
        {
            const int n = 256;
            var sh = new SphericalHarmonicsL2();
            var white = new SphericalHarmonicsL2();
            var golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
            for (var i = 0; i < n; i++)
            {
                var y = 1f - (i + 0.5f) * 2f / n;
                var r = Mathf.Sqrt(1f - y * y);
                var d = new Vector3(Mathf.Cos(golden * i) * r, y, Mathf.Sin(golden * i) * r);
                sh.AddDirectionalLight(d, y >= 0f ? Color.Lerp(equator, sky, y) : Color.Lerp(equator, ground, -y), 1f / n);
                white.AddDirectionalLight(d, Color.white, 1f / n);
            }
            var one = new Color[1];
            white.Evaluate(new[] { Vector3.up }, one);
            return sh * (1f / Mathf.Max(1e-4f, one[0].r));
        }

        /// <summary>A studio sky for metal to mirror: a bright warm band at the horizon, cool blue above, dark below.</summary>
        static Cubemap Studio()
        {
            const int size = 32;
            var cube = new Cubemap(size, TextureFormat.RGBA32, true) { name = "R4 studio" };
            var px = new Color[size * size];
            for (var face = 0; face < 6; face++)
            {
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = -((y + 0.5f) / size * 2f - 1f);
                        var d = (face switch { 0 => new Vector3(1f, v, -u), 1 => new Vector3(-1f, v, u), 2 => new Vector3(u, 1f, -v), 3 => new Vector3(u, -1f, v), 4 => new Vector3(u, v, 1f), _ => new Vector3(-u, v, -1f) }).normalized;
                        var band = Mathf.Exp(-Mathf.Pow((d.y - 0.15f) / 0.12f, 2f)) + 1.3f * Mathf.Exp(-Mathf.Pow((d.y - 0.9f) / 0.06f, 2f)) * Mathf.Clamp01(0.5f + d.x);
                        var c = Color.Lerp(new Color(0.05f, 0.06f, 0.1f), new Color(0.35f, 0.5f, 0.9f), Mathf.Clamp01(d.y)) + new Color(1.4f, 1.15f, 0.85f) * band;
                        px[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                    }
                cube.SetPixels(px, (CubemapFace)face);
            }
            cube.Apply(true, true);
            return cube;
        }
    }
}
