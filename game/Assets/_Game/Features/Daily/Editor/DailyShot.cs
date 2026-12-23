using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Daily.Sim;
using GD.Features.Daily.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Daily.Editor
{
    /// <summary>The daily reward's pictures for <c>node tools/unity.js shot</c>, over the game with its HUD: day 3 on a desktop (out/unity/daily.png) and on a phone (daily-phone.png), day 12, past the row, where the longest amount (100) is
    /// the one to take (daily-late.png, daily-late-phone.png), day 3 just taken (daily-taken.png) and the panel closed, its key left (daily-closed.png, daily-closed-phone.png). The days are walked through the Sim's own commands, as the View would send them.</summary>
    public static class DailyShot
    {
        [SnapshotShot(14)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var view = Object.FindAnyObjectByType<DailyView>();
            if (!hud || !view) { Debug.LogError("Snapshot: no HudView or DailyView in the game"); return; }
            var sim = root.Driver.Sim;
            Send(root, DailyFeature.DebugReset);
            int day = 30000;
            Send(root, DailyFeature.DayOf(day));
            sim.World.Find<DailyState>().Get(1).Unlocked = true;
            HudShot.Crisp(() =>
            {
                day = Reach(root, day, 3);
                Both(root, cam, hud, view, "daily", "daily-phone");
                Send(root, DailyFeature.Take);
                view.Refresh();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "daily-taken", h => Show(h, view, 1920, 1080, false));
                day = Reach(root, day, 12);
                Both(root, cam, hud, view, "daily-late", "daily-late-phone");
                view.CrossKey.Button.onClick.Invoke();
                view.Refresh();
                Both(root, cam, hud, view, "daily-closed", "daily-closed-phone");
            });
            Send(root, DailyFeature.DebugReset);
            view.Refresh();
        }

        static void Both(GameRoot root, Camera cam, HudView hud, DailyView view, string desktop, string phone)
        {
            HudShot.Take(root, cam, hud, 1920, 1080, false, desktop, h => Show(h, view, 1920, 1080, false));
            HudShot.Take(root, cam, hud, 2340, 1080, true, phone, h => Show(h, view, 2340, 1080, true));
        }

        /// <summary>Sizes the panel's canvas like the picture and draws it (its parts made while sized go on the GUI layer the picture's camera sees).</summary>
        static void Show(HudView h, DailyView view, int w, int ht, bool big)
        {
            view.DrawThrough(h.Root.Canvas.worldCamera, w, ht, big);
            view.Refresh();
            foreach (var t in view.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        }

        static void Send(GameRoot root, string type)
        {
            root.Driver.Sim.Send(new Command(type, 1));
            root.Driver.Step(1);
        }

        /// <summary>Walks the days on (taking each reward but the last) until the reward at <paramref name="place"/> waits; returns the day it is.</summary>
        static int Reach(GameRoot root, int day, int place)
        {
            var states = root.Driver.Sim.World.Find<DailyState>();
            for (int guard = 0; guard < 60 && !(states.Get(1).Waiting && states.Get(1).Next == place); guard++)
            {
                if (states.Get(1).Waiting) Send(root, DailyFeature.Take);
                day++;
                Send(root, DailyFeature.DayOf(day));
            }
            return day;
        }
    }
}
