using GD.App.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Levels.View;
using UnityEngine;

namespace GD.Features.Levels.Editor
{
    /// <summary>Levels' picture for <c>node tools/unity.js shot</c>: the popup that shows when a level is reached, over the game with its HUD (out/unity/level-up.png).</summary>
    public static class LevelShot
    {
        [SnapshotShot(8)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var levels = Object.FindAnyObjectByType<LevelsView>();
            if (!hud || !levels) { Debug.LogError("Snapshot: no HudView or LevelsView in the game"); return; }
            HudShot.Crisp(() =>
            {
                levels.Popup(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "level-up", h => levels.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false));
            });
        }
    }
}
