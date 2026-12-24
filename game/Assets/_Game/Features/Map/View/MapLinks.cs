using System.Collections.Generic;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The straight lines of the Universe (the jump links, the way of an order), in GUI units from the top-left corner of its rect, one mesh. The canvas zooms them; its shader gives them their width and cuts the dashes on the screen,
    /// so both keep their size at every zoom and no mesh is made again.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapLinks : MaskableGraphic
    {
        readonly List<(Vector2 a, Vector2 b, float w, Color32 c, float dashes)> lines = new List<(Vector2, Vector2, float, Color32, float)>();

        /// <summary>The ends of every line (tests: no line runs from one galaxy to another).</summary>
        public IEnumerable<(Vector2 a, Vector2 b)> Ends { get { foreach (var l in lines) yield return (l.a, l.b); } }

        public static MapLinks Make(Transform parent, string name, float w, float h, Material look)
        {
            var links = Kit.Rect(name, parent, 0, 0, w, h).gameObject.AddComponent<MapLinks>();
            links.raycastTarget = false; links.material = look;
            return links;
        }

        /// <summary>A line, cut into dashes <paramref name="dash"/> long with <paramref name="gap"/> between them when there is a dash.</summary>
        public void Add(Vector2 a, Vector2 b, float width, Color32 colour, float dash = 0f, float gap = 0f)
        {
            // for the shader in one number: tenths of a unit from dash to dash, and after the point the part of it that is lit
            lines.Add((a, b, width, colour, dash <= 0f ? 0f : Mathf.Round((dash + gap) * 10f) + dash / (dash + gap)));
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            foreach (var (a, b, w, c, dashes) in lines)
            {
                Vector2 from = new Vector2(r.xMin + a.x, r.yMax - a.y), to = new Vector2(r.xMin + b.x, r.yMax - b.y), d = to - from;
                var length = d.magnitude;
                if (length < 1e-3f) continue;
                var side = new Vector2(-d.y, d.x) * (w / 2f / length);
                var i = vh.currentVertCount;
                vh.AddVert(from, c, new Vector4(side.x, side.y, 0f, dashes)); vh.AddVert(from, c, new Vector4(-side.x, -side.y, 0f, dashes));
                vh.AddVert(to, c, new Vector4(-side.x, -side.y, length, dashes)); vh.AddVert(to, c, new Vector4(side.x, side.y, length, dashes));
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i);
            }
        }
    }
}
