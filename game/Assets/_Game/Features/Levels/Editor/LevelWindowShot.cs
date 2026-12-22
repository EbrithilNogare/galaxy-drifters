using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Levels.Sim;
using GD.Features.Levels.View;
using UnityEngine;

namespace GD.Features.Levels.Editor
{
    /// <summary>The level window (out/unity/level-window-*.png) at a low level, a middle one and past the year plan's last, on a desktop and on two phones. The pilot's XP is put back after.</summary>
    public static class LevelWindowShot
    {
        [SnapshotShot(108)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var window = Object.FindAnyObjectByType<LevelWindow>();
            if (!hud || !window) { Debug.LogError("Snapshot: no HudView or LevelWindow in the game"); return; }
            var tuning = LevelTuning.Of(GameData.Load());
            var store = root.Driver.Sim.World.Find<Experience>();
            var was = store.Get(1);
            HudShot.Crisp(() =>
            {
                foreach (var level in new[] { 2, 17, tuning.Last + 5 })
                {
                    var x = new Experience { Xp = (int)LevelsFeature.TotalAt(level, tuning.PerLevel) + level * tuning.PerLevel * 3 / 5 };
                    x.Level = LevelsFeature.LevelOf(x.Xp, tuning.PerLevel, out x.Have, out x.Need);
                    store.Set(1, x);
                    window.Show(true);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "level-window-" + level, h => window.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
                    HudShot.Take(root, cam, hud, 2532, 1170, true, "level-window-phone-" + level, h => window.DrawThrough(h.Root.Canvas.worldCamera, 2532, 1170, true));
                    HudShot.Take(root, cam, hud, 844, 390, true, "level-window-small-" + level, h => window.DrawThrough(h.Root.Canvas.worldCamera, 844, 390, true));
                }
            });
            store.Set(1, was);
            window.Show(false);
        }
    }
}
