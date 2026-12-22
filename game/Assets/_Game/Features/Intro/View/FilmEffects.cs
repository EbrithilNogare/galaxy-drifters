using System.Collections.Generic;
using GD.Features.Intro.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Intro.View
{
    /// <summary>The laser beams and the hits of a shot, with the game's own effect shaders (GD/BeamLine and GD/Spark, found by name in Resources: without them, a game with no fighting, a shot just has none).
    /// Everything is computed from the shot's time, so a moment always looks the same.</summary>
    sealed class FilmEffects
    {
        const string BeamShader = "BeamLine", SparkShader = "Spark";
        const float BeamWidth = .7f;
        const int Streaks = 30, Chips = 8, BitsEach = Streaks + Chips + 3;

        readonly FilmShot shot;
        readonly List<(Transform body, Material material, GameObject go)> beams = new List<(Transform, Material, GameObject)>();
        readonly Mesh mesh;
        readonly Vector3[] positions, kinds;
        readonly Color[] colours;

        public FilmEffects(FilmShot shot, Transform parent, FilmMeshes meshes)
        {
            this.shot = shot;
            var line = Resources.Load<Shader>(BeamShader);
            if (line && shot.Beams.Length > 0)
            {
                var quad = meshes.Keep(Ribbon());
                foreach (var b in shot.Beams)
                {
                    var go = Renderer("beam", parent, quad, meshes.Keep(new Material(line) { name = "Film beam" }));
                    beams.Add((go.transform, go.GetComponent<MeshRenderer>().sharedMaterial, go));
                }
            }
            var spark = Resources.Load<Shader>(SparkShader);
            if (!spark || shot.Blasts.Length == 0) return;
            var count = shot.Blasts.Length * BitsEach;
            positions = new Vector3[count * 4]; kinds = new Vector3[count * 4]; colours = new Color[count * 4];
            var corners = new Vector2[count * 4];
            var triangles = new int[count * 6];
            for (var i = 0; i < count; i++)
            {
                int v = i * 4, t = i * 6;
                corners[v] = new Vector2(0, 0); corners[v + 1] = new Vector2(1, 0); corners[v + 2] = new Vector2(1, 1); corners[v + 3] = new Vector2(0, 1);
                triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1; triangles[t + 3] = v; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            mesh = meshes.Keep(new Mesh { name = "Film sparks" });
            mesh.MarkDynamic();
            mesh.SetVertices(positions);
            mesh.SetUVs(0, corners);
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200000f);   // the bits are in world space: never culled by a stale box
            Renderer("sparks", parent, mesh, meshes.Keep(new Material(spark) { name = "Film sparks" }));
        }

        static GameObject Renderer(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        /// <summary>A unit ribbon lying flat: x across (uv -1 to 1), z along (uv 0 to 1).</summary>
        static Mesh Ribbon()
        {
            var mesh = new Mesh { name = "Film beam ribbon" };
            mesh.SetVertices(new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(.5f, 0f, -.5f), new Vector3(.5f, 0f, .5f), new Vector3(-.5f, 0f, .5f) });
            mesh.SetUVs(0, new[] { new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The effects at a moment, facing the camera. <paramref name="muzzle"/> gives where a beam's gun is (world), <paramref name="origin"/> is the stage's place in the world.</summary>
        public void Draw(float time, Camera camera, Vector3 origin, System.Func<string, Vector3> muzzle)
        {
            for (var i = 0; i < beams.Count; i++)
            {
                var b = shot.Beams[i];
                var on = FilmTime.Within(b.Shown, time);
                beams[i].go.SetActive(on);
                if (!on) continue;
                var from = muzzle(b.Gun);
                var to = origin + FilmTime.Place(b.To);
                var d = to - from;
                var middle = (from + to) * .5f;
                var toEye = Vector3.ProjectOnPlane(camera.transform.position - middle, d).normalized;
                beams[i].body.SetPositionAndRotation(middle, Quaternion.LookRotation(d.normalized, toEye));
                var grow = Mathf.Clamp01((time - b.Shown[0]) / .12f);
                beams[i].body.localScale = new Vector3(BeamWidth * (.6f + .4f * grow), 1f, d.magnitude);
                var m = beams[i].material;
                var glow = FilmTime.Colour(b.Color);
                m.SetColor("_Color", glow);
                m.SetColor("_Core", Color.Lerp(glow, Color.white, .7f));
                m.SetFloat("_CoreW", .18f);
                m.SetFloat("_Flicker", 1f - .25f * Mathf.Abs(Mathf.Sin(time * 66f)));
                m.SetFloat("_Grow", Mathf.Max(.02f, grow));
                m.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
            }
            if (!mesh) return;
            var n = 0;
            for (var i = 0; i < shot.Blasts.Length; i++) Blast(i, time, camera.transform, origin, ref n);
            for (var v = n * 4; v < positions.Length; v++) { positions[v] = origin; colours[v] = Color.clear; }
            mesh.SetVertices(positions);
            mesh.SetNormals(kinds);
            mesh.SetColors(colours);
        }

        void Blast(int index, float time, Transform eye, Vector3 origin, ref int n)
        {
            var b = shot.Blasts[index];
            var age = time - b.Time;
            if (age < 0f) return;
            var at = origin + FilmTime.Place(b.At);
            var size = b.Size;
            var colour = FilmTime.Colour(b.Color);
            Vector3 right = eye.right, up = eye.up;
            if (age < .16f) Quad(ref n, at, right, up, size * 1.5f * (1f - age / .16f), size * 1.5f * (1f - age / .16f), Color.Lerp(Color.white, colour, .25f), 0f, 0f);
            if (age < .5f) Quad(ref n, at, right, up, size * (.7f + 1.6f * age), size * (.7f + 1.6f * age), colour * Square(1f - age / .5f), 0f, 0f);
            if (age < .42f) Quad(ref n, at, right, up, size * (.5f + 3.6f * age), size * (.5f + 3.6f * age), colour * (.7f * (1f - age / .42f)), 0f, 1f);
            for (var k = 0; k < Streaks + Chips; k++)
            {
                var chip = k >= Streaks;
                var life = (chip ? .9f : .3f) + .5f * FilmTime.Chance(index, k, 1);
                if (age >= life) continue;
                var fly = new Vector3(FilmTime.Chance(index, k, 2) - .5f, FilmTime.Chance(index, k, 3) - .5f, FilmTime.Chance(index, k, 4) - .5f).normalized;
                var speed = size * (chip ? 1f : 2f + 3f * FilmTime.Chance(index, k, 5));
                var left = 1f - age / life;
                var p = at + fly * (speed * age * (1f - .35f * age));
                if (chip) Quad(ref n, p, right, up, size * .09f, size * .09f, new Color(.55f, .24f, .08f) * left, 1f, 0f);
                else
                {
                    var along = Vector3.ProjectOnPlane(fly, eye.forward).normalized;
                    var across = Vector3.Cross(eye.forward, along);
                    Quad(ref n, p, along, across, size * .42f * (.4f + left), size * .07f, Color.Lerp(colour, Color.white, left * .6f) * left, 0f, 0f);
                }
            }
        }

        static float Square(float v) => v * v;

        void Quad(ref int n, Vector3 at, Vector3 right, Vector3 up, float width, float height, Color colour, float hard, float ring)
        {
            var v = n * 4;
            if (v + 4 > positions.Length) return;
            var x = right * (width / 2f);
            var y = up * (height / 2f);
            positions[v] = at - x - y; positions[v + 1] = at + x - y; positions[v + 2] = at + x + y; positions[v + 3] = at - x + y;
            colour.a = 1f;
            for (var k = 0; k < 4; k++) { colours[v + k] = colour; kinds[v + k] = new Vector3(hard, ring, 0f); }
            n++;
        }
    }
}
