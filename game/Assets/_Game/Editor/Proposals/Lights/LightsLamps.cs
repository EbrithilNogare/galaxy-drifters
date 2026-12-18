using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace GD.Proposals
{
    /// <summary>Proposal only (lights-compare): the lamps of a model. Every anchor <c>light_&lt;kind&gt;_…</c> (a lab tank's <c>light_gas_&lt;gas&gt;_&lt;L&gt;</c>) is a point light of its kind's colour and range
    /// (lamps.json beside this file, written by art/light_bake.py: kind → colour and range in metres, gas → colour, metres per cell). One intensity rule for every real-time lamp:
    /// intensity = <see cref="K"/> × range² (range in world units), so a lamp's brightness at a share of its range is the same whatever the range; <see cref="K"/> is fitted to the Blender bake
    /// (<see cref="Fit"/>), which lit every lamp with a power that grows with its range squared too.</summary>
    internal sealed class LightsLamps
    {
        public const string Dir = "Assets/_Game/Editor/Proposals/Lights/";

        public readonly struct Lamp
        {
            public readonly Transform Anchor;
            public readonly Color Colour;
            public readonly float Range;   // world units
            public readonly bool Gas;
            public Lamp(Transform anchor, Color colour, float range, bool gas) { Anchor = anchor; Colour = colour; Range = range; Gas = gas; }
            public Vector3 Position => Anchor.position;
        }

        readonly Dictionary<string, (Color colour, float metres)> kinds = new Dictionary<string, (Color, float)>();
        readonly Dictionary<string, Color> gases = new Dictionary<string, Color>();
        readonly float cell;
        readonly List<string> gasOrder = new List<string>();

        /// <summary>The rule's factor: intensity = K × range² (world units).</summary>
        public float K { get; set; } = 0.05f;
        public float Cell => cell;
        public IReadOnlyList<string> GasOrder => gasOrder;
        public Color GasColour(string gas) => gases.TryGetValue(gas, out var c) ? c : Color.white;

        public LightsLamps()
        {
            var text = File.ReadAllText(Dir + "lamps.json");
            cell = float.Parse(Regex.Match(text, "\"cell\":\\s*([0-9.]+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            foreach (Match m in Regex.Matches(text, "\"(\\w+)\":\\s*\\[\\s*\"(#[0-9a-fA-F]+)\",\\s*([0-9.]+)\\s*\\]"))
                kinds[m.Groups[1].Value] = (Hex(m.Groups[2].Value), float.Parse(m.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
            var at = text.IndexOf("\"gases\"", System.StringComparison.Ordinal);
            foreach (Match m in Regex.Matches(text.Substring(at), "\"(\\w+)\":\\s*\"(#[0-9a-fA-F]+)\""))
            {
                gases[m.Groups[1].Value] = Hex(m.Groups[2].Value);
                gasOrder.Add(m.Groups[1].Value);
            }
        }

        /// <summary>The lamps of the anchors under <paramref name="root"/> that are active (a hidden tank level has none); <paramref name="scale"/> is one cell in world units.</summary>
        public List<Lamp> Of(GameObject root, float scale, bool gasOnly = false)
        {
            var found = new List<Lamp>();
            foreach (var t in root.GetComponentsInChildren<Transform>(false))
            {
                if (!t.name.StartsWith("light_")) continue;
                var parts = t.name.Split('_');
                if (parts.Length < 3 || !kinds.TryGetValue(parts[1], out var kind)) continue;
                var gas = parts[1] == "gas";
                if (gasOnly && !gas) continue;
                var colour = gas ? GasColour(parts[2]) : kind.colour;
                found.Add(new Lamp(t, colour, kind.metres / cell * scale, gas));
            }
            return found;
        }

        /// <summary>A real-time point light at every lamp (no shadows; one rule for the intensity). Returns them to be destroyed after the picture.</summary>
        public List<Light> Light(List<Lamp> lamps)
        {
            var made = new List<Light>();
            foreach (var l in lamps)
            {
                var go = new GameObject("lamp " + l.Anchor.name);
                go.transform.SetParent(l.Anchor, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = l.Colour;
                light.range = l.Range;
                light.intensity = K * l.Range * l.Range;
                light.shadows = LightShadows.None;
                light.renderMode = LightRenderMode.ForcePixel;
                made.Add(light);
            }
            return made;
        }

        /// <summary>What the bake says one lamp gives a point: its linear colour × range² × cos / distance² (Blender's point light: no range, no shadow), times <see cref="K"/> for Unity.</summary>
        static Vector3 Shine(List<Lamp> lamps, Vector3 p, Vector3 n, bool gasOnly)
        {
            var sum = Vector3.zero;
            foreach (var l in lamps)
            {
                if (gasOnly && !l.Gas) continue;
                var d = l.Position - p;
                var d2 = Mathf.Max(d.sqrMagnitude, 1e-6f);
                var cos = Mathf.Max(0f, Vector3.Dot(n, d) / Mathf.Sqrt(d2));
                var c = l.Colour.linear;
                var w = l.Range * l.Range * cos / d2;
                sum += new Vector3(c.r, c.g, c.b) * w;
            }
            return sum;
        }

        /// <summary>Fits <see cref="K"/> to a baked model (its COLOR_0 is the lamps' light): least squares over every corner that is lit and not clipped at 1 (the file stores 16-bit 0..1).
        /// Returns the sums so two models can be fitted as one, and the relative error of this model's own fit.</summary>
        public static (double xy, double xx, double error, int used) Fit(GameObject baked, List<Lamp> lamps, HashSet<Renderer> only)
        {
            double xy = 0, xx = 0;
            var used = 0;
            var samples = new List<(Vector3 b, Vector3 p)>();
            foreach (var f in baked.GetComponentsInChildren<MeshFilter>(false))
            {
                var mesh = f.sharedMesh;
                if (!mesh || !f.TryGetComponent<Renderer>(out var r) || !r.enabled || (only != null && !only.Contains(r))) continue;
                var v = mesh.vertices; var n = mesh.normals; var c = mesh.colors;
                if (c.Length != v.Length || n.Length != v.Length) continue;
                var m = f.transform.localToWorldMatrix;
                for (var i = 0; i < v.Length; i++)
                {
                    var b = new Vector3(c[i].r, c[i].g, c[i].b);
                    if (Mathf.Max(b.x, Mathf.Max(b.y, b.z)) >= 0.99f) continue;
                    var p = Shine(lamps, m.MultiplyPoint3x4(v[i]), m.MultiplyVector(n[i]).normalized, false);
                    if (p.x + p.y + p.z < 1e-3f) continue;
                    xy += Vector3.Dot(b, p); xx += Vector3.Dot(p, p); used++;
                    samples.Add((b, p));
                }
            }
            var k = xx > 0 ? xy / xx : 0;
            double err = 0, all = 0;
            foreach (var (b, p) in samples) { err += (b - p * (float)k).sqrMagnitude; all += b.sqrMagnitude; }
            double gxy = 0, gxx = 0, gerr = 0, gall = 0;   // the same fit if the file's colours were sRGB-encoded (a check of how the import stores COLOR_0)
            Vector3 Lin(Vector3 b) => new Vector3(Mathf.GammaToLinearSpace(b.x), Mathf.GammaToLinearSpace(b.y), Mathf.GammaToLinearSpace(b.z));
            foreach (var (b, p) in samples) { gxy += Vector3.Dot(Lin(b), p); gxx += Vector3.Dot(p, p); }
            foreach (var (b, p) in samples) { gerr += (Lin(b) - p * (float)(gxy / gxx)).sqrMagnitude; gall += Lin(b).sqrMagnitude; }
            Debug.Log($"Lights fit {baked.name}: linear K {k:0.0000} error {System.Math.Sqrt(err / all):P1}; if sRGB K {gxy / gxx:0.0000} error {System.Math.Sqrt(gerr / gall):P1}");
            return (xy, xx, all > 0 ? System.Math.Sqrt(err / all) : 0, used);
        }

        /// <summary>The baked model without the gas lamps' share (variant 6 lights them in real time): every mesh copied, COLOR_0 minus <paramref name="bakeK"/> (the model's own <see cref="Fit"/>) × what the gas lamps give each corner. Returns the originals to put back.</summary>
        public Dictionary<MeshFilter, Mesh> WithoutGas(GameObject baked, List<Lamp> lamps, float bakeK)
        {
            var originals = new Dictionary<MeshFilter, Mesh>();
            foreach (var f in baked.GetComponentsInChildren<MeshFilter>(false))
            {
                var mesh = f.sharedMesh;
                if (!mesh) continue;
                var v = mesh.vertices; var n = mesh.normals; var c = mesh.colors;
                if (c.Length != v.Length || n.Length != v.Length) continue;
                var m = f.transform.localToWorldMatrix;
                for (var i = 0; i < v.Length; i++)
                {
                    var g = Shine(lamps, m.MultiplyPoint3x4(v[i]), m.MultiplyVector(n[i]).normalized, true) * bakeK;
                    c[i] = new Color(Mathf.Max(0f, c[i].r - g.x), Mathf.Max(0f, c[i].g - g.y), Mathf.Max(0f, c[i].b - g.z), c[i].a);
                }
                var copy = Object.Instantiate(mesh);
                copy.colors = c;
                originals[f] = mesh;
                f.sharedMesh = copy;
            }
            return originals;
        }

        /// <summary>How many of the lamps reach a renderer's box (Unity's per-object rule: a light counts for an object when its range touches the object's bounds).</summary>
        public static int Touching(Renderer r, List<Lamp> lamps)
        {
            var n = 0;
            foreach (var l in lamps) if (r.bounds.SqrDistance(l.Position) < l.Range * l.Range) n++;
            return n;
        }

        static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
    }
}
