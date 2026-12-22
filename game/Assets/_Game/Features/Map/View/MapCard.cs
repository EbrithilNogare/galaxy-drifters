using GD.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GD.Features.Map.View
{
    /// <summary>The card of a galaxy (the Universe level), over the side of the stage away from it: its name, shape, how many systems, how hard its enemies are and a key that opens its map; a galaxy with no charts says so. A system of the Galaxy level has a plate instead (<see cref="SystemPlate"/>, MapPlate.cs).
    /// The card is as high as what is in it.</summary>
    public sealed partial class MapScreen
    {
        void Card()
        {
            if (st.Level == MapState.Galaxy && st.SystemPicked >= 0) SystemPlate(st.SystemPicked);
            else if (st.Level == MapState.Universe && st.GalaxyPicked >= 0) GalaxyCard(st.GalaxyPicked);
            else if (st.Level == MapState.Universe && !Low)   // the strip the galaxies leave free says what to do (a phone has none: the line under the title says it)
            {
                var card = Open(out var w);
                var y = Paragraph(card.transform, "Press a galaxy to read about it. Its map opens from its card.", 12, 12, w - 24, Palette.Dim) + 6;
                Seal(card, y, w, 0f);
            }
        }

        /// <summary>The corner square at the bottom right that the web page's fullscreen key covers: nothing of ours goes there.</summary>
        float Clear => big ? 72 : 44;

        float CardWidth => Mathf.Min(W * .36f, big ? 330 : 240);

        /// <summary>The card, its height not known yet: <see cref="Seal"/> sizes it once the words are in.</summary>
        Image Open(out float width)
        {
            width = CardWidth;
            var card = Kit.Card(chrome, 0, 0, width, 40, 6, FrameStyle.Glass);
            card.raycastTarget = true;
            return card;
        }

        /// <summary>Puts the card at the bottom of the side away from the galaxy it is about (<paramref name="starX"/>, 0 to 1 across the stage), as high as <paramref name="y"/> says, with its brackets.</summary>
        void Seal(Image card, float y, float width, float starX)
        {
            var height = y + 12;
            var side = (big ? tapMin : 40) + 40;
            float top = Mathf.Max(H - height - Clear, 0f), railBottom = 14 + 3 * ((big ? tapMin : 40) + 8);
            var onRight = starX < .5f;
            float right = top < railBottom + 4 ? W - width - side - 4 : W - width - Clear, left = 16;
            float x = onRight ? right : left;
            card.rectTransform.sizeDelta = new Vector2(width, height);
            card.rectTransform.anchoredPosition = new Vector2(x, -top);
            Kit.Brackets(card.transform, -2, -2, (int)width + 4, (int)height + 4, 8 * (big ? 2 : 1), Palette.A(Palette.Holo, .8f), big ? 2 : 1);
        }

        void Tag(Transform card, string text, float rightX, float y, Color32 colour)
        {
            var pill = Kit.Banner(card, text, rightX - (UiFont.WidthUnits(text, ts * .9f) + Mathf.RoundToInt(14 * ts * .9f)) / 2f, y - 2, colour, ts * .9f);
            pill.raycastTarget = false;
        }

        void GalaxyCard(int g)
        {
            var gal = plan.Galaxies[g];
            var card = Open(out var w);
            var t = card.transform;
            float x = 12, inner = w - 24, y = 12;
            Say(t, gal.Name.ToUpperInvariant(), x, y, Palette.Ink, ts * 1.5f);
            if (here >= 0 && g == plan.GalaxyIndex(plan.Systems[here].Galaxy)) Tag(t, "You are here", w - 12, y, Palette.Holo);
            y += UiFont.Cap * ts * 1.5f + 8;
            Say(t, tune.Shape(gal.Shape), x, y, Palette.Label);
            y += UiFont.Cap * ts + 8;
            if (gal.Charted)
            {
                Say(t, plan.SystemsOf(gal.Id).Length + " systems, charted", x, y, Palette.White);
                y += UiFont.Cap * ts + 6;
                Say(t, "Enemies: " + tune.Danger(gal.Enemies), x, y, Palette.White);
                y += UiFont.Cap * ts + 10;
            }
            else y = Paragraph(t, tune.UnchartedNote, x, y, inner, Palette.Dim) + 8;
            int bh = big ? tapMin : 26;
            Kit.Button(t, 12, (int)y, (int)w - 24, bh, "Open its map", () => { st.GalaxyShown = g; Show(MapState.Galaxy); }, ts);
            Seal(card, y + bh, w, 0f);
        }
    }
}
