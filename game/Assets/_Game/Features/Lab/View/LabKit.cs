using System.Collections.Generic;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Lab.View
{
    /// <summary>The small parts of the Lab screen's plates and card, all from the kit's sprites and colours (docs/design-system.md; the shapes of the user's pick "Plates on pins", proposals round 5): lines, elbows, pins,
    /// the design system's bar in any colour (live: its fill follows a share) and words cut or wrapped to a width.</summary>
    static class LabKit
    {
        /// <summary>A plain rect in one colour (lines, pins).</summary>
        public static Image Fill(Transform p, float x, float y, float w, float h, Color32 c)
        {
            var img = Kit.Rect("Line", p, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }

        public static void HLine(Transform p, float x0, float x1, float y, Color32 c) => Fill(p, Mathf.Min(x0, x1), y, Mathf.Abs(x1 - x0) + 1, 1, c);
        public static void VLine(Transform p, float x, float y0, float y1, Color32 c) => Fill(p, x, Mathf.Min(y0, y1), 1, Mathf.Abs(y1 - y0) + 1, c);

        /// <summary>A line from a to b with one corner: across first, then down (or down first).</summary>
        public static void Elbow(Transform p, Vector2 a, Vector2 b, Color32 c, bool acrossFirst)
        {
            if (acrossFirst) { HLine(p, a.x, b.x, a.y, c); VLine(p, b.x, a.y, b.y, c); }
            else { VLine(p, a.x, a.y, b.y, c); HLine(p, a.x, b.x, b.y, c); }
        }

        /// <summary>A small round dot (a pin's head).</summary>
        public static void Dot(Transform p, float cx, float cy, float d, Color32 c)
        {
            var img = Kit.Rect("Dot", p, cx - d / 2f, cy - d / 2f, d, d).gameObject.AddComponent<Image>();
            img.sprite = Frames.Disc(); img.color = c; img.raycastTarget = false;
        }

        /// <summary>A pin from (x, y0) down to the machine at y1, its head a dot.</summary>
        public static void Pin(Transform p, float x, float y0, float y1, Color32 c, float dot)
        {
            VLine(p, x, y0, y1, Palette.A(c, .7f));
            Dot(p, x + .5f, y1, dot, c);
        }

        /// <summary>A text cut with a full stop until it is at most <paramref name="width"/> units wide at text size <paramref name="size"/>.</summary>
        public static string Short(string text, float width, float size)
        {
            while (text.Length > 3 && UiFont.WidthUnits(text, size) > width) text = text.Substring(0, text.Length - 2) + ".";
            return text;
        }

        /// <summary>The words of a text in lines no wider than <paramref name="width"/> units at text size <paramref name="size"/> (a word wider than that has a line of its own).</summary>
        public static List<string> Wrap(string text, float width, float size)
        {
            var lines = new List<string>();
            var line = "";
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                var next = line.Length == 0 ? word : line + " " + word;
                if (line.Length > 0 && UiFont.WidthUnits(next, size) > width) { lines.Add(line); next = word; }
                line = next;
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }

    /// <summary>The design system's bar in a colour: a dark track with a thin edge in the colour, the fill in it with a soft light; words may sit on it (a job: its name left, its time right). <see cref="Set"/> moves the fill
    /// only when it moved by a unit.</summary>
    sealed class LabBar
    {
        readonly RectTransform fill, glow;
        readonly float w, h;
        public readonly UiText Left, Right;
        int shown = -1;

        public LabBar(Transform p, float x, float y, float w, float h, Color32 c, float size = 0, string left = null)
        {
            this.w = w; this.h = h;
            Kit.Card(p, x, y, w, h, 2, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f))).raycastTarget = false;
            var g = Kit.Glow(p, x, y, h, h, 2, Palette.A(c, .3f), 3); g.raycastTarget = false; glow = g.rectTransform;
            var f = Kit.Card(p, x, y, h, h, 2, new FrameStyle(c, Palette.A(c, .85f))); f.raycastTarget = false; fill = f.rectTransform;
            if (size <= 0) return;
            var ty = y + (h - UiFont.Cap * size) / 2f;
            Left = Kit.Text(p, left ?? "", x + 5 * size, ty, Palette.Text, size, 0, TextLook.Rim);
            Right = Kit.Text(p, "", x + w - 5 * size, ty, Palette.Text, size, 1, TextLook.Rim);
        }

        public void Set(float share)
        {
            var units = Mathf.RoundToInt(w * Mathf.Clamp01(share));
            if (units == shown) return;
            shown = units;
            var on = units > 0;
            fill.gameObject.SetActive(on); glow.gameObject.SetActive(on);
            if (!on) return;
            var fw = Mathf.Max(h, units);
            fill.sizeDelta = new Vector2(fw, fill.sizeDelta.y);
            glow.sizeDelta = new Vector2(fw + 6, glow.sizeDelta.y);   // the glow reaches 3 units round the fill
        }
    }
}
