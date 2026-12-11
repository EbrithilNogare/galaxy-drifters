using System.Collections.Generic;
using UnityEngine;

namespace GD.UI
{
    /// <summary>The 9-sliced sprites of the plates and cards, made once from <see cref="Shapes"/> and kept: Point filter, one texel = one art pixel.
    /// Sprites are 100 pixels per unit, the canvas's reference, so a border of n texels stays n art pixels.
    /// A plate is sliced across only (its height is its own, the pointed ends are fixed), a card on all four sides.</summary>
    public static class Frames
    {
        static readonly Dictionary<(int, FrameStyle), Sprite> Plates = new(), Cards = new();

        /// <summary>The fixed left and right border of a plate h high: the pointed end and its two lines.</summary>
        public static int PlateBorder(int h) => Shapes.Tip(0, h) + 2;

        /// <summary>Narrowest a plate h high can be without squeezing its ends.</summary>
        public static int PlateMinWidth(int h) => 2 * PlateBorder(h);

        /// <summary>Card borders (left = right, top, bottom): the corner and its slanted lines, the corner, the corner and the dark row under the edge.</summary>
        public static int CardSide(int corner) => corner + 1;

        public static int CardMinHeight(int corner) => 2 * corner + 2;

        public static Sprite Plate(int h, FrameStyle style)
        {
            if (Plates.TryGetValue((h, style), out var cached) && cached) return cached;
            var b = PlateBorder(h);
            var w = 2 * b + 1;
            return Plates[(h, style)] = Make(Shapes.Hexagon(w, h, style), w, h, new Vector4(b, 0, b, 0));
        }

        public static Sprite Card(int corner, FrameStyle style)
        {
            if (Cards.TryGetValue((corner, style), out var cached) && cached) return cached;
            var side = CardSide(corner);
            int w = 2 * side + 1, h = CardMinHeight(corner);
            return Cards[(corner, style)] = Make(Shapes.Card(w, h, corner, style), w, h, new Vector4(side, corner + 1, side, corner));
        }

        /// <summary>Pixels (row 0 on top) → a sprite with Point filter. Border = left, bottom, right, top.</summary>
        public static Sprite Make(Color32[] top, int w, int h, Vector4 border)
        {
            var bottom = new Color32[top.Length];
            for (var y = 0; y < h; y++) System.Array.Copy(top, y * w, bottom, (h - 1 - y) * w, w);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(bottom);
            tex.Apply(false, false);   // readable: the tests look at the texels
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave; // runtime-made: a scene change must not unload what no scene uses
            return sprite;
        }
    }
}
