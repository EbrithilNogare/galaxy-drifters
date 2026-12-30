using GD.Core.View;
using GD.Features.Achievements.Sim;
using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Achievements.View
{
    /// <summary>The panel under the wall of tags: on the left the chosen achievement (its icon in a hexagon with the way to it as light along the edge, its name, what to do and what it gives, how far it is), on the right its
    /// whole kind: how many of it are earned and the paint for all of them, in its two colours.</summary>
    static class AchievementLine
    {
        public static int High(bool big) => big ? 66 : 46;

        /// <summary>What the panel says.</summary>
        public struct Said
        {
            public Achievement Of;
            public AchievementKind Kind;
            public int Have, KindDone, KindOf;
            public bool Earned, KindFull;
        }

        public static void Draw(Transform parent, ViewContext view, in Said now, float x, float y, float w, bool big)
        {
            float h = High(big), pad = big ? 12f : 8f, name = big ? 2f : 1.6f, small = big ? 1.4f : 1f;
            var kind = Palette.Hex(now.Kind.Color);
            var card = Kit.Card(parent, x, y, w, h, 5, now.Earned ? FrameStyle.Tint(Palette.Gold, .7f, .1f) : FrameStyle.Screen).transform;
            card.name = "Line " + now.Of.Id;
            var split = Mathf.Round(w * .66f);
            int hex = (int)(h - pad);
            var wide = Frames.HexWidth(hex);
            Medal(card, now, kind, pad + wide / 2f, h / 2f, hex);

            float left = pad + wide + pad, right = split - pad;
            var said = now.Earned ? "Earned" : UiWords.Spaced(Mathf.Min(now.Have, now.Of.Goal)) + " / " + UiWords.Spaced(now.Of.Goal);
            float number = big ? 1.8f : 1.4f, numberWide = UiFont.Width(said, number), top = (h - UiFont.Cap * (name + small) - (big ? 9f : 7f)) / 2f, under = top + UiFont.Cap * name + (big ? 9f : 7f);
            Text(card, now.Of.Name, left, top, right - numberWide - pad - left, now.Earned ? Palette.GoldText : Palette.White, name);
            Kit.Text(card, said, right, top + UiFont.Cap * (name - number) / 2f, now.Earned ? Palette.Gold : Palette.Text, number, 1f);
            var barWide = now.Earned ? 0f : Mathf.Max(numberWide, big ? 170f : 110f);
            var line = view.Hud.DeedGives?.Invoke(now.Of.Id) is { } gives ? now.Of.Text + ": " + gives : now.Of.Text;
            Text(card, line, left, under, right - barWide - (barWide > 0f ? pad : 0f) - left, Palette.Label, small);
            if (barWide > 0f) Bar(card, right - barWide, under, barWide, UiFont.Cap * small, now.Have / (float)now.Of.Goal, kind);

            Fill(card, "Rule", split, pad, 1f, h - 2f * pad, Palette.A(Palette.Holo, .3f));
            float from = split + pad, to = w - pad;
            var all = AchievementsFeature.All(now.Kind.Id);
            var count = now.KindFull ? "Earned" : now.KindDone + " / " + now.KindOf;
            Kit.Text(card, count, to, top + UiFont.Cap * (name - number) / 2f, now.KindFull ? Palette.Gold : Palette.Text, number, 1f);
            Text(card, "All of " + now.Kind.Name, from, top, to - from - UiFont.Width(count, number) - pad, kind, name);
            if (view.Hud.DeedPaint?.Invoke(all) is { } paint)
            {
                float chip = UiFont.Cap * small + 2f;
                Fill(card, "Rim", from - 1f, under - 2f, 2f * chip + 2f, chip + 2f, Palette.A(Palette.White, .55f));   // a dark paint on a dark panel
                Fill(card, "Chip", from, under - 1f, chip, chip, paint.Color);
                Fill(card, "Chip", from + chip, under - 1f, chip, chip, paint.Accent);
                from += 2f * chip + 6f;
            }
            if (view.Hud.DeedGives?.Invoke(all) is { } prize) Text(card, prize, from, under, to - from, Palette.Label, small);
        }

        static void Medal(Transform on, in Said now, Color32 kind, float cx, float cy, int h)
        {
            var w = Frames.HexWidth(h);
            Img(on, Frames.Hex(h, now.Earned ? new FrameStyle(Palette.Gold, Palette.Hex("#3a2a08f0"), Palette.GoldText) : new FrameStyle(Palette.A(Palette.Holo, .3f), Palette.Hex("#06161ee8"))), cx - w / 2f, cy - h / 2f, w, h, Color.white);
            if (!now.Earned)
            {
                var ring = Img(on, Frames.HexRing(h, 2f), cx - w / 2f, cy - h / 2f, w, h, kind);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
                ring.fillAmount = Mathf.Max(.02f, now.Have / (float)now.Of.Goal);
            }
            Kit.Icon(on, now.Of.Icon, cx, cy, h * .5f / Icons.Size).color = now.Earned ? Palette.GoldText : kind;
        }

        static Image Img(Transform on, Sprite sprite, float x, float y, float w, float h, Color32 colour)
        {
            var image = Kit.Rect("Img", on, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = colour; image.raycastTarget = false;
            return image;
        }

        static void Fill(Transform on, string name, float x, float y, float w, float h, Color32 colour) { var image = Img(on, null, x, y, w, h, colour); image.name = name; }

        static void Text(Transform on, string words, float x, float y, float room, Color32 colour, float size) => Kit.Text(on, words, x, y, colour, Mathf.Min(size, room / Mathf.Max(1f, UiFont.Width(words, 1f))));

        /// <summary>A bar in a colour: a dark track with a thin edge, the fill with a soft light (the design system's bar, in any colour).</summary>
        static void Bar(Transform on, float x, float y, float w, float h, float share, Color32 c)
        {
            Kit.Track(on, x, y, w, h, new FrameStyle(Palette.A(c, .45f), Palette.A(Palette.Glass, .9f)));
            if (share <= 0f) return;
            var full = Mathf.Clamp(Mathf.Round(w * share), h, w);
            Kit.Glow(on, x, y, full, h, 2, Palette.A(c, .35f), 3);
            Kit.Track(on, x, y, full, h, new FrameStyle(c, Palette.A(c, .85f)));
        }
    }
}
