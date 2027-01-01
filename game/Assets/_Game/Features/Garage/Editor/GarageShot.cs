using System.Collections.Generic;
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
    /// <summary>The garage's pictures for <c>node tools/unity.js shot</c> (<c>GD_SHOTS=GarageShot</c> takes only these), over the station with 20 000 lode, each on a desktop and on the smallest phone (-phone: 1334 x 750 = 667 x 375 at 2x):
    /// the ship flown, owning only the Nano (out/unity/garage.png), a class for sale (garage-buy.png), one out of reach (garage-locked.png), the biggest class with the longest name (garage-big.png, also on the tightest phone, 844 x 390: -tight, and on a 4:3 screen: garage-4x3); after buying a Micro and boarding it
    /// (garage-boarded.png, and the Micro on the dock and in Fit: hud-boarded.png, fit-boarded.png); then the Micro lost (garage-lost.png) and its repair half done, the robots at work (garage-repair.png, garage-repair-tight.png).</summary>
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
                Both(root, cam, hud, "garage-big", "maxt");
                Tight(root, cam, hud, "garage-big-tight", "maxt");
                ShipPicture.FreeAll();
                HudShot.Take(root, cam, hud, 1600, 1200, false, "garage-4x3", h => ScreenRemote.Open(GarageView.Screen, -1f, "maxt"));   // 4:3, the narrowest desktop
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
                Lose(sim, "micro");
                Both(root, cam, hud, "garage-lost", "micro");   // the dock dark round the lost Micro, two keys and the wait
                Tight(root, cam, hud, "garage-lost-tight", "micro");
                sim.Send(new Command(GarageFeature.MendOf("micro"), 1));
                root.Driver.Step(2);
                Both(root, cam, hud, "garage-mending", "micro");
                sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
                root.Driver.Step(2);
                Both(root, cam, hud, "garage-repair", "micro", 2.5f);   // half of the five seconds: the robots at work
                Tight(root, cam, hud, "garage-repair-tight", "micro", 2.5f);
                GarageView.Forget();
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>The class lost in a fight, as the Sim keeps it (still the player's, to repair for a share of its price).</summary>
        static void Lose(Simulation sim, string ship)
        {
            ref var g = ref sim.World.Find<Hangar>().Get(1);
            g.Owned?.Remove(ship);
            (g.Lost ??= new List<string>()).Add(ship);
            (g.Back ??= new Dictionary<string, long>())[ship] = WallClock.Second(sim) + 54 * 60 - 20;
            g.Version++;
        }

        /// <summary>The tightest phone: 844 x 390 art pixels at one real pixel each.</summary>
        static void Tight(GameRoot root, Camera cam, HudView hud, string name, string ship, float seconds = -1f)
        {
            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 844, 390, true, name, h => ScreenRemote.Open(GarageView.Screen, seconds, ship));
        }

        static void Both(GameRoot root, Camera cam, HudView hud, string name, string ship, float seconds = -1f)
        {
            ShipPicture.FreeAll();   // the screen of the picture before this one was never destroyed (edit mode): its pictures still hold the layers
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, h => ScreenRemote.Open(GarageView.Screen, seconds, ship));
            ShipPicture.FreeAll();
            HudShot.Take(root, cam, hud, 1334, 750, true, name + "-phone", h => ScreenRemote.Open(GarageView.Screen, seconds, ship));
        }
    }
}
