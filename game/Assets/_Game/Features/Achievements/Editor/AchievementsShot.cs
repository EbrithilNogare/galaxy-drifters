using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Achievements.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Achievements.Editor
{
    /// <summary>Achievements' pictures for <c>node tools/unity.js shot</c>: the wall of tags with some earned and some counted on a desktop (out/unity/achievements.png), a phone (achievements-phone.png), the tightest phone
    /// (achievements-tight.png) and a 4:3 screen (achievements-4x3.png); a tag on its way to its hook (achievements-new.png), every one earned (achievements-all.png, -all-phone), and the popup over the game
    /// (achievement-popup.png). The numbers are set on the counters the way the Sim would count them; the system earns what they reach on its next tick.</summary>
    public static class AchievementsShot
    {
        [SnapshotShot(21)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<AchievementsView>();
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or AchievementsView in the game"); return; }
            var sim = root.Driver.Sim;
            var a = sim.World.Find<Sim.Achieved>().Get(1);   // its arrays are the Sim's own
            Feed(a, "rocks", 3400);   // on the way to Prospector
            foreach (var (counter, n) in new[] { ("fullhold", 1), ("deaths", 4), ("kills", 412), ("minerals", 4), ("bosses", 1), ("bossnames", 1), ("fullship", 1), ("ships", 4), ("storms", 1), ("jumps", 1), ("contracts", 212), ("earned", 640000) }) Feed(a, counter, n);
            sim.World.Find<Sim.Achieved>().Get(1).Touched = System.Array.IndexOf(a.Ids, "rocks");   // the screen opens on Prospector
            root.Driver.Step(2);
            view.Fresh.Clear();
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements", h => Open(null));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "achievements-phone", h => Open(null));
                HudShot.Take(root, cam, hud, 844, 390, true, "achievements-tight", h => Open("hold"));
                HudShot.Take(root, cam, hud, 1600, 1200, false, "achievements-4x3", h => Open("all-fleet"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements-new", h =>
                {
                    view.Fresh.Add(0); view.Fresh.Add(6);
                    Open(null, false);
                    h.FrameRoot.GetComponentInChildren<AchievementsScreen>().Tick(.65f);
                });
                foreach (var id in a.Ids) Feed(a, id, 100_000_000);
                root.Driver.Step(2);
                view.Fresh.Clear();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements-all", h => Open("milky9"));
                HudShot.Take(root, cam, hud, 844, 390, true, "achievements-all-phone", h => Open("milky9"));
                hud.Close();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievement-popup", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); view.Popup(1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "achievement-popup-phone", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 2532, 1170, true); view.Popup(1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievement-popup-kind", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); view.Popup(26); });
            });
        }

        /// <summary>Opens the wall on an achievement (null: the one it opens on by itself); <paramref name="rest"/>: every tag hangs still.</summary>
        static void Open(string id, bool rest = true) => ScreenRemote.Open(AchievementsView.Screen, rest ? 60f : -1f, id);

        /// <summary>Sets a counter by name (the system reads it on its next tick and earns what the numbers reach).</summary>
        static void Feed(Sim.Achieved a, string counter, int n)
        {
            var at = System.Array.IndexOf(a.Ids, counter);
            if (at >= 0) a.Counts[at] = n;
        }
    }
}
