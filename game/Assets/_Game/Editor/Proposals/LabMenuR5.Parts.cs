using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Proposals
{
    /// <summary>Small drawing parts the round-5 proposal pictures share (the system label designs, SysLabelR5), all from the kit's sprites and colours: text, panels, lines, elbows, dots and bars. Left over from the Lab menu
    /// designs, whose pick ("Plates on pins") is now the game's Lab screen (Features/Lab/View, LabKit there).</summary>
    public static partial class LabMenuR5
    {
        static readonly FrameStyle Glass = FrameStyle.Screen;   // solid: what is behind never shows through words

        internal static UiText T(Transform p, string text, float x, float y, Color32? c = null, float size = 1, float align = 0, TextLook look = TextLook.Plain) => Kit.Text(p, text, x, y, c ?? Palette.Text, size, align, look);

        /// <summary>A glass panel (6-unit corners) or card (4).</summary>
        internal static Image Panel(Transform p, float x, float y, float w, float h, FrameStyle? style = null, int corner = 6) => Kit.Card(p, x, y, w, h, corner, style ?? Glass);

        /// <summary>A plain rect in one colour (lines, ticks, fills).</summary>
        internal static Image Fill(Transform p, float x, float y, float w, float h, Color32 c)
        {
            var img = Kit.Rect("Fill", p, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        internal static Image HLine(Transform p, float x0, float x1, float y, Color32 c, float t = 1) => Fill(p, Mathf.Min(x0, x1), y, Mathf.Abs(x1 - x0) + t, t, c);
        internal static Image VLine(Transform p, float x, float y0, float y1, Color32 c, float t = 1) => Fill(p, x, Mathf.Min(y0, y1), t, Mathf.Abs(y1 - y0) + t, c);

        /// <summary>A line from a to b with one corner: across first, then down (or down first).</summary>
        internal static void Elbow(Transform p, Vector2 a, Vector2 b, Color32 c, bool acrossFirst = true, float t = 1)
        {
            if (acrossFirst) { HLine(p, a.x, b.x, a.y, c, t); VLine(p, b.x, a.y, b.y, c, t); }
            else { VLine(p, a.x, a.y, b.y, c, t); HLine(p, a.x, b.x, b.y, c, t); }
        }

        /// <summary>A small round dot (a pin's head, a node).</summary>
        internal static Image Dot(Transform p, float cx, float cy, float d, Color32 c)
        {
            var img = Kit.Rect("Dot", p, cx - d / 2f, cy - d / 2f, d, d).gameObject.AddComponent<Image>();
            img.sprite = Frames.Disc(); img.color = c; img.raycastTarget = false;
            return img;
        }

        /// <summary>The design system's bar in any colour: a dark track with a thin edge, the fill with a soft light.</summary>
        internal static void Bar(Transform p, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Card(p, x, y, w, h, 2, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var fw = Mathf.Max(h, Mathf.Round(w * Mathf.Clamp01(share)));
            Kit.Glow(p, x, y, fw, h, 2, Palette.A(c, .3f), 3);
            Kit.Card(p, x, y, fw, h, 2, new FrameStyle(c, Palette.A(c, .85f)));
        }

        internal static Image Img(Transform p, Sprite sp, float x, float y, float w, float h, Color32 c, Image.Type type = Image.Type.Simple)
        {
            var img = Kit.Rect("Img", p, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sp; img.color = c; img.type = type; img.raycastTarget = false;
            return img;
        }
    }
}
