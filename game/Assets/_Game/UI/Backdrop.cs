using UnityEngine;
using UnityEngine.UI;

namespace GD.UI
{
    /// <summary>The wall behind a menu screen's content: one <see cref="MenuPattern"/>, tiled from the top left corner (a panel that grows downward does not move it), a shade of the panel itself: seen only when
    /// looked for. A screen that names none has the default.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Backdrop : MaskableGraphic
    {
        /// <summary>How much lighter than the panel a line is.</summary>
        const float Strength = .028f;

        const string Name = "Backdrop";

        MenuPattern pattern;

        public MenuPattern Pattern => pattern;

        public override Texture mainTexture => Frames.Menu(pattern).texture;

        /// <summary>Puts a wall on a panel of the colour <paramref name="fill"/>.</summary>
        public static Backdrop Make(Transform panel, float x, float y, float w, float h, Color32 fill)
        {
            var wall = Kit.Rect(Name, panel, x, y, w, h).gameObject.AddComponent<Backdrop>();
            wall.color = Color.Lerp(new Color32(fill.r, fill.g, fill.b, 255), Color.white, Strength);
            wall.raycastTarget = false;
            return wall;
        }

        /// <summary>A screen names its pattern: <paramref name="inside"/> is anything in the screen's panel. Nothing happens where there is no wall.</summary>
        public static void Show(Transform inside, MenuPattern pattern)
        {
            for (var t = inside; t; t = t.parent)
            {
                var found = t.Find(Name);
                if (!found || !found.TryGetComponent<Backdrop>(out var wall)) continue;
                if (wall.pattern == pattern) return;
                wall.pattern = pattern;
                wall.SetAllDirty();
                return;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = GetPixelAdjustedRect();
            var texture = mainTexture;
            float u = r.width * Frames.TexelsPerUnit / texture.width, v = 1f - r.height * Frames.TexelsPerUnit / texture.height;
            mesh.AddVert(new Vector3(r.xMin, r.yMin), color, new Vector2(0, v));
            mesh.AddVert(new Vector3(r.xMin, r.yMax), color, new Vector2(0, 1));
            mesh.AddVert(new Vector3(r.xMax, r.yMax), color, new Vector2(u, 1));
            mesh.AddVert(new Vector3(r.xMax, r.yMin), color, new Vector2(u, v));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
