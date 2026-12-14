using GD.Features.Map.View;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Proposals round 4 (pictures only): many stars and thin lines in a rect, in GUI units from its top-left corner. Built from the game's own GUI parts (an editor assembly cannot add its own
    /// components to a GUI): solid stars are one <see cref="MapDots"/> mesh, lines one <see cref="MapLines"/>, soft discs and plus-shaped glints images of the kit's soft light.</summary>
    public sealed class R4Stars
    {
        public enum Look { Solid, Soft, Glint }
        readonly RectTransform soft;
        readonly MapLines lines;
        MapDots dots;
        int total;

        public RectTransform Rect { get; }
        public bool raycastTarget { set { } }
        public Transform transform => Rect;
        public int Count => total;

        R4Stars(RectTransform rect)
        {
            Rect = rect;
            float w = rect.sizeDelta.x, h = rect.sizeDelta.y;
            soft = Kit.Rect("Soft", rect, 0, 0, w, h);
            lines = Kit.Rect("Lines", rect, 0, 0, w, h).gameObject.AddComponent<MapLines>(); lines.raycastTarget = false;
            dots = Kit.Rect("Dots", rect, 0, 0, w, h).gameObject.AddComponent<MapDots>(); dots.raycastTarget = false;
        }

        public static R4Stars Make(Transform parent, string name, float x, float y, float w, float h) => new R4Stars(Kit.Rect(name, parent, x, y, w, h));

        public void Add(Vector2 at, float size, Color32 c, Look look = Look.Solid)
        {
            if (look == Look.Solid)
            {
                if (dots.Count >= 7000) { dots = Kit.Rect("Dots", Rect, 0, 0, Rect.sizeDelta.x, Rect.sizeDelta.y).gameObject.AddComponent<MapDots>(); dots.raycastTarget = false; }   // a mesh holds 65 000 vertices, a dot 9
                dots.Add(at.x, at.y, size, c); total++; return;
            }
            Image(at, size, size, c);
            if (look == Look.Glint)
            {
                Image(at, size, size * .09f, c);
                Image(at, size * .09f, size, c);
            }
        }

        void Image(Vector2 at, float w, float h, Color32 c)
        {
            var img = Kit.Rect("Light", soft, at.x - w / 2f, at.y - h / 2f, w, h).gameObject.AddComponent<Image>();
            img.sprite = Frames.Soft(); img.color = c; img.raycastTarget = false;
        }

        public void Line(Vector2 a, Vector2 b, float w, Color32 c) => lines.Add(a, b, w, c);
    }
}
