using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using GD.UI;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The holo table of the Missions screen in the cases <see cref="MissionsShot"/> does not reach (out/unity/table-*.png): the ore rocks of three contracts and a mission, a hunt in another system,
    /// no order at all, the hologram half built, the GUI size a desktop player has, and the screen at 16:10, 4:3 and 1280 x 720.</summary>
    public static class MissionsTableShot
    {
        [SnapshotShot(50)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                void Orders(string[] done, params Job[] jobs)
                {
                    ref var o = ref root.Driver.Sim.World.Find<Orders>().Get(1);
                    o.MainDone = new List<string>(done);
                    o.Active = new List<Job>(jobs);
                    o.Progress = 0;
                    o.Track = null;
                    o.Message = null;
                    o.Version++;
                }
                void Take(string name, int w, int h, string order, float pose = -1f) => HudShot.Take(root, cam, hud, w, h, false, name, view =>
                {
                    view.Open(MissionsView.Screen);
                    var screen = view.FrameRoot.GetComponentInChildren<MissionsScreen>();
                    screen.Show(MissionsScreen.TabActive, order);
                    screen.PoseTable(pose);
                });

                var iron = new Job { Resource = "iron", N = 150, Pay = 180 };
                var cobalt = new Job { Resource = "cobalt", N = 300, Pay = 510, To = "greyfield" };
                var copper = new Job { Resource = "copper", N = 200, Pay = 300 };
                Orders(new string[0], iron, cobalt, copper);
                Take("table-mine", 1920, 1080, "m");
                Take("table-rebuild", 1920, 1080, "m", .2f);
                Orders(new[] { "night-shift", "past-mars", "copper", "impossible-star" }, iron);
                Take("table-hunt", 1920, 1080, "m");
                Take("table-hunt-1610", 1920, 1200, "m");
                Take("table-hunt-4x3", 2048, 1536, "m");
                Take("table-hunt-720", 1280, 720, "m");
                Orders(new[] { "night-shift" }, iron);
                UiScale.Use(.7f, 1f, 1f);   // the desktop's smaller GUI (data/graphics.json desktopUi), as a player has it
                Take("table-desktop", 1920, 1080, "m");
                UiScale.Use(1f, 1f, 1f);
                Orders(new[] { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse" });
                Take("table-none", 1920, 1080, null);
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }
    }
}
