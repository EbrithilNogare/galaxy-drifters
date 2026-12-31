using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The Hunt contracts' pictures (out/unity/hunt-*.png): the Contracts tab with a Hunt offer open beside collect and Deliver ones, the Active tab with a hunt half done (the enemy on the holo table), with all of them down,
    /// with the longest names, and the HUD's lines; on a desktop and a phone (844 x 390).</summary>
    public static class MissionsHuntShot
    {
        [SnapshotShot(51)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);   // earlier pictures left their orders: set them by hand
                o.MainDone.Clear(); o.MainDone.Add("night-shift"); o.MainDone.Add("past-mars"); o.MainDone.Add("copper"); o.MainDone.Add("burn");
                o.Progress = 0; o.Track = MissionsFeature.Contract(0);
                o.Active.Clear();
                o.Active.Add(Hunt("krett_scout", "trikk", 5, 3, 20700));
                o.Active.Add(new Job { Resource = "iron", N = 150, Done = 40, Pay = 180, Line = 0 });
                o.Offers.Clear();
                o.Offers.Add(new Job { Resource = "copper", N = 1250, Pay = 3000, Line = 1 });
                o.Offers.Add(new Job { Resource = "iron", N = 500, Pay = 850, Line = 0, To = "narrows" });
                o.Offers.Add(Hunt("tesk_warship", "setik", 8, 0, 94000, 3));   // the dearest and a long line
                o.Offers.Add(Hunt("mili", "breakers", 8, 0, 14200, 2));
                o.Version++; o.Message = null;
                var items = sim.World.Find<Hold>().Get(1).Items;
                foreach (var id in new[] { "iron", "copper", "cobalt" }) items.Add(id, -items.Of(id));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hunt-contracts", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(3); });
                HudShot.Take(root, cam, hud, 844, 390, true, "hunt-contracts-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(3); });
                HudShot.Take(root, cam, hud, 844, 390, true, "hunt-contracts-phone-list", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(-1); });
                Active(root, cam, hud, "hunt-active");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hunt-hud", h => h.Close());
                HudShot.Take(root, cam, hud, 844, 390, true, "hunt-hud-phone", h => h.Close());

                o.Active[0] = Hunt("mili", "breakers", 8, 0, 14200, 2);
                o.Version++;
                root.Driver.Step(2);
                Active(root, cam, hud, "hunt-long");
                HudShot.Take(root, cam, hud, 844, 390, true, "hunt-long-hud-phone", h => h.Close());

                o.Active[0] = Hunt("krett_scout", "trikk", 5, 5, 20700);
                o.Version++;
                root.Driver.Step(2);
                Active(root, cam, hud, "hunt-done");
                HudShot.Go(root, hud, false);
            });
        }

        static void Active(GameRoot root, Camera cam, HudView hud, string name)
        {
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); Screen()?.PoseTable(-1f); });
            HudShot.Take(root, cam, hud, 844, 390, true, name + "-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); Screen()?.PoseTable(-1f); });
        }

        static Job Hunt(string foe, string system, int n, int done, int pay, int line = 1) => new Job { Foe = foe, FoeSystem = system, N = n, Done = done, Pay = pay, Line = line };

        static MissionsScreen Screen() => Object.FindAnyObjectByType<MissionsScreen>();
    }
}
