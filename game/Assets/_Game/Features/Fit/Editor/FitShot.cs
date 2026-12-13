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
    /// <summary>Fit's pictures for <c>node tools/unity.js shot</c> (out/unity/fit-*.png): the Nano's own fitting; a Repair Bot in hand, with the places it fits edged in orange and the numbers it would change; the
    /// Repair Bot dropped on the Generator (it swaps); the Hull layer with the laser slot; a phone (844 × 390 at 3 ×); then the Max Fighter (boarded for the picture) with an M3 shield on four cells, an M2 cargo
    /// on two, on its deck 1, desktop and phone. Drag and drop itself is the Unity EventSystem's: a tap on a module's picture is the same call as <see cref="FitScreen.Select"/>.</summary>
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
                var stock = Locker.Of(sim.World, 1).Items;
                stock.Add("repair", 1, 1);
                stock.Add("laser", 1, 1);
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-start", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held-laser", h => { h.Open(FitView.Screen); Screen(h).Select("laser", 1); });
                sim.Send(new Command(FitFeature.PlaceOf("repair", 1), 1, new Vec2(1, 0)));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-dropped", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-hull", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-phone", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                hud.Close();

                var was = sim.World.Ships.Get(1).Class;
                sim.World.Ships.Get(1).Class = "maxf";   // boarded for the picture: a 4 x 7 grid on two decks
                stock.Add("shield", 3, 1);
                stock.Add("cargo", 2, 1);
                stock.Add("generator", 2, 1);
                root.Driver.Step(2);
                sim.Send(new Command(FitFeature.PlaceOf("shield", 3), 1, new Vec2(0, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("cargo", 2), 1, new Vec2(2, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("generator", 2), 1, new Vec2(9, 0)));
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-maxf", h => { h.Open(FitView.Screen); Screen(h).Select("shield", 1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-maxf-phone", h => h.Open(FitView.Screen));
                hud.Close();
                sim.World.Ships.Get(1).Class = was;
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
            });
        }

        static FitScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<FitScreen>();
    }
}
