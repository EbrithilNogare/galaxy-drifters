using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Combat.View
{
    /// <summary>The bits of an impact: sparks, flares, rings and debris, as quads of ONE dynamic mesh with one material (shader GD/Spark), so a fight costs one draw call and no allocation once the pool
    /// is made. Every bit is born at a tick time and computed from it (position = start + velocity × age), so a stopped clock stops them and a picture at a tick is always the same.
    /// Flat on the play plane, a little above it. Not entities: nothing in the Sim reads them.</summary>
    public sealed class Sparks
    {
        public const int Capacity = 192;
        /// <summary>The shapes: a streak along its flight (a spark), a round soft dot, a hard square that turns (debris), a thin ring that grows (a ripple).</summary>
        public enum Shape { Streak, Dot, Chip, Ring }

        struct Bit { public Vector3 From, Velocity; public float Born, Life, Size, Grow, Spin; public Color Color; public Shape Shape; public bool Live; }

        readonly Bit[] bits = new Bit[Capacity];
        readonly Vector3[] positions = new Vector3[Capacity * 4], kinds = new Vector3[Capacity * 4];
        readonly Color32[] colours = new Color32[Capacity * 4];
        readonly Vector2[] corners = new Vector2[Capacity * 4];
        readonly Mesh mesh;
        readonly GameObject go;
        readonly Material material;
        int next, alive;

        public int Alive => alive;

        public Sparks(Transform parent, Shader shader)
        {
            for (int i = 0; i < Capacity; i++)
            {
                corners[i * 4] = new Vector2(0, 0); corners[i * 4 + 1] = new Vector2(1, 0); corners[i * 4 + 2] = new Vector2(1, 1); corners[i * 4 + 3] = new Vector2(0, 1);
            }
            var triangles = new int[Capacity * 6];
            for (int i = 0; i < Capacity; i++)
            {
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1; triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            mesh = new Mesh { name = "Sparks" };
            mesh.MarkDynamic();
            mesh.SetVertices(positions);
            mesh.SetUVs(0, corners);
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);   // the bits are in world space and move: never culled by a stale box
            material = new Material(shader) { name = "Sparks" };
            go = new GameObject("Sparks");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Starts a bit at <paramref name="at"/> flying at <paramref name="velocity"/> (cells per second) from the time <paramref name="born"/> (seconds) for <paramref name="life"/> seconds.
        /// <paramref name="grow"/> is how much bigger it is at the end (a ring grows, a spark shrinks: a negative number).</summary>
        public void Emit(Shape shape, Vector3 at, Vector3 velocity, float born, float life, float size, float grow, Color color, float spin = 0f)
        {
            ref var b = ref bits[next];
            next = (next + 1) % Capacity;   // the oldest is overwritten when the pool is full
            b = new Bit { From = at, Velocity = velocity, Born = born, Life = life, Size = size, Grow = grow, Spin = spin, Color = color, Shape = shape, Live = true };
        }

        /// <summary>Moves and draws every bit at <paramref name="now"/> (seconds of Sim time); bits past their life or from the future are dropped.</summary>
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
                var fade = (1f - t) * (1f - t);
                var size = b.Size * (1f + b.Grow * t);
                Vector3 u, v;
                if (b.Shape == Shape.Streak)
                {
                    var along = new Vector3(b.Velocity.x, 0f, b.Velocity.z);
                    var speed = along.magnitude;
                    along = speed > 1e-3f ? along / speed : Vector3.right;
                    u = along * (size * (1.2f + 0.12f * speed)); v = new Vector3(-along.z, 0f, along.x) * (size * 0.45f);
                }
                else
                {
                    var angle = b.Spin * age;
                    u = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * size; v = new Vector3(-u.z, 0f, u.x);
                }
                int q = n * 4;
                var c = (Color32)new Color(b.Color.r, b.Color.g, b.Color.b, fade);
                positions[q] = centre - u - v; positions[q + 1] = centre + u - v; positions[q + 2] = centre + u + v; positions[q + 3] = centre - u + v;
                var kind = new Vector3(b.Shape == Shape.Chip ? 1f : 0f, b.Shape == Shape.Ring ? 1f : 0f, 0f);
                for (int k = 0; k < 4; k++) { colours[q + k] = c; kinds[q + k] = kind; }
                n++;
            }
            alive = n;
            mesh.SetVertices(positions);   // always the whole arrays: the mesh keeps its vertex count (the index buffer was made for all of them), only the first n quads are drawn
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6), MeshUpdateFlags.DontRecalculateBounds);
            go.SetActive(n > 0);
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) bits[i].Live = false;
            alive = 0;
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
