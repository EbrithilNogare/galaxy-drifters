using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Lab.Sim;
using GD.Features.Lab.View;
using UnityEngine;

namespace GD.Features.Lab.Editor
{
    /// <summary>The Lab's pictures for <c>node tools/unity.js shot</c> (out/unity/lab-*.png): the Lab button with its dot after hours away (two crafts finished), the room with its displays and nothing chosen, each kind of
    /// machine chosen with its card (a collector upgrading, the crafter with a job, the desk researching, the store), the stacks at other levels (5, 3, 2 and a shut xenon, set straight into the lab for the picture), the card with the Antimatter price (a collector at level 9), and a phone.</summary>
    public static class LabShot
    {
        [SnapshotShot(9)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                var sim = root.Driver.Sim;
                HudShot.Go(root, hud, false);
                sim.Send(new Command(LabFeature.AwayOf(3 * 3600), 1));   // three hours: the tanks are part full
                root.Driver.Step(2);
                sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
                sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
                sim.Send(new Command(LabFeature.BookOf("krett"), 1));
                sim.Send(new Command(LabFeature.StudyOf("krett"), 1));
                root.Driver.Step(2);
                sim.Send(new Command(LabFeature.AwayOf(40 * 60), 1));   // forty minutes: both cells are done, the research still runs
                root.Driver.Step(2);
                var gases = LabFeature.RoomOf(sim.World, 1);
                for (var g = 0; g < 2; g++) gases.Gas[g] = gases.Capacity(g);   // gas for three cells
                gases.Level[gases.Plan.PartOf("store")] = 2;   // room in the store for three more cells
                for (var i = 0; i < 3; i++) sim.Send(new Command(LabFeature.CraftOf("cell"), 1));   // a full queue: the crafter's longest card
                sim.Send(new Command("debug.lode", 1, new Vec2(20000, 0)));
                root.Driver.Step(2);
                sim.Send(new Command(LabFeature.UpgradeOf("hydrogen"), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-dot");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-room", h => Show(h, "Room"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-hydrogen", h => Show(h, "Pick-hydrogen"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-crafter", h => Show(h, "Pick-crafter"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-desk", h => Show(h, "Pick-desk"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-store", h => Show(h, "Pick-store"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-room", h => Show(h, "Room"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-hydrogen", h => Show(h, "Pick-hydrogen"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-crafter", h => Show(h, "Pick-crafter"));
                HudShot.Take(root, cam, hud, 2532, 1170, true, "lab-phone-desk", h => Show(h, "Pick-desk"));   // 844 x 390 at 3 x
                HudShot.Take(root, cam, hud, 2532, 1170, true, "lab-phone-specimen", h => Show(h, "Pick-specimen"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-specimen", h => Show(h, "Pick-specimen"));
                var room = LabFeature.RoomOf(sim.World, 1);   // other levels, set straight into the lab: the data has no quicker way to them
                int[] levels = { 5, 3, 2, 0 };
                for (var g = 0; g < 4; g++) { room.Level[g] = levels[g]; room.Gas[g] = room.Capacity(g) * (g + 1) / 5; }
                room.Version++;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-levels", h => Show(h, "Pick-neon"));
                room.Gas[0] = room.Capacity(0); room.Gas[2] = room.Capacity(2); room.Version++;   // two full tanks: orange on their displays
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-full", h => Show(h, "Room"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-full", h => Show(h, "Room"));
                room.UpPart = -1; room.UpTo = room.UpLeft = 0; room.Gas[1] = 0; room.Level[1] = 1; room.Version++;   // what cannot be paid: a grey key, its price in red
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-short", h => Show(h, "Pick-helium"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-short", h => Show(h, "Pick-helium"));
                room.Level[1] = 9; room.Gas[1] = room.Capacity(1); room.UpPart = -1; room.UpTo = room.UpLeft = 0;   // the longest price: the step to level 10 costs gas, Lode, Antimatter and a day
                room.Version++;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-antimatter", h => Show(h, "Pick-helium"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-antimatter", h => Show(h, "Pick-helium"));
                for (var g = 0; g < 4; g++) { room.Level[g] = 10; room.Gas[g] = room.Capacity(g) * (4 - g) / 5; }
                foreach (var id in new[] { "crafter", "rack", "store", "desk" }) room.Level[room.Plan.PartOf(id)] = 5;
                room.Version++;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-top", h => Show(h, "Room"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-top", h => Show(h, "Room"));
                hud.Close();
            });
        }

        static void Show(HudView hud, string tab)
        {
            hud.Open(LabView.Screen);
            hud.FrameRoot.GetComponentInChildren<LabScreen>().Pose(-1f, tab);
        }
    }
}
