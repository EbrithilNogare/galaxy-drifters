using System.Collections.Generic;
using System.Text.RegularExpressions;
using GD.Core.View;
using UnityEngine;

namespace GD.DebugMenu
{
    /// <summary>The Materials page's stage: a cube, a sphere, a torus, a rock and a ship laid on the flat play plane, all wearing the one material that is picked. Each object turns on its own (a drag that starts on it),
    /// or all together (a drag that starts on empty space). The ship keeps the lights and windows it has in the game, so the hull shows the material and the lamps still read as lamps. Patterns of the material shaders are
    /// the same size in the world on every object (GDCommon.hlsl), so the five show how one material sits on a flat face, a curve, a ring, a faceted lump and a real hull.</summary>
    public sealed class MaterialStage
    {
        /// <summary>One thing on the stage. The pivot sits in its slot and carries the turning and the display scale; the body hangs from it, its bounds' centre on the pivot.</summary>
        public sealed class Item
        {
            public string Name;
            public Transform Pivot;
            public float Radius;                       // in the world, for picking
            public Quaternion Rest = Quaternion.identity, Spin = Quaternion.identity;
            public Renderer[] Renderers = System.Array.Empty<Renderer>();
            public Material[][] Own = System.Array.Empty<Material[]>();   // each renderer's own (finished) materials, to keep the lamps
        }

        const float Size = 4f;                                              // the plain shapes are this big; the rock is scaled to it
        static readonly Vector2 ShipBox = new Vector2(9f, 5.2f);            // the ship is scaled to lie inside this (x, z)
        static readonly Regex Lights = new Regex("glow|lamp|window|glass|^light_|screen|solar", RegexOptions.Compiled);

        public readonly Transform Root;
        readonly List<Item> items = new();
        Item ship;
        Material current;

        public MaterialStage(Transform parent)
        {
            Root = new GameObject("Material stage").transform;
            Root.SetParent(parent, false);
        }

        public IReadOnlyList<Item> Items => items;
        public Item Ship => ship;

        /// <summary>Where the camera looks and how much room the stage needs: half its width and depth on the plane, and its height.</summary>
        public Vector3 Centre => new Vector3(0.3f, 0f, -0.4f);
        public Vector3 Half => new Vector3(8.2f, 2.4f, 6.4f);

        public void AddShapes()
        {
            AddMesh("Cube", StageShapes.Cube(Size * 0.82f), new Vector3(-5.2f, 0f, 3.4f));
            AddMesh("Sphere", StageShapes.Sphere(Size * 0.5f), new Vector3(0f, 0f, 3.4f));
            AddMesh("Torus", StageShapes.Torus(Size * 0.36f, Size * 0.15f), new Vector3(5.2f, 0f, 3.4f));
        }

        public void AddRock(ModelCatalog.Entry e, GameObject parts) => AddModel("Rock", e, parts, new Vector3(-5.2f, 0f, -3.4f), new Vector2(Size, Size));

        /// <summary>Puts <paramref name="e"/> in the ship's place (the first time, or another one: the old one goes).</summary>
        public void SetShip(ModelCatalog.Entry e, GameObject parts)
        {
            if (ship != null) { Object.Destroy(ship.Pivot.gameObject); items.Remove(ship); }
            ship = AddModel("Ship", e, parts, new Vector3(2.7f, 0f, -3.4f), ShipBox);
            if (current) Apply(current);
        }

        Item AddMesh(string name, Mesh mesh, Vector3 at)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(Root, false);
            pivot.localPosition = at;
            var body = new GameObject("Body");
            body.transform.SetParent(pivot, false);
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = body.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var item = new Item { Name = name, Pivot = pivot, Radius = mesh.bounds.extents.magnitude * 0.7f, Renderers = new Renderer[] { r }, Own = new Material[1][] { null } };
            items.Add(item);
            return item;
        }

