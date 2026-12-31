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
    /// <summary>The Deliver contracts' pictures (out/unity/deliver-*.png): the Contracts tab with a delivery taken (goods not loaded), a collect job taken, collect and Deliver offers and a Deliver offer open, on a desktop and a phone (844 x 390),
    /// and the Active tab with the delivery open (loaded, then not).</summary>
    public static class MissionsDeliverShot
    {
        [SnapshotShot(49)]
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
                o.MainDone.Clear(); o.MainDone.Add("night-shift"); o.MainDone.Add("past-mars"); o.MainDone.Add("copper"); o.MainDone.Add("burn");   // the Narrows and the Burn reached: their ores say where they are
                o.Progress = 0; o.Track = MissionsFeature.Contract(0);
                o.Active.Clear();
                o.Active.Add(Delivery("cobalt", 300, "shallows", false, 510));
                o.Active.Add(new Job { Resource = "iron", N = 150, Done = 40, Pay = 180, Line = 0 });
                o.Offers.Clear();
                foreach (var (ore, n, pay) in new[] { ("copper", 1250, 3000), ("cryonite", 60000, 216000) }) o.Offers.Add(new Job { Resource = ore, N = n, Pay = pay, Line = 1 });   // a first ship's job to a Max Transporter's
                o.Offers.Add(Delivery("iron", 500, "narrows", false, 850));
                o.Offers.Add(Delivery("copper", 2500, "greyfield", false, 21250));
                o.Offers.Add(Delivery("copper", 140000, "greyfield", false, 1190000));   // the biggest job, the longest numbers
                o.Version++; o.Message = null;
                var items = sim.World.Find<Hold>().Get(1).Items;
                foreach (var id in new[] { "iron", "copper", "cobalt" }) items.Add(id, -items.Of(id));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "deliver-contracts", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(3); });
                HudShot.Take(root, cam, hud, 844, 390, true, "deliver-contracts-phone-list", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(-1); });
                HudShot.Take(root, cam, hud, 844, 390, true, "deliver-contracts-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(3); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "deliver-active", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                o.Active[0] = Delivery("cobalt", 300, "shallows", true, 510);
                o.Version++;
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "deliver-aboard", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                HudShot.Take(root, cam, hud, 844, 390, true, "deliver-aboard-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                HudShot.Go(root, hud, false);
            });
        }

        static Job Delivery(string resource, int n, string to, bool aboard, int pay) => new Job { Resource = resource, N = n, Pay = pay, Line = 0, To = to, Aboard = aboard };   // pay = pieces x jumps x 1.7 (data/contracts.json)

        static MissionsScreen Screen() => Object.FindAnyObjectByType<MissionsScreen>();
    }
}
