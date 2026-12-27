using System;
using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>The paint rack at the right of the Dry dock (garage_rack, art/specs/place_garage.md): a canister per thing on the <see cref="ScreenRack"/> in its colours, painted as a ship is (its cap is the main
    /// colour, its band and valve the accent), a strap over the ones for sale, a lock over the ones not earned yet, a light round the one shown; the places without a thing stay empty.
    /// The model holds two rows; the game adds the third (<see cref="AddRows"/>).</summary>
    sealed partial class GarageDock
    {
        /// <summary>The canisters of a row (art/places.py CAN_COLS) and the rows the rack is given.</summary>
        const int PerRow = 4, Rows = 3;
        /// <summary>How far the rack comes forward, in rows' depths.</summary>
        const float Forward = 1.3f;
        static readonly string[] Parts = { "canister", "seal", "lock", "ring" };
        /// <summary>The materials of the frame's rails and cradles: the rest of it is its two ends, which a row behind does not repeat.</summary>
        static readonly string[] Rails = { "metal_mid", "metal_black" };
        readonly List<Vector2> caps = new List<Vector2>();
        readonly List<Mesh> railMeshes = new List<Mesh>();

        /// <summary>Rows behind and above the model's two: copies of the second row (canisters, straps, locks and lights) and of the frame's rails and cradles. The whole rack moves toward the camera and the paint monitor up,
        /// so the back row does not stand in front of its words.</summary>
        void AddRows()
        {
            if (Canister(0) is not { } first || Canister(PerRow) is not { } second) return;
            var step = Middle(second) - Middle(first);
            var forward = -Vector3.ProjectOnPlane(step, Vector3.up) * Forward;
            if (Node("garage_rack") is { } rack) rack.position += forward;
            for (var n = 0; n < 2 * PerRow; n++)
                foreach (var part in Parts)
                    if (Node("garage_" + part + "_" + n) is { } t) t.position += forward;
            for (var row = 2; row < Rows; row++)
            {
                for (var n = row * PerRow; n < (row + 1) * PerRow; n++)
                    foreach (var part in Parts) Copy("garage_" + part + "_" + (n - PerRow), "garage_" + part + "_" + n, step);
                if (Copy("garage_rack", "garage_rails_" + row, step * (row - 1)) is { } frame) KeepRails(frame);
            }
            if (Node("garage_screen_paint") is { } face) face.position += Vector3.up * (step.y * (Rows - 2));
        }

        static Vector3 Middle(Transform t) => t.GetComponentInChildren<Renderer>(true) is { } r ? r.bounds.center : t.position;

        Transform Copy(string from, string to, Vector3 step)
        {
            if (Node(from) is not { } source) return null;
            var copy = UnityEngine.Object.Instantiate(source.gameObject, source.parent).transform;
            copy.name = to;
            copy.position = source.position + step;
            return nodes[to] = copy;
        }

        void KeepRails(Transform frame)
        {
            foreach (var mf in frame.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.TryGetComponent<Renderer>(out var r)) continue;
                var mesh = UnityEngine.Object.Instantiate(mf.sharedMesh);
                var materials = r.sharedMaterials;
                for (var i = 0; i < mesh.subMeshCount && i < materials.Length; i++)
                    if (!materials[i] || Array.IndexOf(Rails, materials[i].name) < 0) mesh.SetTriangles(Array.Empty<int>(), i);
                mf.sharedMesh = mesh;
                railMeshes.Add(mesh);
            }
        }

        /// <summary>Where the caps of the canisters on the rack are in the picture (0..1 from the top left).</summary>
        public IReadOnlyList<Vector2> Caps => caps;
        /// <summary>The box of canister <paramref name="n"/>'s cap with the light round it, in the picture.</summary>
        public Rect CapBox(int n) => Box("garage_ring_" + n);

        /// <summary>The box a rect of a monitor's canvas (its units, from the top left) takes in the picture.</summary>
        public Rect Box(RectTransform canvas, Rect part)
        {
            var size = canvas.rect;
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            foreach (var x in new[] { part.xMin, part.xMax })
                foreach (var y in new[] { part.yMin, part.yMax })
                {
                    var v = picture.Where(canvas.TransformPoint(new Vector3(size.xMin + x, size.yMax - y, 0f)));
                    x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
                }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>The canister of place <paramref name="n"/> (the tests read it); null when the rack has no such place.</summary>
        public Transform Canister(int n) => Node("garage_canister_" + n);

        /// <summary>Dresses the rack; what the rack has no place for is left out, with an error once.</summary>
        public void Rack(IReadOnlyList<RackItem> items)
        {
            dirty = 2;
            caps.Clear();
            for (var n = 0; Canister(n) is { } can; n++)
            {
                var some = n < items.Count;
                var item = some ? items[n] : default;
                can.gameObject.SetActive(some);
                Show("garage_seal_" + n, some && item.State == RackState.Sale && !item.On);
                Show("garage_lock_" + n, some && item.State == RackState.Locked);
                Show("garage_ring_" + n, some && item.On);
                if (!some) continue;
                ShipPaint.Apply(can.gameObject, item.Colours);
                caps.Add(CapOf(n));
            }
            if (items.Count > caps.Count) Debug.LogError($"Garage: the rack has {caps.Count} places for {items.Count} paints: raise Rows in GarageDock.Rack.cs");
        }

        /// <summary>The box the whole rack takes in the picture, its canisters too (the back row stands over the frame).</summary>
        public Rect RackBox()
        {
            var all = Box("garage_rack");
            for (var n = 0; Canister(n) != null; n++)
            {
                var b = Box("garage_canister_" + n);
                if (b.width > 0f) all = Rect.MinMaxRect(Mathf.Min(all.xMin, b.xMin), Mathf.Min(all.yMin, b.yMin), Mathf.Max(all.xMax, b.xMax), Mathf.Max(all.yMax, b.yMax));
            }
            return all;
        }

        void Show(string name, bool on) { if (Node(name) is { } t) t.gameObject.SetActive(on); }

        /// <summary>The middle of the light round canister <paramref name="n"/>'s cap, in the picture.</summary>
        Vector2 CapOf(int n)
        {
            if (Node("garage_ring_" + n) is not { } ring || ring.GetComponentInChildren<MeshFilter>(true) is not { } mf || !mf.sharedMesh) return new Vector2(-1f, -1f);
            var v = picture.Where(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
            return new Vector2(v.x, v.y);
        }

        /// <summary>The box a part of the room takes in the picture (0..1 from the top left); a zero rect when the room has none.</summary>
        public Rect Box(string name)
        {
            if (Node(name) is not { } t || t.GetComponentInChildren<Renderer>(true) is not { } r) return Rect.zero;
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            foreach (var c in Corners(r.bounds)) { var v = picture.Where(c); x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
    }
}
