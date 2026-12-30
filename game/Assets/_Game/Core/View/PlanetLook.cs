using System;
using System.Collections.Generic;
using GD.Core.Sim;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GD.Core.View
{
    /// <summary>Puts the planets' look (data/light.json → paint.planets, Resources/Planet.shader) on a planet's model: all its ground becomes one surface with one material, so a planet is one draw (its rings another).
    /// The faces stay the model's own. The land and sea of a model keep their places, their colours are smoothed over the corners faces share. Made once a model and shared by every planet that has it.</summary>
    public static class PlanetLook
    {
        const int RampSize = 256;
        static readonly Dictionary<Mesh, Mesh> grounds = new Dictionary<Mesh, Mesh>();
        static readonly Dictionary<PlanetTuning, Texture2D> ramps = new Dictionary<PlanetTuning, Texture2D>();
        static Shader shader;

        /// <summary>Dresses <paramref name="model"/> (its materials are the finished ones or the imported ones: only their names count) as the planet <paramref name="id"/>, its colours muted and tinted; <paramref name="name"/> gives every planet its own
        /// ground. Returns its material, the caller's to throw away, or null when the data has no such planet.</summary>
        public static Material Dress(GameObject model, string id, Color tint, float mute, string name)
        {
            var look = PaintLook.Planet(id);
            if (look == null) return null;
            if (!shader) shader = Resources.Load<Shader>("Planet");
            var made = new Material(shader) { name = "Planet " + name };
            Set(made, look, tint, mute, Seed(name));
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var r)) continue;
                var mats = r.sharedMaterials;
                var kept = new List<int>();   // the submeshes that are no ground
                for (var i = 0; i < mats.Length; i++) if (!mats[i] || (Array.IndexOf(look.Materials, mats[i].name) < 0 && Array.IndexOf(look.Hidden, mats[i].name) < 0)) kept.Add(i);
                if (kept.Count == mats.Length) continue;
                filter.sharedMesh = Ground(filter.sharedMesh, mats, look, kept);
                var now = new Material[kept.Count + 1];
                now[0] = made;
                for (var i = 0; i < kept.Count; i++) now[i + 1] = mats[kept[i]];
                r.sharedMaterials = now;
            }
            return made;
        }

        static void Set(Material m, PlanetTuning look, Color tint, float mute, int seed)
        {
            float Chance(int k) => PaintLook.Hash(seed, k, 11);
            Vector4 by = tint.linear; by.w = mute;
            m.SetFloat("_Kind", (float)look.Ground);
            m.SetFloat("_Dusk", look.Dusk);
            m.SetVector("_Tint", by);
            var spin = look.Ground == PlanetGround.Rock ? 360f * Chance(0) : 0f;   // which side of the rock is seen; a storm and Earth's land face the camera
            var turn = Quaternion.AngleAxis(spin, Vector3.up) * Quaternion.FromToRotation(new Vector3(look.Axis[0], look.Axis[1], look.Axis[2]), Vector3.up);
            m.SetVector("_Turn", new Vector4(turn.x, turn.y, turn.z, turn.w));
            m.SetVector("_Seed", new Vector4(Chance(1), Chance(2), Chance(3), look.Haze));
            m.SetVector("_Ground", new Vector4(look.Relief, look.Craters, look.Night, look.Air));
            var cap = Linear(look.Cap, look.Cap == null ? 2f : look.CapAt);
            if (look.Ground == PlanetGround.Gas) cap = Vector4.Lerp(new Vector4(cap.y, cap.y, cap.y, cap.w), cap, Mathf.InverseLerp(-.1f, .1f, tint.r - tint.b));   // a cold planet's storm is only darker, not red
            m.SetVector("_Cap", cap);
            m.SetVector("_Cloud", Linear(look.Clouds?.Colour, look.Clouds?.Cover ?? 0f));
            m.SetVector("_Sky", new Vector4(look.Clouds?.Shadow ?? 0f, 1f / look.Turn, look.Cap == null ? 0f : look.Storm, look.Storm * .5f * (Chance(4) - .5f)));
            if (look.Ramp.Length > 0) m.SetTexture("_Ramp", Ramp(look));
        }

        static Vector4 Linear(string hex, float last)
        {
            var c = hex == null ? Vector4.one : PaintLook.Linear(hex);
            c.w = last;
            return c;
        }

        /// <summary>The colours of the data in a row, each flowing softly into the next.</summary>
        static Texture2D Ramp(PlanetTuning look)
        {
            if (ramps.TryGetValue(look, out var made) && made) return made;
            made = new Texture2D(RampSize, 1, TextureFormat.RGBA32, false, false) { name = "Planet colours", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var stops = look.Ramp;
            var colours = Array.ConvertAll(stops, s => ColorUtility.TryParseHtmlString(s.Colour, out var c) ? c : Color.white);
            for (int x = 0, k = 0; x < RampSize; x++)
            {
                var at = x / (RampSize - 1f);
                while (k < stops.Length - 2 && at > stops[k + 1].At) k++;
                made.SetPixel(x, 0, Color.Lerp(colours[k], colours[k + 1], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(stops[k].At, stops[k + 1].At, at))));
            }
            made.Apply(false, true);
            return ramps[look] = made;
        }

        /// <summary>The mesh with its ground as the first submesh (the hidden faces left out) and the others after it.</summary>
        static Mesh Ground(Mesh mesh, Material[] mats, PlanetTuning look, List<int> kept)
        {
            if (grounds.TryGetValue(mesh, out var made) && made) return made;
            made = Object.Instantiate(mesh);
            made.name = mesh.name; made.hideFlags = HideFlags.HideAndDontSave;
            var ground = new List<int>();
            for (var i = 0; i < mats.Length; i++) if (mats[i] && Array.IndexOf(look.Materials, mats[i].name) >= 0) ground.AddRange(mesh.GetTriangles(i));
            if (look.Patches.Length > 0) made.colors = Smooth(mesh, mats, look);
            made.subMeshCount = kept.Count + 1;
            made.SetTriangles(ground, 0);
            for (var i = 0; i < kept.Count; i++) made.SetTriangles(mesh.GetTriangles(kept[i]), i + 1);
            return grounds[mesh] = made;
        }

        /// <summary>Every corner's colour (linear, alpha 1 on land): the mean of the patches that meet there, land and sea apart, so the climates flow into each other and the coasts stay.</summary>
        static Color[] Smooth(Mesh mesh, Material[] mats, PlanetTuning look)
        {
            var points = mesh.vertices;
            var colours = mesh.colors.Length == points.Length ? mesh.colors : new Color[points.Length];
            var sums = new Dictionary<(Vector3Int, bool), Color>();
            var keys = new (Vector3Int, bool)?[points.Length];
            for (var i = 0; i < mats.Length; i++)
            {
                var patch = mats[i] ? Array.Find(look.Patches, p => p.Material == mats[i].name) : null;
                if (patch == null) continue;
                Color colour = PaintLook.Linear(patch.Colour);
                foreach (var v in mesh.GetTriangles(i))
                {
                    var key = (Vector3Int.RoundToInt(points[v] * 1000f), patch.Land);
                    keys[v] = key;
                    sums[key] = (sums.TryGetValue(key, out var sum) ? sum : Color.clear) + new Color(colour.r, colour.g, colour.b, 1f);
                }
            }
            for (var v = 0; v < points.Length; v++)
                if (keys[v] is { } key) { var c = sums[key] / sums[key].a; c.a = key.Item2 ? 1f : 0f; colours[v] = c; }
            return colours;
        }

        /// <summary>A number of the planet's name, the same on every run and machine.</summary>
        static int Seed(string name)
        {
            var seed = 17;
            foreach (var c in name) seed = unchecked(seed * 31 + c);
            return seed & 0xffff;
        }

        /// <summary>The craters' places on the ball and how wide each is, well apart, big ones first (_GDCraters).</summary>
        internal static Vector4[] Craters()
        {
            var made = new Vector4[PlanetTuning.MostCraters];
            var count = 0;
            for (var k = 0; count < made.Length && k < 400; k++)
            {
                float y = PaintLook.Hash(k, 1, 23) * 1.7f - .85f, a = PaintLook.Hash(k, 2, 23) * 2f * Mathf.PI, r = Mathf.Sqrt(1f - y * y);
                var at = new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
                var wide = Mathf.Lerp(.14f, .05f, Mathf.Sqrt(count / (made.Length - 1f)));
                var free = true;
                for (var i = 0; i < count; i++) free &= Vector3.Distance(made[i], at) > (made[i].w + wide) * 1.25f;
                if (free) made[count++] = new Vector4(at.x, at.y, at.z, wide);
            }
            return made;
        }
    }
}
