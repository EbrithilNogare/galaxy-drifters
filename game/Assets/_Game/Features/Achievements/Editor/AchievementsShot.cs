using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Achievements.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Achievements.Editor
{
    /// <summary>Achievements' pictures for <c>node tools/unity.js shot</c>: the screen with some earned and some counted (out/unity/achievements.png), on a phone (achievements-phone.png), and the popup over the game
    /// (achievement-popup.png). The numbers are made by commands (<c>debug.coins</c> and the events they cause are not the point: the counters are set by events the Sim would send, so the picture feeds the system the
    /// events the data names).</summary>
    public static class AchievementsShot
    {
        [SnapshotShot(21)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<AchievementsView>();
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or AchievementsView in the game"); return; }
            var sim = root.Driver.Sim;
            var a = sim.World.Find<Sim.Achieved>().Get(1);
            Feed(a, "rocks", 1, 340);   // First rock earned, Prospector (1 000) is not
            Feed(a, "deaths", 1, 1);    // Good morning earned
            Feed(a, "kills", 1, 1);     // Not the last time earned
            Feed(a, "earned", 1, 640000);
            root.Driver.Step(2);
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements", h => h.Open("Achievements"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "achievements-phone", h => h.Open("Achievements"));
                hud.Close();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievement-popup", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); view.Popup(1); });
            });
        }

        /// <summary>Sets a counter by name (the system reads it on its next tick and earns what the numbers reach).</summary>
        static void Feed(Sim.Achieved a, string counter, int index, int n)
        {
            var at = System.Array.IndexOf(a.Ids, counter);
            if (at >= 0) a.Counts[at] = n;
        }
    }
}
