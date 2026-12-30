using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;
using UnityEngine.Rendering;

namespace GD.Features.Trade.View
{
    /// <summary>The ore on the Sell side's platforms: a heap of hexagons in the ore's colour, one for every cell the ore fills in the cargo window's honeycomb (Core.View's <see cref="HoldGrid"/>), so a sale takes hexagons
    /// away. Each heap is one mesh of two materials: the coloured tops and the dark feet.</summary>
    sealed partial class TradeHall
    {
        /// <summary>A hexagon in metres: from the middle to a corner, its height, the coloured part of that and the bevel; the columns and rows of a layer; how much sooner a place near the middle is filled than one a layer up.</summary>
        const float HexRadius = 2.35f, HexHigh = 2.1f, HexFoot = .85f, HexBevel = .4f, LayerCost = 5.4f, HexGap = .1f;
        const float PaintKind = 0f;   // GDPaint.hlsl GD_PAINTED
        const int HexColumns = 5, HexRows = 3, HexLayers = 5;

        readonly List<Object> heapMade = new List<Object>();
        readonly Dictionary<string, Material> heapPaint = new Dictionary<string, Material>();
        static List<Vector3> heapPlaces;   // x and z on the platform, y up; the first is filled first

        /// <summary>Puts a heap of <paramref name="hexagons"/> of an ore on a platform.</summary>
        public void Heap(int slot, string ore, Color32 colour, int hexagons)
        {
            var key = HeapKey(ore, hexagons);
            if (slot < 0 || slot >= Slots || stocked[slot] == key && items[slot]) return;
            if (items[slot]) Drop(items[slot]);
            items[slot] = null; stocked[slot] = key;
            dirty = 2;
            Lit(slot, anchors[slot]);
            if (!anchors[slot]) return;
            var go = new GameObject("Heap " + ore, typeof(MeshFilter), typeof(MeshRenderer)) { layer = picture.Layer };
            go.transform.SetParent(pivots[slot], false);
            go.transform.SetPositionAndRotation(anchors[slot].position, Quaternion.LookRotation(Back(), Vector3.up));
            go.transform.localScale = Vector3.one / CellMetres;
            go.GetComponent<MeshFilter>().sharedMesh = HeapMesh(Mathf.Clamp(hexagons, 1, Places().Count), slot);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = new[] { Painted(ore, colour), Painted("foot", new Color32(38, 42, 50, 255)) };
            r.shadowCastingMode = ShadowCastingMode.Off;
            items[slot] = go;
        }

        static string HeapKey(string ore, int hexagons) => "heap " + ore + " " + hexagons;

        void Drop(GameObject goods)
        {
            if (goods.TryGetComponent<MeshFilter>(out var filter) && heapMade.Remove(filter.sharedMesh)) Scrap.Kill(filter.sharedMesh);
            Scrap.Kill(goods);
        }

        Material Painted(string name, Color colour)
        {
            if (heapPaint.TryGetValue(name, out var m) && m) return m;
            var like = FindMaterial("metal_mid") ?? blank;
            m = new Material(like) { name = "heap " + name, hideFlags = HideFlags.HideAndDontSave };
            ModelTint.Surface(m, colour);
            ModelTint.Glow(m, Color.black);
            m.SetFloat("kind", PaintKind); m.SetFloat("picture", 0f); m.SetFloat("metallicFactor", 0f);   // plain paint: the ore's colour is what counts
            heapPaint[name] = m;
            heapMade.Add(m);
            return m;
        }

        /// <summary>The places of the hexagons, the first filled first: a mound that grows out and up from the middle.</summary>
        static List<Vector3> Places()
        {
            if (heapPlaces != null) return heapPlaces;
            var wide = Mathf.Sqrt(3f) * HexRadius + HexGap;
            var found = new List<(Vector3 at, float cost)>();
            for (var layer = 0; layer < HexLayers; layer++)
                for (var row = 0; row < HexRows; row++)
                {
                    var n = HexColumns - (row + layer) % 2;   // every row and every layer lies in the gaps of the one before
                    for (var i = 0; i < n; i++)
                    {
                        var at = new Vector3((i - (n - 1) / 2f) * wide, layer * HexHigh, (row - (HexRows - 1) / 2f) * (1.5f * HexRadius + HexGap));
                        found.Add((at, Mathf.Sqrt(at.x * at.x + at.z * at.z) + layer * LayerCost + .01f * i));
                    }
                }
            found.Sort((a, b) => a.cost.CompareTo(b.cost));
            heapPlaces = new List<Vector3>();
            foreach (var (at, _) in found) heapPlaces.Add(at);
            return heapPlaces;
        }

        Mesh HeapMesh(int n, int seed)
        {
            var v = new List<Vector3>(); var normals = new List<Vector3>();
            List<int> top = new List<int>(), foot = new List<int>();
            void Face(List<int> into, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var normal = Vector3.Cross(b - a, c - a).normalized;
                var k = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (var i = 0; i < 4; i++) normals.Add(normal);
                into.Add(k); into.Add(k + 1); into.Add(k + 2); into.Add(k); into.Add(k + 2); into.Add(k + 3);
            }
            for (var h = 0; h < n; h++)
            {
                var at = Places()[h];
                var turn = Mathf.Sin(h * 12.9f + seed * 4.1f) * 3.5f;   // laid by hand
                Vector3 Corner(int k, float radius, float y)
                {
                    var a = (60f * k + 30f + turn) * Mathf.Deg2Rad;   // a corner points in depth, as in the cargo window
                    return at + new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                }
                float r = HexRadius - HexGap, inner = r - HexBevel, high = HexHigh - .06f;
                for (var k = 0; k < 6; k++)
                {
                    Face(foot, Corner(k + 1, r, 0f), Corner(k, r, 0f), Corner(k, r, HexFoot), Corner(k + 1, r, HexFoot));
                    Face(top, Corner(k + 1, r, HexFoot), Corner(k, r, HexFoot), Corner(k, r, high - HexBevel), Corner(k + 1, r, high - HexBevel));
                    Face(top, Corner(k + 1, r, high - HexBevel), Corner(k, r, high - HexBevel), Corner(k, inner, high), Corner(k + 1, inner, high));
                }
                Face(top, Corner(2, inner, high), Corner(1, inner, high), Corner(0, inner, high), Corner(5, inner, high));
                Face(top, Corner(5, inner, high), Corner(4, inner, high), Corner(3, inner, high), Corner(2, inner, high));
            }
            var mesh = new Mesh { name = "Heap", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32, subMeshCount = 2 };
            mesh.SetVertices(v); mesh.SetNormals(normals);
            mesh.SetTriangles(top, 0); mesh.SetTriangles(foot, 1);
            mesh.RecalculateBounds();
            heapMade.Add(mesh);
            return mesh;
        }

        void DisposeHeaps()
        {
            foreach (var thing in heapMade) if (thing) Scrap.Kill(thing);
            heapMade.Clear(); heapPaint.Clear();
        }
    }
}
