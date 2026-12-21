using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Garage.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Garage.View;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Garage.Editor
{
    /// <summary>The garage's pictures for <c>node tools/unity.js shot</c>, over the station with 20 000 lode: the ship flown (out/unity/garage.png), a class for sale (garage-buy.png) and one out of reach
    /// (garage-locked.png), then after buying a Micro and boarding it (garage-boarded.png, and the Micro on the dock and in Fit: hud-boarded.png, fit-boarded.png); the garage on a phone too (-phone).</summary>
    public static class GarageShot
    {
        [SnapshotShot(12)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.Send(new Command("debug.lode", 1, new Vec2(20000, 0)));
                root.Driver.Step(2);
                Both(root, cam, hud, "garage", "nano");
                Both(root, cam, hud, "garage-buy", "micro");
                Both(root, cam, hud, "garage-locked", "bigt");
                sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
                root.Driver.Step(2);
                sim.Send(new Command(GarageFeature.BoardOf("micro"), 1));
                root.Driver.Step(2);
                Both(root, cam, hud, "garage-boarded", "nano");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hud-boarded");   // the Micro drawn on the dock
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-boarded", h => h.Open("Fit"));   // the Fit screen copies the boarded ship
                hud.Close();
                sim.Send(new Command(GarageFeature.BoardOf("nano"), 1));   // back in the Nano: the pictures after these expect it
                root.Driver.Step(2);
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }

        static void Both(GameRoot root, Camera cam, HudView hud, string name, string ship)
        {
            ShipPicture.FreeAll();   // the screen of the picture before this one was never destroyed (edit mode): its pictures still hold the layers
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, h => ScreenRemote.Open(GarageView.Screen, -1f, ship));
            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone", h => ScreenRemote.Open(GarageView.Screen, -1f, ship));
        }
    }
}
