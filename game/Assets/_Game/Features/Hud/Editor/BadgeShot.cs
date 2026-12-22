using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Hud.Editor
{
    /// <summary>The level's hexagon at four levels (out/unity/level-badges.png, -phone), each at its true HUD size and at three times that: level 1 with no XP (class M, one step), level 7 two thirds through
    /// (class K, three steps), level 15 (class F) and level 30 (class O, the last step, nearly full). A second sheet (out/unity/level-badges-stars.png) has each class past O at its last level, all steps lit. The ranks come from the HUD's slot
    /// (data/ranks.json through the Levels feature).</summary>
    public static class BadgeShot
    {
        [SnapshotShot(7)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                var first = new[] { (1, 0f, 55f), (7, 250f, 385f), (15, 500f, 825f), (30, 1500f, 1650f) };
                var stars = new[] { (34, 900f, 1000f), (36, 500f, 1000f), (40, 250f, 1000f), (43, 750f, 1000f), (46, 1000f, 1000f) };
                HudShot.Take(root, cam, hud, 1920, 1080, false, "level-badges", h => Sheet(h, false, first, 170));
                HudShot.Take(root, cam, hud, 2532, 1170, true, "level-badges-phone", h => Sheet(h, true, first, 170));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "level-badges-stars", h => Sheet(h, false, stars, 155));
                hud.Remake();
            });
        }

        static void Sheet(HudView hud, bool big, (int, float, float)[] shown, int step)
        {
            var root = hud.Root;
            float z = big ? 1.6f : 1f;
            int bw = LevelBadge.Width(big), bh = LevelBadge.Height(big);
            int x0 = Mathf.RoundToInt(root.Width / 2f - (shown.Length * step / 2f - 10) * z), y0 = Mathf.RoundToInt(150 * z);
            Kit.Card(root.Art, x0 - bw - 16 * z, y0 - 30 * z, shown.Length * step * z + 2 * bw, bh * 4 + 90 * z, 6, FrameStyle.Glass);
            for (var i = 0; i < shown.Length; i++)
            {
                float x = x0 + i * step * z;
                var (level, xp, need) = shown[i];
                var rank = hud.Slots.Rank?.Invoke(level);
                Kit.Text(root.Art, "Level " + level, x + bw / 2f, y0 - 20 * z, Palette.Label, z, .5f);
                LevelBadge.Build(root.Art, x, y0, big).Set(level, xp, need, rank);
                var large = LevelBadge.Build(root.Art, x + bw / 2f - bw * 1.5f, y0 + bh + 20 * z, big);
                large.Set(level, xp, need, rank);
                var rt = (RectTransform)root.Art.GetChild(root.Art.childCount - 1).transform;
                rt.localScale = Vector3.one * 3f;
                if (rank.HasValue) Kit.Text(root.Art, "Class " + rank.Value.Letter + " · " + rank.Value.Name, x + bw / 2f, y0 + bh * 4 + 40 * z, rank.Value.Color, .8f * z, .5f);
            }
        }
    }
}
