using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The bursting ships of a fight (the user's pick: shock disc and ember cloud in one): a flash, a cold disc that races out, tilted against the plane, and a cloud of puffs that start as white fire, cool to red and drift
    /// on as dark smoke. All quads of one mesh, each computed from the explosion's age alone, so a stopped clock stops it and a picture at a tick is always the same. The flying chips are <see cref="Sparks"/>. Not entities.</summary>
    public sealed class Explosions
    {
        /// <summary>How long one is seen (seconds), and how many at once: one more takes the oldest's place.</summary>
        public const float Life = 2.5f;
        const int Most = 6, Puffs = 26, Motes = 40, Each = Puffs * 2 + Motes + 5, Capacity = Most * Each;
        const float Smoke = 0f, Glow = 1f, Ring = 2f;
        /// <summary>The disc: how flat it is seen from above, how it is turned, how far it gets (in the ship's radius).</summary>
        const float Flat = 0.62f, Turn = -0.28f, DiscReach = 3f;

        struct Burst { public Vector3 At; public float Radius, Born; public int Seed; public bool Live; }

        static readonly Color White = Color.white, Hot = Hex("#ffd9a0"), Fire = Hex("#ff8a2e"), Red = Hex("#7a1c0c"), Ash = Hex("#1a1c22"), Soot = Hex("#4a413c"), Cold = Hex("#8fd4ff"), Blue = Hex("#5a7cff");
        static readonly Vector3 Across = new Vector3(Mathf.Cos(Turn), 0f, Mathf.Sin(Turn));
        static readonly Vector3 Along = new Vector3(-Across.z * Flat, -Mathf.Sqrt(1f - Flat * Flat), Across.x * Flat);   // it leans toward the camera's side, so the camera's own tilt does not open it to a circle

        readonly Burst[] bursts = new Burst[Most];
        readonly Vector3[] positions = new Vector3[Capacity * 4], kinds = new Vector3[Capacity * 4];
        readonly Color[] colours = new Color[Capacity * 4];
        readonly Mesh mesh;
        readonly GameObject go;
        readonly Material material;
        int next, count, quads;

        /// <summary>The explosions seen now (the tests read it).</summary>
        public int Alive { get; private set; }

        public Explosions(Transform parent, Shader shader)
        {
            var corners = new Vector2[Capacity * 4];
            var triangles = new int[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                corners[v + 1] = new Vector2(1, 0); corners[v + 2] = new Vector2(1, 1); corners[v + 3] = new Vector2(0, 1);
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1; triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "Explosions" };
            mesh.MarkDynamic();
            mesh.SetVertices(positions); mesh.SetUVs(0, corners); mesh.SetNormals(kinds); mesh.SetColors(colours); mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // the quads are in world space and move: never culled by a stale box
            material = new Material(shader) { name = "Explosions" };
            go = new GameObject("Explosions");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
        }

        /// <summary>A ship about <paramref name="radius"/> cells round bursts at <paramref name="at"/> at <paramref name="born"/> (seconds of Sim time).</summary>
        public void Add(Vector3 at, float radius, float born)
        {
            bursts[next] = new Burst { At = at, Radius = radius, Born = born, Seed = count++ * 131, Live = true };
            next = (next + 1) % Most;
        }

        public void Update(float now)
        {
            quads = 0; Alive = 0;
            for (int i = 0; i < Most; i++)
            {
                ref var b = ref bursts[i];
                if (!b.Live) continue;
                var t = now - b.Born;
                if (t < 0f || t >= Life) { b.Live = false; continue; }
                Draw(b, t);
                Alive++;
            }
            if (go.activeSelf != quads > 0) go.SetActive(quads > 0);
            if (quads == 0) return;
            mesh.SetVertices(positions); mesh.SetNormals(kinds); mesh.SetColors(colours);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, quads * 6), MeshUpdateFlags.DontRecalculateBounds);
        }

        void Draw(in Burst b, float t)
        {
            var r = b.Radius;
            for (int i = 0; i < Puffs; i++)
            {
                float angle = Rand(b.Seed + i, 0) * Mathf.PI * 2f, speed = 0.25f + 0.75f * Rand(b.Seed + i, 1), q = Rand(b.Seed + i, 2), age = t - 0.04f - Rand(b.Seed + i, 3) * 0.18f;
                if (age <= 0f) continue;
                var heat = Mathf.Max(0f, 1f - age * 0.75f - q * 0.2f);
                var size = r * (0.21f + 0.27f * q) * Out(age / 0.5f);
                var way = r * 1.1f * speed * Out(age / 1.5f);
                var at = b.At + new Vector3(Mathf.Cos(angle) * way, r * (0.35f + 0.25f * q), Mathf.Sin(angle) * way);
                Flatly(at, size * 1.3f, Color.Lerp(Soot, Heat(heat), Mathf.Min(1f, heat * 1.6f)), 0.85f * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.9f) / 1.4f)), Smoke, q);
                if (heat > 0.35f) Flatly(at, size * 0.9f, Fire * 2f, heat - 0.35f, Glow, q);
            }
            var up = b.At + Vector3.up * (r * 0.5f);
            Flatly(up, r * 0.85f * Out(t / 0.4f), Fire * 2.5f, 1f - Mathf.SmoothStep(0f, 1f, (t - 0.2f) / 0.7f), Glow, 0f);
            if (t < 0.4f) Flatly(up, r * 2f * (0.6f + 0.4f * Out(t / 0.2f)), Hot * 3f, Mathf.Pow(1f - t / 0.4f, 1.5f), Glow, 0f);
            var disc = r * DiscReach * Out(t / 1.5f);
            var left = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 1f);
            if (left <= 0f) return;
            Quad(b.At, Across * disc, Along * disc, Blue, left * 0.3f, Ring, 0f, 0.06f);
            Quad(b.At, Across * disc, Along * disc, Cold * 1.6f, left, Ring, 0f, 0.022f);
            Quad(b.At, Across * (disc * 0.8f), Along * (disc * 0.8f), White, left * 0.6f, Ring, 0f, 0.015f);
            for (int i = 0; i < Motes; i++)
            {
                float angle = Rand(b.Seed + i, 4) * Mathf.PI * 2f, way = disc * (0.8f + 0.16f * Rand(b.Seed + i, 5));
                Flatly(b.At + (Across * Mathf.Cos(angle) + Along * Mathf.Sin(angle)) * way, r * 0.05f, Cold * 2f, left, Glow, 0f);
            }
        }

        void Flatly(Vector3 at, float size, Color color, float left, float kind, float seed) => Quad(at, Vector3.right * size, Vector3.forward * size, color, left, kind, seed, 1f);

        void Quad(Vector3 at, Vector3 u, Vector3 v, Color color, float left, float kind, float seed, float width)
        {
            if (left <= 0f || quads >= Capacity) return;
            int q = quads++ * 4;
            positions[q] = at - u - v; positions[q + 1] = at + u - v; positions[q + 2] = at + u + v; positions[q + 3] = at - u + v;
            color.a = left;
            var how = new Vector3(kind, seed, width);
            for (int k = 0; k < 4; k++) { colours[q + k] = color; kinds[q + k] = how; }
        }

        /// <summary>The colour of something this hot: ash, dark red, fire, pale, white.</summary>
        static Color Heat(float h) => h > 0.75f ? Color.Lerp(Hot, White, (h - 0.75f) * 4f) : h > 0.4f ? Color.Lerp(Fire, Hot, (h - 0.4f) / 0.35f) : h > 0.12f ? Color.Lerp(Red, Fire, (h - 0.12f) / 0.28f) : Color.Lerp(Ash, Red, h / 0.12f);

        /// <summary>Fast at first, then slower, 0 to 1.</summary>
        static float Out(float v) { v = 1f - Mathf.Clamp01(v); return 1f - v * v * v; }

        static float Rand(int i, int n)
        {
            var s = (uint)(i * 6 + n + 1) * 2654435761u;
            s ^= s >> 15; s *= 2246822519u; s ^= s >> 13;
            return (s & 0xFFFFFF) / 16777216f;
        }

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c.linear; }

        public void Clear()
        {
            for (int i = 0; i < Most; i++) bursts[i].Live = false;
            Alive = 0;
            if (go) ModelTint.Remove(go);
            ModelTint.Remove(mesh);
            ModelTint.Remove(material);
        }
    }
}
