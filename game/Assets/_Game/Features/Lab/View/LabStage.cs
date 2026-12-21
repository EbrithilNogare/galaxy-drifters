using System;
using System.Collections.Generic;
using GD.Features.Lab.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Lab.View
{
    /// <summary>The flow highlight the Lab screen adds to its picture (the flow plan the user wanted as a highlight, not a screen): a strip of running dashes in the gas's colour along each gas's floor pipe, the corners
    /// flow_&lt;gas&gt;_0..3 of the room's model (art/specs/lab.md), lit for the gas that is chosen and, while a job crafts, for every gas the job uses. The strips stand on the picture's layer and never touch the model.
    /// A model without the corners of a gas gets no strip for it.</summary>
    sealed class LabStage : IDisposable
    {
        /// <summary>The strip's width and its height over the pipe's corners, in metres of the room (<see cref="LabPicture.Metre"/>); the dashes count metres.</summary>
        const float Width = 0.16f, Lift = 0.09f;

        readonly float metre;

        readonly int layer;
        readonly List<GameObject> made = new List<GameObject>();
        readonly GameObject[] flows;

        public LabStage(LabPicture picture, Func<int, Color32> gasColour, int gases)
        {
            layer = picture.Layer;
            metre = picture.Metre > 0f ? picture.Metre : 1f;
            flows = new GameObject[gases];
            var shader = Resources.Load<Shader>("LabGlow");
            if (!shader) { Debug.LogError("Lab: Resources/LabGlow.shader is missing"); return; }
            for (var g = 0; g < gases; g++)
            {
                var path = picture.Flow(g);
                if (path.Length < 2) continue;
                var ink = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                ink.SetColor("_Color", (Color)gasColour(g) * 1.6f); ink.SetFloat("_Src", 1); ink.SetFloat("_Dst", 1); ink.SetFloat("_ZWrite", 0); ink.SetFloat("_Dash", 1.3f);
                flows[g] = Strip("Gas line " + g, ink, path);
                flows[g].SetActive(false);
            }
        }

        /// <summary>A flat strip along the corners (world points), <see cref="Width"/> wide, just over them; V along it counts metres, so the dashes run at a steady size.</summary>
        GameObject Strip(string name, Material material, Vector3[] path)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float along = 0f;
            for (var i = 0; i + 1 < path.Length; i++)
            {
                Vector3 a = path[i] - path[0], b = path[i + 1] - path[0], d = b - a;   // near the strip's own origin: the room is far from the world's
                d.y = 0f;
                var len = d.magnitude;
                if (len < 1e-5f) continue;
                d /= len;
                Vector3 side = new Vector3(-d.z, 0f, d.x) * (Width * metre / 2f), ext = d * (Width * metre / 2f), up = Vector3.up * (Lift * metre);
                var n = v.Count;
                v.Add(a - ext + side + up); v.Add(a - ext - side + up); v.Add(b + ext - side + up); v.Add(b + ext + side + up);
                var m = len / metre;
                uv.Add(new Vector2(0, along)); uv.Add(new Vector2(1, along)); uv.Add(new Vector2(1, along + m)); uv.Add(new Vector2(0, along + m));
                tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                along += m;
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            var go = new GameObject(name) { layer = layer };
            go.transform.position = path[0];
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            made.Add(go);
            return go;
        }

        /// <summary>Lights the pipe of the chosen gas (-1: none) and, while a job crafts, of every gas it uses; a shut collector's pipe stays dark.</summary>
        /// <returns>True while a strip is lit: its dashes move, so the picture must be drawn every frame.</returns>
        public bool Update(LabRoom room, int chosenGas)
        {
            var plan = room.Plan;
            var job = room.QueueCount > 0 ? room.Queue[0] : -1;
            var running = false;
            for (var g = 0; g < flows.Length; g++)
            {
                if (!flows[g]) continue;
                var on = room.Level[g] > 0 && (chosenGas == g || (job >= 0 && plan.Cost[job][g] > 0));
                if (on != flows[g].activeSelf) flows[g].SetActive(on);
                running |= on;
            }
            return running;
        }

        /// <summary>The gases whose pipe is lit now (the tests read it).</summary>
        public bool Lit(int gas) => gas >= 0 && gas < flows.Length && flows[gas] && flows[gas].activeSelf;

        public void Dispose()
        {
            foreach (var go in made)
                if (go)
                {
                    var r = go.GetComponent<MeshRenderer>();
                    if (r && r.sharedMaterial) Kill(r.sharedMaterial);
                    var f = go.GetComponent<MeshFilter>();
                    if (f && f.sharedMesh) Kill(f.sharedMesh);
                    Kill(go);
                }
            made.Clear();
        }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }
}
