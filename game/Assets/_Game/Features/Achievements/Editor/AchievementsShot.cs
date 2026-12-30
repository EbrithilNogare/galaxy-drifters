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
    /// <summary>Achievements' pictures for <c>node tools/unity.js shot</c>: Settings → Achievements with some earned and some counted (out/unity/achievements.png), on a phone (achievements-phone.png), the Fleet dial
    /// on a desktop (achievements-fleet.png) and on a phone with its list scrolled to the end (achievements-long-phone.png), and the popup over the game (achievement-popup.png). The numbers are set on the
    /// counters the way the Sim would count them; the system earns what they reach on its next tick.</summary>
    public static class AchievementsShot
    {
        [SnapshotShot(21)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<AchievementsView>();
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or AchievementsView in the game"); return; }
            var sim = root.Driver.Sim;
            ref var a = ref sim.World.Find<Sim.Achieved>().Get(1);
            Feed(a, "rocks", 3400);   // on the way to Prospector
            Feed(a, "fullhold", 1);   // Not one more piece earned
            Feed(a, "deaths", 4);
            Feed(a, "kills", 120);
            Feed(a, "earned", 640000);
            Feed(a, "ships", 2);
            a.Touched = System.Array.IndexOf(a.Ids, "rocks");   // the screen opens on Mining
            root.Driver.Step(2);
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements", h => Open(h, null, false));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "achievements-phone", h => Open(h, null, false));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievements-fleet", h => Open(h, "fleet", false));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "achievements-long-phone", h => Open(h, "fleet", true));
                hud.Close();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievement-popup", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); view.Popup(1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "achievement-popup-phone", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 2532, 1170, true); view.Popup(1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "achievement-popup-kind", h => { view.DrawThrough(h.Root.Canvas.worldCamera, 1920, 1080, false); view.Popup(26); });
            });
        }

        /// <summary>Opens Settings on its Achievements section as a first open, presses the dial of a kind if one is named, and scrolls its list to the end if asked.</summary>
        static void Open(HudView hud, string kind, bool toEnd)
        {
            AchievementsScreen.Forget();
            ScreenRemote.Open("Settings", -1f, "Achievements");
            var screen = hud.FrameRoot.GetComponentInChildren<AchievementsScreen>();
            if (kind != null) screen.Dials[kind].onClick.Invoke();
            if (toEnd) screen.List.Content.anchoredPosition = new Vector2(0, Mathf.Max(0f, screen.List.Content.sizeDelta.y - screen.List.Viewport.rect.height));
        }

        /// <summary>Sets a counter by name (the system reads it on its next tick and earns what the numbers reach).</summary>
        static void Feed(Sim.Achieved a, string counter, int n)
        {
            var at = System.Array.IndexOf(a.Ids, counter);
            if (at >= 0) a.Counts[at] = n;
        }
    }
}
