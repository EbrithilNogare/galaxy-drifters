using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Rim.View
{
    /// <summary>The bits of the storm as quads of ONE dynamic mesh with one material (shader GD/RimBits): a pool of short-lived bits (the flash, the ring and the chips where a rock lands; each is computed from the Sim time it
    /// was born, so a stopped clock stops them and a picture at a tick is always the same) and the streaks of the rocks in the air (set again every frame with <see cref="Streak"/>). A hard cap of <see cref="Capacity"/> quads:
    /// the oldest bit is overwritten, a streak over the cap is skipped. One draw call, no allocation once made. Flat on the play plane. Not entities: nothing in the Sim reads them.</summary>
    public sealed class RimBits
    {
        public const int Capacity = 96, StreakCapacity = 24;
        public enum Shape { Dot, Ring, Chip }

        struct Bit { public Vector3 From, Velocity; public float Born, Life, Size, Grow; public Color Color; public Shape Shape; public bool Live; }

        readonly Bit[] bits = new Bit[Capacity];
        readonly Vector3[] positions = new Vector3[(Capacity + StreakCapacity) * 4], kinds = new Vector3[(Capacity + StreakCapacity) * 4];
        readonly Color32[] colours = new Color32[(Capacity + StreakCapacity) * 4];
        readonly Vector2[] corners = new Vector2[(Capacity + StreakCapacity) * 4];
        readonly Mesh mesh;
        readonly GameObject go;
        readonly Material material;
        int next, alive, streaks;

        /// <summary>Bits alive and streaks set, as of the last <see cref="Update"/>.</summary>
        public int Alive => alive;
        public int Streaks => streaks;

        public RimBits(Transform parent, Shader shader)
        {
            int all = Capacity + StreakCapacity;
            for (int i = 0; i < all; i++)
            {
                corners[i * 4] = new Vector2(0, 0); corners[i * 4 + 1] = new Vector2(1, 0); corners[i * 4 + 2] = new Vector2(1, 1); corners[i * 4 + 3] = new Vector2(0, 1);
            }
            var triangles = new int[all * 6];
            for (int i = 0; i < all; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1; triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "RimBits" };
            mesh.MarkDynamic();
            mesh.SetVertices(positions);
            mesh.SetUVs(0, corners);
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // in world space and moving: never culled by a stale box
            material = new Material(shader) { name = "RimBits" };
            go = new GameObject("Rim bits");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Starts a bit at <paramref name="at"/> flying at <paramref name="velocity"/> (cells a second) from the time <paramref name="born"/> (seconds of Sim time) for <paramref name="life"/> seconds;
        /// <paramref name="grow"/> is how much bigger it is at the end (a ring grows, a chip shrinks: negative).</summary>
        public void Emit(Shape shape, Vector3 at, Vector3 velocity, float born, float life, float size, float grow, Color color)
        {
            bits[next] = new Bit { From = at, Velocity = velocity, Born = born, Life = life, Size = size, Grow = grow, Color = color, Shape = shape, Live = true };
            next = (next + 1) % Capacity;
        }

        /// <summary>Begins a frame's streaks.</summary>
        public void Begin() => streaks = 0;

        /// <summary>A streak from <paramref name="tail"/> to <paramref name="head"/> (world), <paramref name="width"/> cells wide, brightest at the head.</summary>
        public void Streak(Vector3 tail, Vector3 head, float width, Color color)
        {
            if (streaks >= StreakCapacity) return;
            var along = head - tail; along.y = 0f;
            if (along.sqrMagnitude < 1e-6f) return;
            var side = new Vector3(-along.z, 0f, along.x).normalized * (width * 0.5f);
            int q = (Capacity + streaks) * 4;
            positions[q] = tail - side; positions[q + 1] = head - side; positions[q + 2] = head + side; positions[q + 3] = tail + side;
            for (int k = 0; k < 4; k++) { colours[q + k] = color; kinds[q + k] = new Vector3(0f, 0f, 1f); }
            streaks++;
        }

        /// <summary>Moves and draws every bit at <paramref name="now"/> (seconds of Sim time) and the streaks set since <see cref="Begin"/>; bits past their life or from the future are dropped.</summary>
        public void Update(float now)
        {
            int n = 0;
            for (int i = 0; i < Capacity; i++)
            {
                ref var b = ref bits[i];
                if (!b.Live) continue;
                var age = now - b.Born;
                if (age < 0f || age >= b.Life) { b.Live = false; continue; }
                var t = age / b.Life;
                var centre = b.From + b.Velocity * age;
                var size = b.Size * (1f + b.Grow * t);
                var angle = b.Shape == Shape.Chip ? age * 9f : 0f;
                var u = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * size; var v = new Vector3(-u.z, 0f, u.x);
                int q = n * 4;
                var c = (Color32)new Color(b.Color.r, b.Color.g, b.Color.b, (1f - t) * (1f - t));
                positions[q] = centre - u - v; positions[q + 1] = centre + u - v; positions[q + 2] = centre + u + v; positions[q + 3] = centre - u + v;
                var kind = new Vector3(b.Shape == Shape.Chip ? 1f : 0f, b.Shape == Shape.Ring ? 1f : 0f, 0f);
                for (int k = 0; k < 4; k++) { colours[q + k] = c; kinds[q + k] = kind; }
                n++;
            }
            alive = n;
            for (int s = 0; s < streaks; s++)   // the streaks go right after the live bits: copy their four corners down
            {
                int from = (Capacity + s) * 4, to = (n + s) * 4;
                for (int k = 0; k < 4; k++) { positions[to + k] = positions[from + k]; colours[to + k] = colours[from + k]; kinds[to + k] = kinds[from + k]; }
            }
            mesh.SetVertices(positions);   // the whole arrays: the mesh keeps its vertex count (the index buffer was made for all of them), only the first quads are drawn
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, (n + streaks) * 6), MeshUpdateFlags.DontRecalculateBounds);
            go.SetActive(n + streaks > 0);
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) bits[i].Live = false;
            alive = 0; streaks = 0;
            if (go) go.SetActive(false);
        }

        public void Destroy()
        {
            if (go) ModelTint.Remove(go);
            ModelTint.Remove(mesh);
            ModelTint.Remove(material);
        }
    }
}
