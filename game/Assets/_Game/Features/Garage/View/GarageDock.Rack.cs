using System.Collections.Generic;
using GD.Core.View;
using UnityEngine;

namespace GD.Features.Garage.View
{
    /// <summary>The paint wall at the right of the Dry dock (garage_paint_wall, art/specs/place_garage.md): every thing on the <see cref="ScreenRack"/> is sprayed on it in its colours, painted as a ship is (the blot is the
    /// main colour, the stroke across it the accent), with a green lamp when it is owned, a price tag when it is for sale, a bar and a lock when it is not earned yet, and a frame of light round the one shown;
    /// a place without a thing stays bare.</summary>
    sealed partial class GarageDock
    {
        readonly List<Vector2> spots = new List<Vector2>();

        /// <summary>Where the middles of the splashes on the wall are in the picture (0..1 from the top left).</summary>
        public IReadOnlyList<Vector2> Spots => spots;
        /// <summary>The box of splash <paramref name="n"/> with the light round it, in the picture.</summary>
        public Rect SpotBox(int n)
        {
            if (Node("garage_ring_" + n) is not { } ring || ring.GetComponentInChildren<MeshFilter>(true) is not { } mf || !mf.sharedMesh) return Rect.zero;
            float x0 = 1f, x1 = 0f, y0 = 1f, y1 = 0f;
            foreach (var p in mf.sharedMesh.vertices)   // the light's own corners: a box round the leaning, turned board would reach into the next row
            {
                var v = picture.Where(mf.transform.TransformPoint(p));
                x0 = Mathf.Min(x0, v.x); x1 = Mathf.Max(x1, v.x); y0 = Mathf.Min(y0, v.y); y1 = Mathf.Max(y1, v.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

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

        /// <summary>The splash of place <paramref name="n"/>; null when the wall has no such place.</summary>
        Transform Splash(int n) => Node("garage_splash_" + n);

        /// <summary>Dresses the wall; what it has no place for is left out, with an error.</summary>
        public void Rack(IReadOnlyList<RackItem> items)
        {
            dirty = 2;
            spots.Clear();
            for (var n = 0; Splash(n) is { } splash; n++)
            {
                var some = n < items.Count;
                var item = some ? items[n] : default;
                splash.gameObject.SetActive(some);
                Show("garage_own_" + n, some && item.State == RackState.Own);
                Show("garage_sale_" + n, some && item.State == RackState.Sale);
                Show("garage_lock_" + n, some && item.State == RackState.Locked);
                Show("garage_ring_" + n, some && item.On);
                if (!some) continue;
                ShipPaint.Apply(splash.gameObject, item.Colours);
                spots.Add(SpotOf(n));
            }
            if (items.Count > spots.Count) Debug.LogError($"Garage: the paint wall has {spots.Count} places for {items.Count} paints: raise PLACES in art/places.py");
        }

        /// <summary>The box the whole wall takes in the picture.</summary>
        public Rect RackBox() => Box("garage_paint_wall");

        void Show(string name, bool on) { if (Node(name) is { } t) t.gameObject.SetActive(on); }

        /// <summary>The middle of the light round splash <paramref name="n"/>, in the picture.</summary>
        Vector2 SpotOf(int n)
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
