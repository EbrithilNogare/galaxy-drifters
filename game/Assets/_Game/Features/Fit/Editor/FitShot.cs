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
    /// (snapped, green) and over a fitted place where it cannot go (red); the Nano with no engine (fit-no-engine: the warning under the ship, fit-no-engine-order: the line a refused move order shows); the Hull layer with the laser slot; a 4:3 screen (fit-4x3); a phone (844 × 390 at 3 ×) and a small one (667 × 375 at 2 ×); the Mid Speed's two decks and hull; the Max Fighter with an M3 shield on four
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
                sim.Send(new Command(FitFeature.Take, 1, new Vec2(3, 0)));   // the Nano's engine slot: no engine, no flight (decisions 2026-12-19)
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-no-engine", h => h.Open(FitView.Screen));
                hud.Close();
                sim.Send(new Command(Commands.MoveTo, 1, new Vec2(30, 0)));   // refused: the line says why
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-no-engine-order", h => { });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-no-engine-order-phone", h => { });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-no-engine-order-map", h => h.Open("Map"));   // a refused tap on the Map shows its line in the screen's header
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-no-engine-order-fit", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-no-engine-order-fit-phone", h => h.Open(FitView.Screen));
                hud.Close();
                sim.Send(new Command(FitFeature.PlaceOf("thruster", 1), 1, new Vec2(3, 0)));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-drag", h => { h.Open(FitView.Screen); Screen(h).Carry("repair", 1, 2); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-drag-no", h => { h.Open(FitView.Screen); Screen(h).Carry("generator", 2, 2); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-held-laser", h => { h.Open(FitView.Screen); Screen(h).Carry("heavy", 1, 4); });
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-hull", h => { h.Open(FitView.Screen); Screen(h).ShowLayer(1); });
                HudShot.Take(root, cam, hud, 1600, 1200, false, "fit-4x3", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-phone", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
                HudShot.Take(root, cam, hud, 1334, 750, true, "fit-small-phone", h => { h.Open(FitView.Screen); Screen(h).Select("repair", 1); });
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

                Board(root, "mili");   // the playtest 5 pictures at phone size: the list grouped by section, the floor keys top down, a fitted module mid-drag
                stock.Add("thruster", 1, 1);
                stock.Add("shield", 1, 1);
                sim.Send(new Command(FitFeature.PlaceOf("shield", 1), 1, new Vec2(0, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("repair", 1), 1, new Vec2(1, 0)));
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-mili-phone", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-mili-list-lasers", h => { h.Open(FitView.Screen); Screen(h).ScrollList(10000f); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-mili-drag-move", h => { h.Open(FitView.Screen); Drag(h, 0, 2); });
                HudShot.Take(root, cam, hud, 2532, 1170, true, "fit-mili-drag-off", h => { h.Open(FitView.Screen); Drag(h, 0, -1); });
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

        /// <summary>The module on <paramref name="from"/> picked up with the pointer's state machine and carried over <paramref name="to"/> (-1: off the grid, where its picture follows the pointer), the pick function faked
        /// because a picture has no real pointer: the original is hidden, the one in hand is where it would land.</summary>
        static void Drag(HudView hud, int from, int to)
        {
            var screen = Screen(hud);
            var cell = from;
            screen.Input.Pick = (p, c) => cell;
            var ui = GameObject.Find("HudShotCamera").GetComponent<Camera>();
            var at = (Vector2)ui.WorldToScreenPoint(screen.transform.position) + new Vector2(1390f, -320f);   // the screen's pivot is its top left: this is over the empty space right of the ship
            screen.Input.Press(FitInput.Origin.Ship, null, 0, at, ui);
            cell = to;
            screen.Input.Move(at + Vector2.left * 40f);
            screen.Input.Move(at);
        }

        static FitScreen Screen(HudView hud) => hud.FrameRoot.GetComponentInChildren<FitScreen>();
    }
}
