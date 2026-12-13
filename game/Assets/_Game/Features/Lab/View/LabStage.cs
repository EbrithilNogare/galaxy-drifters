using System;
using System.Collections.Generic;
using GD.Core.View;
using GD.Features.Lab.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Lab.View
{
    /// <summary>What the Lab screen adds to the 3D picture of the lab itself (the user's picks "The glass is the gauge" and the highlight of the flow plan): over every gas tank a dark cover on the part that is empty, a bright line at the level
    /// and three marks on the glass, so the tank shows how full it is; and the gas lines on the floor (the collectors to the header to the crafter, the crafter to the store and the rack) as running dashes in the gas's colour while gas
    /// flows. The objects are made from the model's own plate anchors (one metre is the distance between the first and the last collector over 6.9, art/specs/lab.md), stand on the picture's layer and never touch the ship's model.
    /// A ship whose model lacks the anchors gets no stage at all.</summary>
    sealed class LabStage : IDisposable
    {
        const float Glass = 0.74f, BodyFrom = 0.532f, BodyTo = 2.968f, TankTop = 3.99f;   // metres: the glass of a tank, from its floor; the plate anchor is on top of the tank's frame
        static readonly Vector2[] Tanks = { new Vector2(-6.6f, 3.3f), new Vector2(-4.3f, 3.3f), new Vector2(-2.0f, 3.3f), new Vector2(0.3f, 3.3f) };

        readonly int layer, gases;
        readonly List<GameObject> made = new List<GameObject>();
        readonly Material cover, line;
        readonly Transform[] covers, surfaces, slabs;
        readonly Material[] surfaceInk, flowInk;
        readonly GameObject[] flows;
        readonly GameObject toStore, toRack;
        readonly Vector3 origin, right, far, up = Vector3.up;
        readonly float u;
        readonly float[] shown;

        public bool Ok { get; }

        public LabStage(ShipPicture ship, LabPlan plan, Func<int, Color32> gasColour)
        {
            layer = ship.Layer; gases = plan.Gases;
            var shader = Resources.Load<Shader>("LabGlow");
            Transform[] tops = new Transform[4];
            for (var g = 0; g < 4; g++) if (!ship.FindAnchor("plate_collector_" + plan.GasId[g] + "_", 0, out tops[g])) return;
            if (!shader || gases != 4) return;
            var span = tops[3].position - tops[0].position;
            u = span.magnitude / (Tanks[3].x - Tanks[0].x);
            if (u < 1e-4f) return;
            right = new Vector3(span.x, 0f, span.z).normalized;
            far = Vector3.Cross(up, right);
            if (ship.FindAnchor("plate_store_", 0, out var store) && Vector3.Dot(tops[0].position - store.position, far) < 0f) far = -far;
            origin = tops[0].position - up * (TankTop * u) - right * (Tanks[0].x * u) - far * (Tanks[0].y * u);
            cover = Make(shader, new Color(.025f, .07f, .1f), 1, 0, 1, 0);
            line = Make(shader, new Color(.75f, .95f, 1f), 1, 0, 1, 0);
            covers = new Transform[4]; surfaces = new Transform[4]; slabs = new Transform[4]; surfaceInk = new Material[4]; flowInk = new Material[4]; flows = new GameObject[4];
            shown = new float[4];
            for (var g = 0; g < 4; g++)
            {
                var col = (Color)gasColour(g);
                covers[g] = Prism("Tank cover " + g, cover, Tank(g), Glass + .08f);
                var slab = Object("Gauge strip cover " + g, BoxMesh, cover);   // hides the lit strip down the front of the model's tank above the level: the model's strip is always full
                slab.transform.rotation = Quaternion.LookRotation(far, up);
                slabs[g] = slab.transform;
                surfaceInk[g] = Make(shader, Color.Lerp(col, Color.white, .55f) * 1.1f, 1, 0, 1, 0);
                surfaces[g] = Prism("Tank level " + g, surfaceInk[g], Tank(g), Glass + .085f);
                for (var k = 1; k <= 3; k++) Mark(g, k / 4f);
                flowInk[g] = Make(shader, col * 1.6f, 1, 1, 0, 1.3f);
                flows[g] = Strip("Gas line " + g, flowInk[g], FlowPath(g), .15f);
                flows[g].SetActive(false);
                shown[g] = -1f;
            }
            var cyan = Make(shader, new Color(.37f, .88f, 1f) * 1.6f, 1, 1, 0, 1.3f);
            var violet = Make(shader, new Color(.81f, .65f, 1f) * 1.6f, 1, 1, 0, 1.3f);
            toStore = Strip("Bus to the store", cyan, new[] { new Vector2(.4f, -1.2f), new Vector2(.4f, -1.9f), new Vector2(-5f, -1.9f), new Vector2(-5f, -2.5f) }, .15f);
            toRack = Strip("Bus to the rack", violet, new[] { new Vector2(.4f, -1.9f), new Vector2(5f, -1.9f), new Vector2(5f, -2.5f) }, .15f);
            toStore.SetActive(false); toRack.SetActive(false);
            Ok = true;
        }

        Vector3 Tank(int g) => origin + right * (Tanks[g].x * u) + far * (Tanks[g].y * u);

        Vector2[] FlowPath(int g)
        {
            var lane = (g - 1.5f) * .035f;
            return new[] { new Vector2(Tanks[g].x, 2.4f), new Vector2(Tanks[g].x, 1.4f + lane), new Vector2(-.5f + lane, 1.4f + lane), new Vector2(-.5f + lane, .75f) };
        }

        Material Make(Shader shader, Color colour, float src, float dst, float zwrite, float dash)
        {
            var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_Color", colour); m.SetFloat("_Src", src); m.SetFloat("_Dst", dst); m.SetFloat("_ZWrite", zwrite); m.SetFloat("_Dash", dash);
            return m;
        }

        GameObject Object(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name) { layer = layer };
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            made.Add(go);
            return go;
        }

        /// <summary>A hexagonal prism of height 1 and vertex radius 1 on the floor point <paramref name="at"/>, with its vertices toward the far wall as the model's tanks have; scaled to <paramref name="radius"/> metres.</summary>
        Transform Prism(string name, Material material, Vector3 at, float radius)
        {
            var go = Object(name, PrismMesh, material);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(right, up));   // the glass has its vertices toward the sides, flats to the front
            go.transform.localScale = new Vector3(radius * u, 1f, radius * u);
            return go.transform;
        }

        void Mark(int g, float at)
        {
            var t = Prism("Tank mark " + g, line, Tank(g) + up * ((BodyFrom + at * (BodyTo - BodyFrom)) * u), Glass + .09f);
            t.localScale = new Vector3((Glass + .09f) * u, .03f * u, (Glass + .09f) * u);
        }

        // ---- the meshes, made once

        static Mesh prism, box;

        static Mesh BoxMesh
        {
            get
            {
                if (box) return box;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                var c = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f), new Vector3(-.5f, 1, -.5f), new Vector3(.5f, 1, -.5f), new Vector3(.5f, 1, .5f), new Vector3(-.5f, 1, .5f) };
                v.AddRange(c);
                for (var k = 0; k < 8; k++) uv.Add(Vector2.zero);
                tri.AddRange(new[] { 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0, 4, 7, 6, 4, 6, 5 });
                box = new Mesh { name = "Lab box", hideFlags = HideFlags.HideAndDontSave };
                box.SetVertices(v); box.SetUVs(0, uv); box.SetTriangles(tri, 0);
                box.RecalculateBounds();
                return box;
            }
        }

        static Mesh PrismMesh
        {
            get
            {
                if (prism) return prism;
                var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (var i = 0; i < 6; i++)
                {
                    float a0 = i * Mathf.PI / 3f, a1 = (i + 1) * Mathf.PI / 3f;
                    var n = v.Count;
                    v.Add(new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0))); v.Add(new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1)));
                    v.Add(new Vector3(Mathf.Sin(a1), 1, Mathf.Cos(a1))); v.Add(new Vector3(Mathf.Sin(a0), 1, Mathf.Cos(a0)));
                    for (var k = 0; k < 4; k++) uv.Add(Vector2.zero);
                    tri.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
                    var c = v.Count;   // the top
                    v.Add(new Vector3(0, 1, 0)); v.Add(new Vector3(Mathf.Sin(a0), 1, Mathf.Cos(a0))); v.Add(new Vector3(Mathf.Sin(a1), 1, Mathf.Cos(a1)));
                    for (var k = 0; k < 3; k++) uv.Add(Vector2.zero);
                    tri.AddRange(new[] { c, c + 2, c + 1 });
                }
                prism = new Mesh { name = "Lab prism", hideFlags = HideFlags.HideAndDontSave };
                prism.SetVertices(v); prism.SetUVs(0, uv); prism.SetTriangles(tri, 0);
                prism.RecalculateBounds();
                return prism;
            }
        }

        /// <summary>A flat strip along a path given in metres of the lab (x across, y toward the far wall), <paramref name="width"/> metres wide, just over the floor; V along it counts metres, so dashes run at a steady size.</summary>
        GameObject Strip(string name, Material material, Vector2[] path, float width)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float along = 0f;
            for (var i = 0; i + 1 < path.Length; i++)
            {
                Vector2 a = path[i], b = path[i + 1], d = (b - a).normalized, side = new Vector2(-d.y, d.x) * (width / 2f), ext = d * (width / 2f);
                Vector2 a0 = a - ext + side, a1 = a - ext - side, b0 = b + ext + side, b1 = b + ext - side;
                var n = v.Count;
                foreach (var p in new[] { a0, a1, b1, b0 }) v.Add(origin + right * (p.x * u) + far * (p.y * u) + up * (.011f));
                float len = (b - a).magnitude;
                uv.Add(new Vector2(0, along)); uv.Add(new Vector2(1, along)); uv.Add(new Vector2(1, along + len)); uv.Add(new Vector2(0, along + len));
                tri.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3, n, n + 2, n + 1, n, n + 3, n + 2 });
                along += len;
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            var go = Object(name, mesh, material);
            return go;
        }

        // ---- every frame

        /// <summary>Puts the covers at the levels of the tanks and shows the gas lines that carry gas now: all of them with <paramref name="flow"/>, else the tank that is chosen and the lines of the job that crafts.</summary>
        /// <returns>True when the picture must be drawn again: a level moved, or a line is running (its dashes move with time).</returns>
        public bool Update(LabRoom room, int chosenGas, bool flow)
        {
            if (!Ok) return false;
            var changed = false;
            var plan = room.Plan;
            for (var g = 0; g < 4; g++)
            {
                var share = room.Capacity(g) == 0 ? 0f : (float)((double)room.Gas[g] / room.Capacity(g));
                if (Mathf.Abs(share - shown[g]) > .002f)
                {
                    shown[g] = share; changed = true;
                    var span = (BodyTo - BodyFrom) * u;
                    var level = Tank(g) + up * (BodyFrom * u + share * span);
                    covers[g].position = level; covers[g].localScale = new Vector3((Glass + .08f) * u, Mathf.Max(0f, (1f - share) * span), (Glass + .08f) * u);
                    covers[g].gameObject.SetActive(share < .999f);
                    slabs[g].position = level - far * (.9f * u);
                    slabs[g].localScale = new Vector3(.22f * u, Mathf.Max(0f, (3.32f - BodyFrom) * u - share * span), .12f * u);
                    slabs[g].gameObject.SetActive(share < .999f);
                    surfaces[g].position = level - up * (.035f * u); surfaces[g].localScale = new Vector3((Glass + .085f) * u, .07f * u, (Glass + .085f) * u);
                    surfaces[g].gameObject.SetActive(share > .001f && share < .999f);
                }
            }
            var job = room.QueueCount > 0 ? room.Queue[0] : -1;
            var running = false;
            for (var g = 0; g < 4; g++)
            {
                var on = room.Level[g] > 0 && (flow || chosenGas == g || (job >= 0 && plan.Cost[job][g] > 0));
                if (on != flows[g].activeSelf) { flows[g].SetActive(on); changed = true; }
                running |= on;
            }
            var cell = job >= 0 && plan.Makes[job] == LabPlan.MakesCell; var parts = job >= 0 && plan.Makes[job] == LabPlan.MakesParts;
            if (toStore.activeSelf != (flow || cell)) { toStore.SetActive(flow || cell); changed = true; }
            if (toRack.activeSelf != (flow || parts)) { toRack.SetActive(flow || parts); changed = true; }
            return changed || running || flow || cell || parts;
        }

        public void Dispose()
        {
            foreach (var go in made) if (go) { if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go); }
            made.Clear();
        }
    }
}
