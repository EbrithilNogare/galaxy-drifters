using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>The parts the Achievements screen draws from the design system's kit (docs/design-system.md): a wide row for one achievement, the hexagon medal at its left and a bar in any colour.</summary>
    static class AchievementRows
    {
        /// <summary>The text sizes of a row on a desktop and on a phone (the GUI is drawn larger on a phone: <see cref="Pixel.IsBig"/>).</summary>
        public readonly struct Sizes
        {
            public readonly float Name, Line, Number, Percent, Count, Kind;
            public Sizes(bool big)
            {
                Name = big ? 1.3f : 1.6f; Line = big ? 1f : 1f; Number = big ? 1.2f : 1.4f;
                Percent = big ? 1.5f : 2.2f; Count = 1f; Kind = big ? 1f : 1.2f;
            }
        }

        public static Image Img(Transform parent, Sprite sprite, float x, float y, float w, float h, Color32 color, Image.Type type = Image.Type.Simple)
        {
            var img = Kit.Rect("Img", parent, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.type = type; img.raycastTarget = false;
            return img;
        }

        /// <summary>A bar in a colour: a dark track with a thin edge, the fill with a soft light (the design system's bar, in any colour).</summary>
        public static void Bar(Transform parent, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Card(parent, x, y, w, h, 2, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var fw = Mathf.Max(h, Mathf.Round(w * share));
            Kit.Glow(parent, x, y, fw, h, 2, Palette.A(c, .35f), 3);
            Kit.Card(parent, x, y, fw, h, 2, new FrameStyle(c, Palette.A(c, .85f)));
        }

        /// <summary>The colour of an achievement's picture: the resource's own for a rock or mineral, else the kind's.</summary>
        public static Color32 Tint(ViewContext view, Achievement a, Color32 kind)
        {
            if (a.PicKind != "resource") return kind;
            var res = Resource.Find(view.Data, a.Pic);
            return res == null ? kind : Palette.Hex(res.Color);
        }

        static string Icon(Achievement a) => a.PicKind == "resource" ? "Ore" : a.PicKind == "ship" ? "Garage" : "Fit";

        /// <summary>A hexagon standing on a point, h high, centred on (cx, cy): the glass, how far along the achievement is as light along its edge from the top point, its picture; gold once earned.</summary>
        public static void Medal(Transform parent, Achievement a, Color32 tint, float share, bool earned, float cx, float cy, int h)
        {
            var w = Frames.HexWidth(h);
            if (earned)
            {
                var glow = Img(parent, Frames.HexGlow(h, 6, Palette.A(Palette.Gold, .5f)), cx - w / 2f - 6, cy - h / 2f - 6, w + 12, h + 12, Color.white);
                glow.name = "Glow";
                Img(parent, Frames.Hex(h, new FrameStyle(Palette.Gold, Palette.Hex("#3a2a08f0"), Palette.GoldText)), cx - w / 2f, cy - h / 2f, w, h, Color.white);
            }
            else
            {
                Img(parent, Frames.Hex(h, new FrameStyle(Palette.A(Palette.Holo, .3f), Palette.Hex("#06161ee8"))), cx - w / 2f, cy - h / 2f, w, h, Color.white);
                var ring = Img(parent, Frames.HexRing(h, 1.5f), cx - w / 2f, cy - h / 2f, w, h, tint, Image.Type.Filled);
                ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true; ring.fillAmount = Mathf.Max(.02f, share);
            }
            var icon = Kit.Icon(parent, Icon(a), cx, cy, h / 40f);
            icon.color = earned ? Palette.GoldText : Palette.A(tint, share > 0 ? .9f : .4f);
        }

        /// <summary>One wide row <paramref name="w"/> × <paramref name="h"/> at y: the medal, the name and its line, and on the right the progress (a bar and "340/1 000") or "Earned".</summary>
        public static void Row(Transform parent, ViewContext view, Achievement a, Color32 kind, int have, bool earned, int y, int w, int h, bool big)
        {
            var s = new Sizes(big);
            var share = Mathf.Clamp01(have / (float)a.Goal);
            var card = Kit.Card(parent, 0, y, w, h, 6, earned ? FrameStyle.Tint(Palette.Gold, .6f, .12f) : FrameStyle.Glass);
            card.name = "Row " + a.Id;
            var row = card.transform;
            int mh = h - (big ? 10 : 8);
            var tint = Tint(view, a, kind);
            Medal(row, a, tint, share, earned, mh * .433f + 12, h / 2f, mh);
            float left = mh * .866f + 26, right = w - 14, barX = Mathf.Round(w * .5f);
            // the name and its line stand one over the other, together in the row's middle
            float nameSize = Mathf.Min(s.Name, (barX - left - 12) / Mathf.Max(1f, UiFont.Width(a.Name, 1)));
            float total = 7 * nameSize + 6 + 7 * s.Line, top = (h - total) / 2f;
            Kit.Text(row, a.Name, left, top, earned ? Palette.GoldText : Palette.Ink, nameSize);
            Kit.Text(row, a.Text, left, top + 7 * nameSize + 6, Palette.Dim, Mathf.Min(s.Line, (barX - left - 12) / Mathf.Max(1f, UiFont.Width(a.Text, 1))));
            float cap = 7 * s.Number;
            if (earned) { Kit.Text(row, "Earned", right, (h - cap) / 2f, Palette.Gold, s.Number, 1); return; }
            var said = Spaced(have) + "/" + Spaced(a.Goal);
            int numW = UiFont.WidthUnits("000 000/1 000 000", s.Number);   // one column for every row, so the bars end in one line
            float bw = right - numW - 14 - barX, bh = big ? 12 : 10;
            Bar(row, barX, (h - bh) / 2f, bw, bh, share, kind);
            Kit.Text(row, said, right, (h - cap) / 2f, Palette.Text, s.Number, 1);
        }

        /// <summary>A number with a thin space between thousands (1 000 000).</summary>
        public static string Spaced(long n)
        {
            var s = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (var i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, " ");
            return s;
        }
    }
}
