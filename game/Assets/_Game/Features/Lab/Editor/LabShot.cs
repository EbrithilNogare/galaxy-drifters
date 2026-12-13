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
    /// <summary>The Lab's pictures for <c>node tools/unity.js shot</c> (out/unity/lab-*.png): the Lab button with its dot after hours away (two crafts finished), the screen at the start of its zoom (the whole ship, as in Fit), in the middle
    /// of the zoom, the room on a desktop with plates and filled tanks, with the gas lines lit, the close-ups of the tanks, the crafter, the desk and the store, and a phone. The zoom runs on the real clock in the game; here the screen is
    /// posed at a moment (<see cref="LabScreen.Pose"/>).</summary>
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
                sim.Send(new Command(LabFeature.StudyOf("faster1"), 1));
                root.Driver.Step(2);
                sim.Send(new Command(LabFeature.AwayOf(40 * 60), 1));   // forty minutes: both cells are done, the research still runs
                root.Driver.Step(2);
                sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
                sim.Send(new Command(LabFeature.CraftOf("cell"), 1));
                sim.Send(new Command(LabFeature.UpgradeOf("hydrogen"), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-dot");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-start", h => Show(h, 0f, "Room"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-mid-zoom", h => Show(h, 0.3f, "Room"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-room", h => Show(h, 10f, "Room"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-flow", h => Show(h, 10f, "Flow"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-tanks", h => Show(h, 10f, "Collect"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-crafter", h => Show(h, 10f, "Craft"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-desk", h => Show(h, 10f, "Research"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lab-store", h => Show(h, 10f, "Pick-store"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-room", h => Show(h, 10f, "Room"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-tanks", h => Show(h, 10f, "Collect"));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "lab-phone-crafter", h => Show(h, 10f, "Craft"));
                hud.Close();
            });
        }

        static void Show(HudView hud, float seconds, string tab)
        {
            hud.Open(LabView.Screen);
            hud.FrameRoot.GetComponentInChildren<LabScreen>().Pose(seconds, tab);
        }
    }
}
