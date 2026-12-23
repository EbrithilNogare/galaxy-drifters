using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Credits section of the Settings screen: the works by other people in the game and the whole licence of its font (<see cref="CreditsText"/>), one list that scrolls; text size 2 on a phone.</summary>
    static class CreditsPane
    {
        public const string Id = "Credits";

        public static void Build(RectTransform pane, bool big)
        {
            int z = big ? 2 : 1, w = (int)pane.sizeDelta.x, step = (UiFont.Cap + 4) * z, y = 0;
            // everything in one rect as high as the words: the screen measures one child, not every line
            var page = Kit.Rect("Credits", pane, 0, 0, w, 0);

            void Words(string text, Color32 colour, float size)
            {
                foreach (var line in UiWords.Wrap(text, w - 8, size))
                {
                    Kit.Text(page, line, 4, y, colour, size);
                    y += step;
                }
            }

            y = 2 * z;
            Words("Work by other people in the game", Palette.Dim, z);
            y += 3 * z;
            foreach (var work in CreditsText.Works(CreditsText.Load(CreditsText.Credits)))
            {
                Kit.Rule(page, 0, y, w);
                y += 5 * z;
                Words(work.What, Palette.Label, z);
                Words(work.By, Palette.Text, z);
                Words(work.Licence, Palette.Dim, z);
                y += 2 * z;
            }
            Kit.Rule(page, 0, y, w);
            y += 10 * z;
            Words("Font licence", Palette.GoldText, z);
            y += 4 * z;
            foreach (var paragraph in CreditsText.Paragraphs(CreditsText.Load(CreditsText.Licence)))
            {
                if (paragraph.Length == 0) y += 5 * z;
                else Words(paragraph, Palette.Text, z);
            }
            page.sizeDelta = new Vector2(w, y);
        }
    }
}
