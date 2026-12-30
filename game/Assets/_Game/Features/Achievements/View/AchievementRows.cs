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
                Name = big ? 1.2f : 1f; Line = 1f; Number = big ? 1.2f : 1f;
                Percent = big ? 1.3f : 1.2f; Count = 1f; Kind = big ? 1.1f : 1f;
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
            Kit.Track(parent, x, y, w, h, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var fw = Mathf.Max(h, Mathf.Round(w * share));
            Kit.Glow(parent, x, y, fw, h, 2, Palette.A(c, .35f), 3);
            Kit.Track(parent, x, y, fw, h, new FrameStyle(c, Palette.A(c, .85f)));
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

        /// <summary>The row over a kind's list: what earning all of it gives, a paint with its two colours, and how many are left (once earned it stays earned, also when the list grows).</summary>
        public static void Whole(Transform parent, ViewContext view, AchievementKind kind, int done, int of, bool full, int w, int h, bool big)
        {
            var s = new Sizes(big);
            var id = AchievementsFeature.All(kind.Id);
            var color = Palette.Hex(kind.Color);
            var row = Kit.Card(parent, 0, 0, w, h, 5, FrameStyle.Tint(full ? Palette.Gold : color, .6f, .12f)).transform;
            row.name = "Whole " + kind.Id;
            float chip = h - 12f, left = 10f;
            if (view.Hud.DeedPaint?.Invoke(id) is { } paint)
            {
                Img(row, null, left - 1f, 5f, 2 * chip + 2f, chip + 2f, Palette.A(Palette.White, .55f)).name = "Rim";   // a dark paint on a dark row
                Img(row, null, left, 6f, chip, chip, paint.Color).name = "Chip";
                Img(row, null, left + chip, 6f, chip, chip, paint.Accent).name = "Chip";
                left += 2 * chip + 10f;
            }
            var said = full ? "Earned" : done + "/" + of;
            float right = w - 12, room = right - UiFont.Width("Earned", s.Number) - 12 - left;
            var gives = view.Hud.DeedGives?.Invoke(id);
            var words = "All of " + kind.Name + (gives == null ? "" : ": " + gives);
            var size = Mathf.Min(s.Name, room / Mathf.Max(1f, UiFont.Width(words, 1)));
            Kit.Text(row, words, left, (h - UiFont.Cap * size) / 2f, full ? Palette.GoldText : Palette.White, size);
            Kit.Text(row, said, right, (h - 7 * s.Number) / 2f, full ? Palette.Gold : Palette.Text, s.Number, 1);
        }

        /// <summary>One wide row <paramref name="w"/> × <paramref name="h"/> at y: the medal, the name and its line, and on the right the progress (a bar and "340/1 000") or "Earned".</summary>
        public static void Row(Transform parent, ViewContext view, Achievement a, Color32 kind, int have, bool earned, int y, int w, int h, bool big)
        {
            var s = new Sizes(big);
            var share = Mathf.Clamp01(have / (float)a.Goal);
            var card = Kit.Card(parent, 0, y, w, h, 5, earned ? FrameStyle.Tint(Palette.Gold, .6f, .12f) : FrameStyle.Glass);
            card.name = "Row " + a.Id;
            var row = card.transform;
            int mh = h - 4;
            var tint = Tint(view, a, kind);
            Medal(row, a, tint, share, earned, mh * .433f + 9, h / 2f, mh);
            float left = mh * .866f + 17, right = w - 12, barX = Mathf.Round(w * .57f);
            // the name and its line stand one over the other, together in the row's middle
            float nameSize = Mathf.Min(s.Name, (barX - left - 12) / Mathf.Max(1f, UiFont.Width(a.Name, 1)));
            float total = 7 * nameSize + 4 + 7 * s.Line, top = (h - total) / 2f;
            Kit.Text(row, a.Name, left, top, earned ? Palette.GoldText : Palette.Ink, nameSize);
            var line = view.Hud.DeedGives?.Invoke(a.Id) is { } gives ? a.Text + ": " + gives : a.Text;
            Kit.Text(row, line, left, top + 7 * nameSize + 4, Palette.Dim, Mathf.Min(s.Line, (barX - left - 12) / Mathf.Max(1f, UiFont.Width(line, 1))));
            float cap = 7 * s.Number;
            if (earned) { Kit.Text(row, "Earned", right, (h - cap) / 2f, Palette.Gold, s.Number, 1); return; }
            var said = UiWords.Spaced(have) + "/" + UiWords.Spaced(a.Goal);
            int numW = UiFont.WidthUnits("000 000/1 000 000", s.Number);   // one column for every row, so the bars end in one line
            float bw = right - numW - 12 - barX, bh = big ? 8 : 6;
            Bar(row, barX, (h - bh) / 2f, bw, bh, share, kind);
            Kit.Text(row, said, right, (h - cap) / 2f, Palette.Text, s.Number, 1);
        }
    }
}