        Item AddModel(string name, ModelCatalog.Entry e, GameObject parts, Vector3 at, Vector2 box)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(Root, false);
            var body = Object.Instantiate(e.model, pivot, false);
            body.name = e.name;
            ModelParts.Fill(body, e.Library(parts));
            ModelParts.Show(body, Side.Outside, detail: true);
            WorldLook.Finish(body);                                      // the lamps and windows as the game draws them
            var bounds = ModelParts.BoundsOf(body);
            body.transform.localPosition = -bounds.center;
            var rest = Quaternion.identity;
            var size = bounds.size;
            if (name == "Ship" && size.z > size.x) { rest = Quaternion.Euler(0f, 90f, 0f); size = new Vector3(size.z, size.y, size.x); }   // lies along the plane's width
            var scale = Mathf.Min(box.x / Mathf.Max(0.01f, size.x), box.y / Mathf.Max(0.01f, size.z));
            if (name != "Ship") scale = box.x / Mathf.Max(0.01f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            pivot.localPosition = at;
            pivot.localScale = Vector3.one * scale;
            pivot.localRotation = rest;
            var rs = body.GetComponentsInChildren<Renderer>(true);
            var own = new Material[rs.Length][];
            for (var k = 0; k < rs.Length; k++) own[k] = rs[k].sharedMaterials;
            var item = new Item { Name = name, Pivot = pivot, Rest = rest, Spin = rest, Radius = bounds.extents.magnitude * scale * 0.75f, Renderers = rs, Own = own };
            items.Add(item);
            return item;
        }

        /// <summary>Every object wears <paramref name="m"/>; on the models only the slots that are not lamps or windows (they keep the game's).</summary>
        public void SetMaterial(Material m)
        {
            current = m;
            Apply(m);
        }

        void Apply(Material m)
        {
            foreach (var item in items)
                for (var k = 0; k < item.Renderers.Length; k++)
                {
                    var r = item.Renderers[k];
                    if (!r) continue;
                    var own = item.Own[k];
                    if (own == null) { r.sharedMaterial = m; continue; }
                    var now = new Material[own.Length];
                    for (var s = 0; s < own.Length; s++) now[s] = own[s] && Lights.IsMatch(own[s].name) ? own[s] : m;
                    r.sharedMaterials = now;
                }
        }

        /// <summary>The object nearest to the camera that <paramref name="ray"/> passes through (a ball round each), or null.</summary>
        public Item Pick(Ray ray)
        {
            Item best = null;
            var bestT = float.MaxValue;
            foreach (var item in items)
            {
                var to = item.Pivot.position - ray.origin;
                var along = Vector3.Dot(to, ray.direction);
                if (along < 0f) continue;
                var miss = (to - ray.direction * along).magnitude;
                if (miss > item.Radius) continue;
                var t = along - Mathf.Sqrt(item.Radius * item.Radius - miss * miss);
                if (t < bestT) { bestT = t; best = item; }
            }
            return best;
        }

        /// <summary>Turns <paramref name="item"/> (every object when null) by a drag of this many pixels, as the single-model viewer does: sideways about the world's up, up and down about the camera's right.</summary>
        public void Turn(Item item, Vector2 pixels, Transform camera, float perPixel)
        {
            var step = Quaternion.AngleAxis(-pixels.x * perPixel, Vector3.up) * Quaternion.AngleAxis(pixels.y * perPixel, camera.right);
            if (item != null) { item.Spin = step * item.Spin; item.Pivot.localRotation = item.Spin; return; }
            foreach (var i in items) { i.Spin = step * i.Spin; i.Pivot.localRotation = i.Spin; }
        }

        /// <summary>Everything slowly turning about the world's up (the Spin key).</summary>
        public void Tick(float dt, bool spin, float degreesPerSecond)
        {
            if (!spin) return;
            var step = Quaternion.AngleAxis(degreesPerSecond * dt, Vector3.up);
            foreach (var i in items) { i.Spin = step * i.Spin; i.Pivot.localRotation = i.Spin; }
        }

        /// <summary>Every object back to how it was put (the ship lying along the width).</summary>
        public void Reset()
        {
            foreach (var i in items) { i.Spin = i.Rest; i.Pivot.localRotation = i.Rest; }
        }
    }
}
