using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Fit.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Fit.Editor
{
    /// <summary>Fit's pictures for <c>node tools/unity.js shot</c> (out/unity/fit-*.png): the Nano's own fitting; a Repair Bot in hand, with the places it fits edged in orange; the Repair Bot dropped on the
    /// Generator (it swaps); the Hull layer with the laser slot; a phone. Drag and drop itself is the Unity EventSystem's: a tap on a drawer row is the same call as <see cref="FitScreen.Select"/>.</summary>
    public static class FitShot
    {
        [SnapshotShot(7)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                var sim = root.Driver.Sim;
                HudShot.Go(root, hud, false);
                Locker.Of(sim.World, 1).Items.Add("repair", 1, 1);
                Locker.Of(sim.World, 1).Items.Add("laser", 1, 1);
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-start", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held-laser", h => { h.Open(FitView.Screen); Screen(h).Select("laser", 1); });
                sim.Send(new Command(FitFeature.PlaceOf("repair", 1), 1, new Vec2(1, 0)));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-dropped", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-hull", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(1); });
                HudShot.Take(root, cam, hud, 2340, 1080, true, "fit-phone", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                hud.Close();
            });
        }

        static FitScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<FitScreen>();
    }
}
