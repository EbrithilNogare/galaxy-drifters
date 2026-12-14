using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Fit.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Fit.Editor
{
    /// <summary>Fit's pictures for <c>node tools/unity.js shot</c> (out/unity/fit-*.png): the Nano's own fitting in 3D; a Repair Bot in hand with the places it fits edged in orange; a Repair Bot carried over the grid
    /// (snapped, green) and over a fitted place where it cannot go (red); the Hull layer with the laser slot; a phone (844 × 390 at 3 ×); the Mid Speed's two decks and hull; the Max Fighter with an M3 shield on four
    /// cells; one picture of deck 1 of every class (fit-class-&lt;id&gt;); and the Nano in flight with no laser (no gun) and with a heavy laser (its own gun). Drag and drop itself is the Unity EventSystem's:
    /// <see cref="FitScreen.Carry"/> is the call a drag makes while it is over a place.</summary>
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
                stock.Add("heavy", 1, 1);
                stock.Add("generator", 2, 1);
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-start", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-drag", h => { h.Open(FitView.Screen); Screen(h).Carry("repair", 1, 2); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-drag-no", h => { h.Open(FitView.Screen); Screen(h).Carry("generator", 2, 2); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held-laser", h => { h.Open(FitView.Screen); Screen(h).Carry("heavy", 1, 4); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-hull", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-phone", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                hud.Close();

                Flight(root, cam, hud, "fit-flight-laser");
                sim.Send(new Command(FitFeature.Take, 1, new Vec2(4, 0)));   // the Nano's laser slot: 3 cells + 1 engine
                root.Driver.Step(2);
                Flight(root, cam, hud, "fit-flight-none");
                sim.Send(new Command(FitFeature.PlaceOf("heavy", 1), 1, new Vec2(4, 0)));
                root.Driver.Step(2);
                Flight(root, cam, hud, "fit-flight-heavy");
                HudShot.Go(root, hud, false);

                var was = sim.World.Ships.Get(1).Class;
                stock.Add("shield", 3, 1);
                stock.Add("cargo", 2, 1);
                stock.Add("generator", 2, 1);
                Board(root, "mids");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-mids", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-mids-2", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-mids-hull", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(2); });
                hud.Close();

                Board(root, "maxf");   // a 4 x 7 grid on two decks
                sim.Send(new Command(FitFeature.PlaceOf("shield", 3), 1, new Vec2(0, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("cargo", 2), 1, new Vec2(2, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("generator", 2), 1, new Vec2(9, 0)));
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-maxf", h => { h.Open(FitView.Screen); Screen(h).Select("shield", 1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-maxf-phone", h => h.Open(FitView.Screen));
                hud.Close();

                foreach (var cls in GameData.Load().Get(Ships.Topic()))   // every class of data/ships.json
                {
                    Board(root, cls.Id);
                    HudShot.Take(root, cam, hud, 1280, 720, false, "fit-class-" + cls.Id, h => h.Open(FitView.Screen));
                    hud.Close();
                }
                Board(root, was);
            });
        }

        static void Board(GameRoot root, string cls)
        {
            root.Driver.Sim.World.Ships.Get(1).Class = cls;   // boarded for the picture
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
        }

        /// <summary>The ship in flight, close up, without the GUI: the guns on it are the guns fitted.</summary>
        static void Flight(GameRoot root, Camera cam, HudView hud, string name)
        {
            HudShot.Go(root, hud, false);
            var zoom = Object.FindAnyObjectByType<GameCamera>();
            zoom.SetZoom(0f);
            Snapshot.DrawAll(root);
            zoom.LookAt(root.Bodies.Of(1).position);
            Snapshot.Render(cam, 1280, 720, name);
            zoom.SetZoom(1f);
        }

        static FitScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<FitScreen>();
    }
}
