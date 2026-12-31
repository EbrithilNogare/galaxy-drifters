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
        /// <summary>A frame's distance from the places it holds, the width of its line and of its glow (cells), and how strong the glow starts.</summary>
        const float FrameOff = .04f, FrameWide = .055f, GlowWide = .3f, GlowShare = .32f;

        readonly FitPicture picture;
        readonly ModelSet set;
        readonly Transform root;
        readonly Material material, over;
        readonly Mesh ring, quad;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly List<GameObject> models = new List<GameObject>(), signs = new List<GameObject>();   // signs: the frames and the pluses
        readonly Dictionary<(float w, float h, bool glow), Mesh> frames = new Dictionary<(float, float, bool), Mesh>();
        readonly Mesh plus;
        /// <summary>The box of each fitted model in the world, measured once where it was put (a fitted model does not move until the screen is drawn again).</summary>
        readonly Dictionary<GameObject, Bounds> boxes = new Dictionary<GameObject, Bounds>();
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
            ring = Ring(Border); quad = Ring(.5f); plus = Plus();
        }

        /// <summary>A flat square frame one unit across with an edge <paramref name="border"/> wide (0.5: a filled square), lying on the floor.</summary>
        static Mesh Ring(float border)
        {
            float o = .5f, i = .5f - border;
            var v = new[] { new Vector3(-o, 0, -o), new Vector3(o, 0, -o), new Vector3(o, 0, o), new Vector3(-o, 0, o), new Vector3(-i, 0, -i), new Vector3(i, 0, -i), new Vector3(i, 0, i), new Vector3(-i, 0, i) };
            var t = new List<int>();
            for (var k = 0; k < 4; k++) { int a = k, b = (k + 1) % 4; t.AddRange(new[] { a, b, 4 + b, a, 4 + b, 4 + a }); }
            if (border >= .5f) t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            return Flat("Fit tile", v, t, null);
        }

        static Mesh Flat(string name, Vector3[] v, List<int> t, Color[] colours)
        {
            if (colours == null) { colours = new Color[v.Length]; for (var i = 0; i < v.Length; i++) colours[i] = Color.white; }
            var m = new Mesh { name = name, vertices = v, colors = colours, triangles = t.ToArray(), hideFlags = HideFlags.HideAndDontSave };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A plus a third of a cell across.</summary>
        static Mesh Plus()
        {
            const float a = .17f, b = .028f;
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var (x, z) in new[] { (a, b), (b, a) })
            {
                var k = v.Count;
                v.Add(new Vector3(-x, 0, -z)); v.Add(new Vector3(x, 0, -z)); v.Add(new Vector3(x, 0, z)); v.Add(new Vector3(-x, 0, z));
                t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            }
            return Flat("Fit plus", v.ToArray(), t, null);
        }

        /// <summary>A frame round a field of <paramref name="w"/> x <paramref name="h"/> cells: its line, or the glow that fades outward from it.</summary>
        static Mesh Round(float w, float h, bool glow)
        {
            float x = w / 2f + FrameOff, z = h / 2f + FrameOff, more = glow ? GlowWide : FrameWide;
            var v = new[] { new Vector3(-x - more, 0, -z - more), new Vector3(x + more, 0, -z - more), new Vector3(x + more, 0, z + more), new Vector3(-x - more, 0, z + more), new Vector3(-x, 0, -z), new Vector3(x, 0, -z), new Vector3(x, 0, z), new Vector3(-x, 0, z) };
            var t = new List<int>();
            for (var k = 0; k < 4; k++) { int a = k, b = (k + 1) % 4; t.AddRange(new[] { a, b, 4 + b, a, 4 + b, 4 + a }); }
            var fade = new Color(1, 1, 1, 0);
            return Flat("Fit frame", v, t, glow ? new[] { fade, fade, fade, fade, Color.white, Color.white, Color.white, Color.white } : null);
        }

        /// <summary>A bright frame with a glow round <paramref name="w"/> x <paramref name="h"/> cells about a point of the floor: here the player can change something.</summary>
        public void Frame(Vector3 centre, float w, float h, Color colour)
        {
            foreach (var glow in new[] { true, false })
            {
                if (!frames.TryGetValue((w, h, glow), out var mesh)) frames[(w, h, glow)] = mesh = Round(w, h, glow);
                Sign(glow ? "Glow" : "Frame", mesh, centre + Vector3.up * (Lift + .004f) * picture.Scale, glow ? new Color(colour.r, colour.g, colour.b, GlowShare) : colour);
            }
        }

        /// <summary>A plus on an empty place: something can go here.</summary>
        public void Empty(Vector3 centre, Color colour) => Sign("Plus", plus, centre + Vector3.up * (Lift + .004f) * picture.Scale, colour);

        void Sign(string name, Mesh mesh, Vector3 at, Color colour)
        {
            var r = Piece(name, mesh, at, picture.Scale);
            block.SetColor("_Color", colour); r.SetPropertyBlock(block);
            signs.Add(r.gameObject);
        }

        /// <summary>Takes away every tile and model (the module in hand stays).</summary>
        public void Clear()
        {
            foreach (var s in Spots) { if (s.EdgeR) Scrap.OffAndKill(s.EdgeR.gameObject); if (s.FillR) Scrap.OffAndKill(s.FillR.gameObject); }   // a scene thrown away (edit-mode tests) took them already
            Spots.Clear();
            foreach (var m in models) Scrap.OffAndKill(m);
            models.Clear();
            foreach (var s in signs) Scrap.OffAndKill(s);
            signs.Clear();
            boxes.Clear();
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
        public GameObject Model(string id, Vector3 centre, ModuleLie turned)
        {
            var go = Make(id);
            if (!go) return null;
            Put(go.transform, centre, turned);
            models.Add(go);
            boxes[go] = BoxOf(go);
            return go;
        }

        GameObject Make(string id)
        {
            var name = LevelLamps.Model(id, out var level);
            var model = set ? set.Find(name) : null;
            if (!model) { Debug.LogError($"Fit: no model \"{name}\" in {ModuleIcons.Resource}"); return null; }
            var go = Object.Instantiate(model, root, false);
            go.name = id;
            ModelParts.Fill(go, set.parts);
            WorldLook.Finish(go);
            LevelLamps.Show(go, level);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = picture.Layer;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        void Put(Transform t, Vector3 centre, ModuleLie turned)
        {
            t.SetPositionAndRotation(centre, root.rotation * Quaternion.Euler(0f, turned.Degrees, 0f));
            t.localScale = new Vector3(turned.Mirrored ? -1f : 1f, 1f, 1f) * picture.Scale;
        }

        /// <summary>The module in hand: its model at <paramref name="at"/> (null: not over the ship, nothing shows), lying along or across. A new model only when the module changes.</summary>
        public void Hold(string id, Vector3? at, ModuleLie turned)
        {
            if (id != heldId || !held)
            {
                if (held) Scrap.OffAndKill(held);
                heldId = id;
                held = id != null ? Make(id) : null;
            }
            if (!held) return;
            held.SetActive(at.HasValue);
            if (!at.HasValue) return;
            Put(held.transform, at.Value, turned);
            var above = BoxOf(held).max.y + .02f * picture.Scale - picture.Ceiling;
            if (above <= 0f) return;   // its top would be cut off with the roof: down along the view, so it stays under the pointer
            var eye = at.Value - picture.Camera.transform.position;
            held.transform.position += eye * (above / Mathf.Max(.01f, -eye.y));
        }

        /// <summary>True when a model of the module in hand is in the picture.</summary>
        public bool Holding => held && held.activeSelf;

        /// <summary>The box of a model in the world: every renderer of it together.</summary>
        public static Bounds BoxOf(GameObject model)
        {
            var box = new Bounds(model.transform.position, Vector3.zero);
            var first = true;
            foreach (var r in model.GetComponentsInChildren<Renderer>(false))
            {
                if (first) { box = r.bounds; first = false; } else box.Encapsulate(r.bounds);
            }
            return box;
        }

        /// <summary>How many visible models are of this id (the fitted ones and the one in hand).</summary>
        public int Visible(string id)
        {
            var n = held && held.activeSelf && held.name == id ? 1 : 0;
            foreach (var m in models) if (m && m.activeSelf && m.name == id) n++;
            return n;
        }

        /// <summary>Hides or shows a fitted module's model (the one picked up to be moved).</summary>
        public void ShowModel(GameObject model, bool on) { if (model) model.SetActive(on); }

        /// <summary>The fitted module a pointer is on, as the player sees it: a module is a solid thing standing on the floor at its real height, so the ray that meets its box (the nearest module when boxes overlap on the screen)
        /// picks that exact module, whatever cells it covers; null when the ray meets none, and the floor tile under the pointer is the answer (<see cref="At(Vector2)"/>). Picking by the floor tile alone took the tile behind a tall
        /// module (playtests 4 and 5: a click on a module acted on another one).</summary>
        public GameObject ModelAt(Ray ray)
        {
            GameObject best = null;
            var bestT = float.MaxValue;
            foreach (var pair in boxes)
                if (pair.Key && pair.Key.activeSelf && pair.Value.IntersectRay(ray, out var t) && t < bestT) { best = pair.Key; bestT = t; }
            return best;
        }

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

        public void Dispose()
        {
            Clear();
            if (held) Scrap.OffAndKill(held);
            if (root) Scrap.OffAndKill(root.gameObject);
            Scrap.Kill(material); Scrap.Kill(over); Scrap.Kill(ring); Scrap.Kill(quad); Scrap.Kill(plus);
            foreach (var m in frames.Values) Scrap.Kill(m);
        }
    }
}
