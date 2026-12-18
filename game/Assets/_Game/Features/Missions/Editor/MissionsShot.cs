using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>Missions' pictures for <c>node tools/unity.js shot</c>: the Active tab over Earth Station with 120 Iron handed in for Night shift and Iron in the hold (out/unity/missions.png),
    /// the Contracts tab with two taken and an offer open (missions-contracts.png), and both on a phone (missions-phone.png, missions-contracts-phone.png).</summary>
    public static class MissionsShot
    {
        [SnapshotShot(11)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                var comms = Object.FindAnyObjectByType<Comms>();   // the teaching chain first (a new game): its HUD line and Earth Control's, then it is skipped for the pictures of the screens
                comms.Refresh();
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-take-phone", h => comms.Refresh());
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));   // a contract is tracked while the first step is open: the HUD still shows the step
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-contract-phone", h => comms.Refresh());
                sim.Send(new Command(MissionsFeature.DropOf(0), 1));
                sim.Send(new Command(MissionsFeature.TrackOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 12);   // the count on the line
                root.Driver.Step(1);
                comms.Refresh();
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-teach-mine-phone", h => comms.Refresh());
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-teach-mine", h => comms.Refresh());
                sim.World.Find<Hold>().Get(1).Items.Add("iron", -12);
                sim.Send(new Command(MissionsFeature.Skip, 1));
                root.Driver.Step(2);
                comms.Refresh();
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 120);
                sim.Send(new Command(MissionsFeature.GiveOf(MissionsFeature.Main), 1));
                root.Driver.Step(2);
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 85);
                sim.Send(new Command(MissionsFeature.AcceptOf(2), 1));
                root.Driver.Step(2);
                sim.Send(new Command(MissionsFeature.AcceptOf(0), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-contracts", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(1); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Contract(0)); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "missions-contracts-phone", h => { h.Open(MissionsView.Screen); Screen()?.Show(MissionsScreen.TabContracts); Screen()?.OpenRow(0); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "missions-hud", h => h.Close());
                HudShot.Go(root, hud, false);
            });
        }

        static MissionsScreen Screen() => Object.FindAnyObjectByType<MissionsScreen>();
    }
}
