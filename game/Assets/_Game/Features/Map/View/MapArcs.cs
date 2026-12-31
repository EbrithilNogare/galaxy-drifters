using System.Collections.Generic;
using GD.Core.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>Pieces of a ring, filled, clear at the inner edge and lit toward the outer one, in GUI units from the top-left corner of its rect.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapSectors : MaskableGraphic
    {
        readonly List<(Vector2 middle, float inner, float outer, float from, float to)> pieces = new List<(Vector2, float, float, float, float)>();

        /// <summary>A piece round <paramref name="middle"/> from <paramref name="inner"/> to <paramref name="outer"/> units out, between two directions in degrees from east toward north.</summary>
        public void Add(Vector2 middle, float inner, float outer, float from, float to)
        {
            pieces.Add((middle, inner, outer, from, to));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            const int steps = 24;
            Color32 lit = color, clear = new Color(color.r, color.g, color.b, 0f);
            foreach (var (middle, inner, outer, from, to) in pieces)
            {
                var first = vh.currentVertCount;
                for (var i = 0; i <= steps; i++)
                {
                    var a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad;
                    var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var at = new Vector2(r.xMin + middle.x, r.yMax - middle.y);
                    vh.AddVert(at + way * inner, clear, Vector2.zero);
                    vh.AddVert(at + way * outer, lit, Vector2.zero);
                }
                for (var i = 0; i < steps; i++)
                {
                    var v = first + i * 2;
                    vh.AddTriangle(v, v + 1, v + 3); vh.AddTriangle(v + 3, v + 2, v);
                }
            }
        }
    }

    /// <summary>The System level's jump ring (Core's <see cref="ArcSketch"/>: the feature that jumps tells it): a faint dashed circle where the ring begins and, for each neighbour, an arc lit toward the rim with a
    /// chevron that points out. The neighbour's name stands beside it, outside the circle, like a road sign (inside the arc where the stage has no room); names never step aside for the course.</summary>
    public sealed partial class MapScreen
    {
        ArcSketch[] arcs;
        readonly List<(string words, Rect at)> arcNames = new List<(string, Rect)>();

        /// <summary>The jump arcs drawn on the chart now.</summary>
        public int ArcsShown => arcs?.Length ?? 0;

        Vector2 Out(float degrees, float units) => new Vector2(mapX + units * Mathf.Cos(degrees * Mathf.Deg2Rad), mapY - units * Mathf.Sin(degrees * Mathf.Deg2Rad));

        /// <summary>The arcs' light, under every line and mark.</summary>
        void ArcLight()
        {
            arcNames.Clear();
            var sim = view.Driver.Sim;
            arcs = sim == null ? null : view.Hud.JumpArcs?.Invoke(sim);
            if (ArcsShown == 0) return;
            var light = Kit.Rect("Jump arcs", layer, 0, 0, W - 2, H - 2).gameObject.AddComponent<MapSectors>();
            light.raycastTarget = false; light.color = Palette.A(Palette.Holo, .14f);
            foreach (var a in arcs) light.Add(new Vector2(mapX, mapY), mapR * a.From, mapR, a.Degrees - a.Width / 2f, a.Degrees + a.Width / 2f);
        }

        /// <summary>The ring's inner edge, and each arc's stretch of rim, its two ends and its chevron.</summary>
        void ArcLines(MapLines lines)
        {
            if (ArcsShown == 0) return;
            RingLine(lines, mapR * arcs[0].From, 1f, Palette.A(Palette.Holo, .2f), 3f * ts);
            foreach (var a in arcs)
            {
                const int steps = 24;
                for (var i = 0; i < steps; i++)
                    lines.Add(Out(a.Degrees + a.Width * (i / (float)steps - .5f), mapR), Out(a.Degrees + a.Width * ((i + 1f) / steps - .5f), mapR), 2.2f * ts, Palette.Holo);
                for (var side = -.5f; side <= .5f; side += 1f)
                    lines.Add(Out(a.Degrees + a.Width * side, mapR * a.From), Out(a.Degrees + a.Width * side, mapR), 1f, Palette.A(Palette.Holo, .3f));
                Vector2 tip = Out(a.Degrees, mapR - 4 * ts), back = Out(a.Degrees, mapR - 10 * ts), wing = Out(a.Degrees + 90f, 6 * ts) - new Vector2(mapX, mapY);
                lines.Add(back + wing, tip, 1.5f * ts, Palette.Holo);
                lines.Add(tip, back - wing, 1.5f * ts, Palette.Holo);
            }
        }

        /// <summary>Finds each name its place: beside its arc, else inside it, off the names and marks already there.</summary>
        void PlaceArcNames()
        {
            if (ArcsShown == 0) return;
            foreach (var a in arcs)
            {
                var words = "TO " + a.Name.ToUpperInvariant();
                float w = UiFont.Width(words, LabelSize), h = UiFont.Cap * LabelSize;
                var placed = Beside(a, w, h) ?? Within(a, w, h);
                labels.Add(placed);
                arcNames.Add((words, placed));
            }
        }

        bool Free(Rect r) => !labels.Exists(t => t.Overlaps(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6)));

        /// <summary>Outside the rim, by the middle of the arc or as near to it as there is room: on the arc's side of the circle, over or under it for an arc that looks north or south. Null when that runs off the stage, under the level keys or under the system's name.</summary>
        Rect? Beside(ArcSketch a, float w, float h)
        {
            foreach (var turn in Turns) if (Beside(a.Degrees + a.Width * turn, w, h) is { } r) return r;
            return null;
        }

        /// <summary>Where along its arc a name looks for a place, in shares of the arc's width: its middle first, then to both ends.</summary>
        static readonly float[] Turns = { 0f, .15f, -.15f, .3f, -.3f, .45f, -.45f };

        Rect? Beside(float degrees, float w, float h)
        {
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            var at = Out(degrees, mapR + 6 * ts);
            var r = Mathf.Abs(cos) >= .25f ? new Rect(cos > 0f ? at.x : at.x - w, at.y - h / 2f, w, h)
                : new Rect(mapX + 10 * ts, sin > 0f ? mapY - mapR - h - 3 * ts : mapY + mapR + 3 * ts, w, h);   // beside the north mark
            float key = big ? tapMin : 40;
            var keys = new Rect(W - key - 20, 0, key + 20, 2 * key + 30);
            var onStage = r.xMin >= 8 && r.xMax <= W - 10 && r.yMin >= 2 && r.yMax <= H - 4;
            return onStage && !r.Overlaps(keys) && !r.Overlaps(Corner) && Free(r) ? r : (Rect?)null;
        }

        /// <summary>Inside the rim, in the arc: the first free spot from its middle outward in, else the outermost one (a name always shows: it is what the arc is for).</summary>
        Rect Within(ArcSketch a, float w, float h)
        {
            Rect? first = null;
            foreach (var turn in Turns)
                for (var units = mapR - 11 * ts; units > mapR * a.From * .85f; units -= 3f)
                {
                    var at = Out(a.Degrees + a.Width * turn, units);
                    var r = new Rect(at.x - w / 2f, at.y - h / 2f, w, h);
                    if (!InRim(r, mapR - 9 * ts)) continue;
                    if (Free(r)) return r;
                    first ??= r;
                }
            var middle = Out(a.Degrees, mapR * a.From);
            return first ?? new Rect(middle.x - w / 2f, middle.y - h / 2f, w, h);
        }

        bool InRim(Rect r, float units)
        {
            var dx = Mathf.Max(Mathf.Abs(r.xMin - mapX), Mathf.Abs(r.xMax - mapX));
            var dy = Mathf.Max(Mathf.Abs(r.yMin - mapY), Mathf.Abs(r.yMax - mapY));
            return dx * dx + dy * dy <= units * units;
        }

        void ArcNames()
        {
            foreach (var (words, at) in arcNames) Say(layer, words, at.x, at.y, Palette.Holo, LabelSize).name = "Arc";
        }
    }
}
