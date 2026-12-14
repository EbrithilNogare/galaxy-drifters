using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Fit.View
{
    /// <summary>What the Fit screen puts into its 3D picture besides the ship (<see cref="FitPicture"/>), all on the picture's layer and none of it part of the copy of the ship: a flat tile on every place of the
    /// fitting (a grid cell, an engine tile, a laser slot) with a lit edge and a fill whose colours say what the place is and what the module in hand would do there; the fitted modules as their real models
    /// (data/modules.json <c>model</c>) standing on their cells, the guns on the laser anchors; and the module in hand, which follows the pointer and snaps onto the place it would go.</summary>
    sealed class FitMarks : System.IDisposable
    {
        public sealed class Spot
        {
            public int Cell;
            public Vector3 Centre;
            public readonly Vector3[] Corners = new Vector3[4];
            public Color Edge, Fill;
            public MeshRenderer EdgeR, FillR;
        }

        /// <summary>How high above the floor the tiles lie (over the kit's grid plates) and how wide a tile's edge is, in cells.</summary>
        const float Lift = .03f, Border = .07f;

        readonly FitPicture picture;
        readonly ModelSet set;
        readonly Transform root;
        readonly Material material, over;
        readonly Mesh ring, quad;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<GameObject> models = new List<GameObject>();
        public readonly List<Spot> Spots = new List<Spot>();
        GameObject held;
        string heldId;

        public FitMarks(FitPicture picture, ModelSet set)
        {
            this.picture = picture; this.set = set;
            root = new GameObject("Fit marks") { layer = picture.Layer }.transform;
            root.SetPositionAndRotation(picture.Copy.position, picture.Copy.rotation);
            var shader = Resources.Load<Shader>("FitMark");
            if (!shader) Debug.LogError("Fit: Resources/FitMark.shader is missing");
            material = new Material(shader ? shader : Shader.Find("Hidden/InternalErrorShader")) { name = "Fit mark", hideFlags = HideFlags.HideAndDontSave };
            over = new Material(material) { name = "Fit mark over", hideFlags = HideFlags.HideAndDontSave, renderQueue = 3100 };
            over.SetFloat("_ZTest", (float)CompareFunction.Always);
            ring = Ring(Border); quad = Ring(.5f);
        }

        /// <summary>A flat square frame one unit across with an edge <paramref name="border"/> wide (0.5: a filled square), lying on the floor.</summary>
        static Mesh Ring(float border)
        {
            float o = .5f, i = .5f - border;
            var v = new[] { new Vector3(-o, 0, -o), new Vector3(o, 0, -o), new Vector3(o, 0, o), new Vector3(-o, 0, o), new Vector3(-i, 0, -i), new Vector3(i, 0, -i), new Vector3(i, 0, i), new Vector3(-i, 0, i) };
            var t = new List<int>();
            for (var k = 0; k < 4; k++) { int a = k, b = (k + 1) % 4; t.AddRange(new[] { a, b, 4 + b, a, 4 + b, 4 + a }); }
            if (border >= .5f) t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            var m = new Mesh { name = "Fit tile", vertices = v, triangles = t.ToArray(), hideFlags = HideFlags.HideAndDontSave };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Takes away every tile and model (the module in hand stays).</summary>
        public void Clear()
        {
            foreach (var s in Spots) { Kill(s.EdgeR.gameObject); Kill(s.FillR.gameObject); }
            Spots.Clear();
            foreach (var m in models) Kill(m);
            models.Clear();
        }

        /// <summary>A tile <paramref name="size"/> cells across centred on <paramref name="centre"/> (a point of the floor), its edge in <paramref name="edge"/>.</summary>
        public Spot Add(int cell, Vector3 centre, float size, Color edge, Color fill)
        {
            var s = new Spot { Cell = cell, Centre = centre + Vector3.up * Lift * picture.Scale, Edge = edge, Fill = fill };
            var w = size * picture.Scale;
            var right = root.right * w / 2f; var forward = root.forward * w / 2f;
            s.Corners[0] = s.Centre - right - forward; s.Corners[1] = s.Centre + right - forward; s.Corners[2] = s.Centre + right + forward; s.Corners[3] = s.Centre - right + forward;
            s.FillR = Piece("Fill " + cell, quad, s.Centre, w);
            s.EdgeR = Piece("Edge " + cell, ring, s.Centre + Vector3.up * .002f, w);
            Tint(s, edge, fill);
            Spots.Add(s);
            return s;
        }

        MeshRenderer Piece(string name, Mesh mesh, Vector3 at, float size)
        {
            var go = new GameObject(name) { layer = picture.Layer };
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(at, root.rotation);
            go.transform.localScale = new Vector3(size, 1f, size);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        /// <summary>The tile's colours; <paramref name="onTop"/> draws its edge over whatever stands on it (a lit place under a module).</summary>
        public void Tint(Spot s, Color edge, Color fill, bool onTop = false)
        {
            s.EdgeR.sharedMaterial = onTop ? over : material;   // the fill stays under what stands on the tile (the module in hand)
            block.SetColor("_Color", edge); s.EdgeR.SetPropertyBlock(block);
            block.SetColor("_Color", fill); s.FillR.SetPropertyBlock(block);
            s.FillR.enabled = fill.a > .001f;
        }

        /// <summary>A copy of a module's model, its middle on <paramref name="centre"/>, lying along the ship or across it (<paramref name="turned"/>), with its library parts and the game's finish; null when there is no such model.</summary>
        public GameObject Model(string id, Vector3 centre, bool turned)
        {
            var go = Make(id);
            if (!go) return null;
            Put(go.transform, centre, turned);
            models.Add(go);
            return go;
        }

        GameObject Make(string id)
        {
            var model = set ? set.Find(id) : null;
            if (!model) { Debug.LogError($"Fit: no model \"{id}\" in {ModuleIcons.Resource}"); return null; }
            var go = Object.Instantiate(model, root, false);
            go.name = id;
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        void Put(Transform t, Vector3 centre, bool turned)
        {
            t.SetPositionAndRotation(centre, root.rotation * (turned ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity));
            t.localScale = Vector3.one * picture.Scale;
        }

        /// <summary>The module in hand: its model at <paramref name="at"/> (null: not over the ship, nothing shows), lying along or across. A new model only when the module changes.</summary>
        public void Hold(string id, Vector3? at, bool turned)
        {
            if (id != heldId || !held)
            {
                if (held) Kill(held);
                heldId = id;
                held = id != null ? Make(id) : null;
            }
            if (!held) return;
            held.SetActive(at.HasValue);
            if (at.HasValue) Put(held.transform, at.Value, turned);
        }

        /// <summary>True when a model of the module in hand is in the picture.</summary>
        public bool Holding => held && held.activeSelf;

        /// <summary>Hides or shows a fitted module's model (the one picked up to be moved).</summary>
        public void ShowModel(GameObject model, bool on) { if (model) model.SetActive(on); }

        /// <summary>The tile under a point of the picture (0..1 from the left and the top): the one it lies inside, else the nearest within half a tile; null.</summary>
        public Spot At(Vector2 p)
        {
            Spot best = null;
            var bestD = float.MaxValue;
            var q = new Vector2[4];
            foreach (var s in Spots)
            {
                for (var k = 0; k < 4; k++) q[k] = picture.Where(s.Corners[k]);
                if (Inside(q, p)) return s;
                var c = (Vector2)picture.Where(s.Centre);
                var reach = (q[2] - q[0]).magnitude * .5f;
                var d = (c - p).magnitude;
                if (d < reach && d < bestD) { best = s; bestD = d; }
            }
            return best;
        }

        static bool Inside(Vector2[] q, Vector2 p)
        {
            var sign = 0;
            for (var k = 0; k < 4; k++)
            {
                Vector2 a = q[k], b = q[(k + 1) % 4];
                var cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                var s = cross > 0 ? 1 : cross < 0 ? -1 : 0;
                if (s == 0) continue;
                if (sign == 0) sign = s; else if (s != sign) return false;
            }
            return true;
        }

        static void Kill(GameObject go) { if (!go) return; if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go); }

        public void Dispose()
        {
            Clear();
            if (held) Kill(held);
            if (root) Kill(root.gameObject);
            if (Application.isPlaying) { Object.Destroy(material); Object.Destroy(over); Object.Destroy(ring); Object.Destroy(quad); }
            else { Object.DestroyImmediate(material); Object.DestroyImmediate(over); Object.DestroyImmediate(ring); Object.DestroyImmediate(quad); }
        }
    }
}
