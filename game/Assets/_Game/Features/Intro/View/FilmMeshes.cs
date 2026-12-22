using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Intro.View
{
    /// <summary>The few shapes the film builds itself: boxes in the models' own shader (lit like them, glowing where asked). Everything made here is kept in one list, destroyed with the shot.</summary>
    public sealed class FilmMeshes
    {
        readonly List<Object> made = new List<Object>();
        Mesh box;

        public T Keep<T>(T o) where T : Object { made.Add(o); return o; }

        /// <summary>A material of the models' shader: its surface colour and what it gives off on its own (0: nothing).</summary>
        public Material Paint(Color surface, Color glow, float metal = .1f, float rough = .55f)
        {
            var m = Keep(new Material(Shader.Find(WorldLook.ModelShader)) { name = "Film prop" });
            m.SetColor("baseColorFactor", surface);
            m.SetColor("emissiveFactor", glow);
            m.SetFloat("metallicFactor", metal);
            m.SetFloat("roughnessFactor", rough);
            m.SetFloat("aoPower", 1f);
            return m;
        }

        /// <summary>A box of this size, its middle at <paramref name="at"/> in the parent.</summary>
        public Transform Box(Transform parent, Vector3 at, Vector3 size, Material paint)
        {
            var go = new GameObject("box");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = box ? box : box = Keep(UnitBox());
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return go.transform;
        }

        static Mesh UnitBox()
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colours = new List<Color32>();
            var tris = new List<int>();
            foreach (var n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var a = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.up;
                var b = Vector3.Cross(n, a);
                var i = verts.Count;
                verts.Add((n - a - b) * .5f); verts.Add((n + a - b) * .5f); verts.Add((n + a + b) * .5f); verts.Add((n - a + b) * .5f);
                for (var k = 0; k < 4; k++) { normals.Add(n); colours.Add(new Color32(255, 255, 255, 255)); }
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2); tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
            }
            var mesh = new Mesh { name = "Film box" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public void Clear()
        {
            foreach (var o in made) ModelTint.Remove(o);
            made.Clear();
            box = null;
        }
    }
}
