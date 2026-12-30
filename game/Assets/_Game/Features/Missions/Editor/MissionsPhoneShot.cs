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
    /// <summary>Missions on a phone (out/unity/deck-*.png), at 844 x 390 (the smallest, "-s") and at 2400 x 1080 ("-l"): the Active tab with four orders, the main one short of a fuel cell, another order chosen,
    /// Earth's words open, a refusal; the Contracts tab with a taken contract and an offer open, and the Done tab.</summary>
    public static class MissionsPhoneShot
    {
        const int SW = 844, SH = 390, LW = 2400, LH = 1080;

        [SnapshotShot(47)]
        public static void Deck(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                ref var o = ref sim.World.Find<Orders>().Get(1);   // earlier pictures left their orders: the road to Copper by hand, nothing taken, one of the two fuel cells
                o.MainDone.Clear(); o.MainDone.Add("night-shift"); o.MainDone.Add("past-mars"); o.Active.Clear();
                o.Progress = 0; o.Track = MissionsFeature.Main; o.Version++;
                var items = sim.World.Find<Hold>().Get(1).Items;
                foreach (var id in new[] { "iron", "copper" }) items.Add(id, -items.Of(id));
                items.Add("copper", 60);
                sim.World.Find<Cells>().Get(1).Count = 1;
                root.Driver.Step(2);
                o.Offers.Clear();   // three jobs by hand: all taken, one fits, one wants room the hold has not, one no refit of this class could carry
                foreach (var n in new[] { 300, 650, 40000 }) o.Offers.Add(new Job { Resource = "iron", N = n, Pay = n * 12 / 10, Line = 0 });
                o.Version++;
                sim.Send(new Command(MissionsFeature.AcceptOf(1), 1));
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));
                root.Driver.Step(2);
                o.Offers.Add(new Job { Resource = "iron", N = 120, Pay = 150, Line = 1 });   // one on offer to open on the Contracts tab
                o.Version++;
                root.Driver.Step(2);
                Both(root, cam, hud, "deck-main", Main);
                HudShot.Take(root, cam, hud, SW, SH, true, "deck-mid-s", h => Open(h, () => Screen().Show(MissionsScreen.TabActive, MissionsFeature.Contract(0))));
                HudShot.Take(root, cam, hud, SW, SH, true, "deck-last-s", h => Open(h, () => Screen().Show(MissionsScreen.TabActive, MissionsFeature.Contract(2))));
                HudShot.Take(root, cam, hud, SW, SH, true, "deck-words-s", h => Open(h, () => { Screen().Show(MissionsScreen.TabActive, MissionsFeature.Main); Screen().Tell(true); }));
                Both(root, cam, hud, "deck-contracts", h => Open(h, () => { Screen().Show(MissionsScreen.TabContracts); Screen().OpenRow(0); }));
                Both(root, cam, hud, "deck-contracts-taken", h => Open(h, () => { Screen().Show(MissionsScreen.TabContracts); Screen().OpenRow(-2); }));
                Both(root, cam, hud, "deck-done", h => Open(h, () => Screen().Show(MissionsScreen.TabDone)));
                o.Message = "Nothing to hand in: fly to the miners."; o.Refused++; o.Version++;
                HudShot.Take(root, cam, hud, SW, SH, true, "deck-message-s", h => Open(h, () => Screen().Show(MissionsScreen.TabActive, MissionsFeature.Main)));
                o.Message = null; o.Version++;
                HudShot.Go(root, hud, false);
            });
        }

        static void Main(HudView h) => Open(h, () => Screen().Show(MissionsScreen.TabActive, MissionsFeature.Main));

        static void Both(GameRoot root, Camera cam, HudView hud, string name, System.Action<HudView> then)
        {
            HudShot.Take(root, cam, hud, SW, SH, true, name + "-s", then);
            HudShot.Take(root, cam, hud, LW, LH, true, name + "-l", then);
        }

        static void Open(HudView h, System.Action show)
        {
            h.Open(MissionsView.Screen);
            show();
        }

        static MissionsScreen Screen() => Object.FindAnyObjectByType<MissionsScreen>();
    }
}
