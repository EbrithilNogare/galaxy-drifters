using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The mark of the picked system (the user's pick "Hex chase"): a hexagon on its point round the star and its name, dim, with a lit stretch of its edge running clockwise round it and each corner flaring as it passes.
    /// One mesh, made again from the map's clock (<see cref="At"/>); a picture that holds the clock holds the stretch.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class MapHexChase : MaskableGraphic
    {
        const float Round = 2.6f, Lit = .2f;   // seconds for one round, the part of the edge that is lit

        float radius, unit, seconds;
        Color32 light;

        /// <summary>A hexagon of <paramref name="radius"/> (to its corners) round (cx, cy) of <paramref name="parent"/>; <paramref name="unit"/> thickens its lines.</summary>
        public static MapHexChase Make(Transform parent, float cx, float cy, float radius, float unit, Color32 light)
        {
            var chase = GD.UI.Kit.Rect("Hex chase", parent, cx - radius, cy - radius, 2f * radius, 2f * radius).gameObject.AddComponent<MapHexChase>();
            chase.light = light;
            chase.Fit(cx, cy, radius, unit);
            chase.raycastTarget = false;
            return chase;
        }

        /// <summary>Another size and place: the words inside it moved.</summary>
        public void Fit(float cx, float cy, float radius, float unit)
        {
            this.radius = radius; this.unit = unit;
            rectTransform.sizeDelta = new Vector2(2f * radius, 2f * radius);
            rectTransform.anchoredPosition = new Vector2(cx - radius, radius - cy);
            SetVerticesDirty();
        }

        /// <summary>Where the lit stretch is at <paramref name="time"/> on the map's clock.</summary>
        public void At(float time)
        {
            if (time == seconds) return;
            seconds = time;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var mid = rectTransform.rect.center;
            for (var i = 0; i < 6; i++) Line(vh, mid + Corner(i), mid + Corner(i + 1), 1.2f * unit, Fade(.42f), Fade(.42f));
            var from = Mathf.Repeat(seconds / Round, 1f);
            var done = 0f;
            while (done < Lit - 1e-4f)
            {
                var at = from + done;
                var next = (Mathf.Floor(at * 6f + 1e-3f) + 1f) / 6f;   // the next corner
                var step = Mathf.Min(next - at, Lit - done);
                Vector2 a = mid + Along(at), b = mid + Along(at + step);
                float tail = .35f + .65f * done / Lit, head = .35f + .65f * (done + step) / Lit;   // brighter towards its head
                Line(vh, a, b, 6f * unit, Fade(.22f * tail), Fade(.22f * head));
                Line(vh, a, b, 2.4f * unit, Fade(tail), Fade(head));
                done += step;
            }
            for (var i = 0; i < 6; i++)
            {
                var flare = Mathf.Max(0f, Mathf.Cos((i / 6f - seconds / Round) * 2f * Mathf.PI));
                flare *= flare * flare;
                if (flare > .02f) Spot(vh, mid + Corner(i), (3.5f + 2.5f * flare) * unit, Fade(.3f * flare));
                Spot(vh, mid + Corner(i), (1.6f + 1.1f * flare) * unit, Fade(.35f + .65f * flare));
            }
        }

        Color32 Fade(float alpha) => new Color32(light.r, light.g, light.b, (byte)(Mathf.Clamp01(alpha) * 255f));

        /// <summary>A corner from the hexagon's middle (y up): 0 is the top, then clockwise.</summary>
        Vector2 Corner(int i)
        {
            var a = i * Mathf.PI / 3f;
            return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
        }

        /// <summary>A point of the edge, 0 to 1 round it from the top corner.</summary>
        Vector2 Along(float part)
        {
            var side = Mathf.Repeat(part, 1f) * 6f;
            var i = (int)side;
            return Vector2.Lerp(Corner(i), Corner(i + 1), side - i);
        }

        static void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 ca, Color32 cb)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            var side = new Vector2(-d.y, d.x).normalized * (width / 2f);
            var n = vh.currentVertCount;
            vh.AddVert(a - side, ca, Vector2.zero);
            vh.AddVert(a + side, ca, Vector2.zero);
            vh.AddVert(b + side, cb, Vector2.zero);
            vh.AddVert(b - side, cb, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }

        static void Spot(VertexHelper vh, Vector2 at, float r, Color32 colour)
        {
            var n = vh.currentVertCount;
            vh.AddVert(at, colour, Vector2.zero);
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                vh.AddVert(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, colour, Vector2.zero);
            }
            for (var i = 0; i < 8; i++) vh.AddTriangle(n, n + 1 + i, n + 1 + (i + 1) % 8);
        }
    }
}
