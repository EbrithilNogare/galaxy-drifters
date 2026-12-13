using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The level's ring at three grades (out/unity/level-badges.png, -phone): level 1 with no XP, level 7 with 312 of 385 XP (one chevron), level 23 nearly through (three chevrons).
    /// The two other looks that were drawn for the choice (a licence card, a hexagon seal) are in docs/decisions.md 2026-12-13.</summary>
    public static class BadgeShot
    {
        [SnapshotShot(7)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "level-badges", h => Sheet(h.Root, false));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "level-badges-phone", h => Sheet(h.Root, true));
                hud.Remake();
            });
        }

        static void Sheet(UiRoot root, bool big)
        {
            float z = big ? 1.6f : 1f;
            int x0 = Mathf.RoundToInt(root.Width / 2f - 230 * z), y0 = Mathf.RoundToInt(170 * z), d = LevelBadge.Width(big);
            Kit.Card(root.Art, x0 - 16 * z, y0 - 30 * z, 480 * z, 140 * z, 6, FrameStyle.Glass);
            var shown = new[] { (1, 0f, 55f), (7, 312f, 385f), (23, 1200f, 1265f) };
            for (var i = 0; i < shown.Length; i++)
            {
                float x = x0 + i * 160 * z;
                Kit.Text(root.Art, "Level " + shown[i].Item1, x + d / 2f, y0 - 20 * z, Palette.Label, z, .5f);
                LevelBadge.Build(root.Art, x, y0, big).Set(shown[i].Item1, shown[i].Item2, shown[i].Item3);
            }
        }
    }
}
