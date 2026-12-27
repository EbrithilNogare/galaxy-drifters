using GD.UI;
using UnityEngine;

namespace GD.Features.Settings.View
{
    /// <summary>The Credits section of the Settings screen: the game, who made it and a key to their page (user, 2026-12-27: nobody else is named in the game). The font's licence ships unseen in Resources/Credits (docs/credits.md).</summary>
    public static class CreditsPane
    {
        public const string Id = "Credits", Page = "https://github.com/EbrithilNogare";

        public static void Build(RectTransform pane, bool big, int tapMin)
        {
            int z = big ? 2 : 1, w = (int)pane.sizeDelta.x, keyH = big ? tapMin : 24;
            var page = Kit.Rect("Credits", pane, 0, 0, w, 0);
            Kit.Text(page, "Galaxy Drifters", w / 2f, 14 * z, Palette.White, 2 * z, .5f, TextLook.Glow);
            Kit.Text(page, "Created by David Nápravník", w / 2f, 38 * z, Palette.Text, z, .5f);
            var words = Page.Substring("https://".Length);
            int keyW = UiFont.WidthUnits(words, z) + 24 * z;
            Kit.Button(page, (w - keyW) / 2f, 56 * z, keyW, keyH, words, () => Application.OpenURL(Page), z).name = "Link";
            page.sizeDelta = new Vector2(w, 56 * z + keyH + 14 * z);
        }
    }
}
