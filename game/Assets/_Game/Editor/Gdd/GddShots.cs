using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Settings.Sim;
using GD.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools.Gdd
{
    /// <summary>The pictures of the design document (design/renders/gdd/, task gdd-redo): every game screen as built today, drawn by the editor at 1920 x 1080 (the phone one at 2340 x 1080) with the GUI at the
    /// desktop's real size (data/graphics.json). Run with graphics (not <c>tools/unity.js run</c>): the editor binary with <c>-batchmode -executeMethod GD.EditorTools.Gdd.GddShots.All</c> → out/unity/gdd/*.png.
    /// Its own staging: the start, the fight, Fit, the garage; the other screens run their own feature's shot (the Trade, Lab, Map, Missions, Settings and Achievements shots) and are copied here under the document's names.</summary>
    public static class GddShots
    {
        const string Out = "../out/unity/gdd/";

        public static void All()
        {
            ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            LookShot.Warm(cam);
            Directory.CreateDirectory(Path.GetFullPath(Out));
            var g = GraphicsTuning.Of(GameData.Load());
            UiScale.Use(g.DesktopUi, g.UiSmall, g.UiLarge);   // the GUI as a desktop player has it
            try { Run(root, cam); }
            finally { UiScale.Use(1f, 1f, 1f); }
        }

        static void Run(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            HudShot.Crisp(() =>
            {
                Flight(root, cam, hud);
                Fit(root, cam, hud);
                Garage(root, cam, hud);
                Fight(root, cam, hud);
            });
            Existing(root, cam);
            foreach (var (from, to) in new[] { ("lab-room", "lab"), ("map-system", "map-system"), ("map-galaxy", "map-galaxy"), ("map-universe", "map-universe"), ("trade-sell", "trade"),
                                               ("missions", "missions"), ("settings-graphics", "settings"), ("achievements", "achievements"), ("settings-account", "account") })
                File.Copy(Path.GetFullPath($"../out/unity/{from}.png"), Path.GetFullPath(Out + to + ".png"), true);
        }

        /// <summary>The shots other features own, run by their names (the GUI scale stays as set here; Settings puts it back at the end).</summary>
        static void Existing(GameRoot root, Camera cam)
        {
            var g = GraphicsTuning.Of(GameData.Load());
            foreach (var name in new[] { "GD.Features.Trade.Editor.TradeShot", "GD.Features.Lab.Editor.LabShot", "GD.Features.Map.Editor.MapShot", "GD.Features.Missions.Editor.MissionsShot",
                                         "GD.Features.Settings.Editor.SettingsShot", "GD.Features.Achievements.Editor.AchievementsShot" })
            {
                var m = TypeCache.GetMethodsWithAttribute<SnapshotShotAttribute>().FirstOrDefault(x => x.DeclaringType.FullName == name);
                if (m == null) { Debug.LogError("GddShots: no shot " + name); continue; }
                FreePictures();
                m.Invoke(null, new object[] { root, cam });
                UiScale.Use(g.DesktopUi, g.UiSmall, g.UiLarge);
            }
        }

        static Vec2 Station(HudView hud, Simulation sim)
        {
            var marks = new List<MapMark>();
            hud.Slots.CollectMarks(sim, 1, marks);
            foreach (var m in marks) if (m.Kind == MapKind.Station) return m.Pos;
            return Vec2.Zero;
        }

        static void Put(GameRoot root, Vec2 at)
        {
            root.Driver.Sim.World.Bodies.Get(1) = Body.At(at);
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }

        static void Flight(GameRoot root, Camera cam, HudView hud)
        {
            var sim = root.Driver.Sim;
            var station = Station(hud, sim);
            Object.FindAnyObjectByType<GameCamera>().SetZoom(1f);
            Put(root, station + new Vec2(-46, 6));   // beside the station's panels: docked, so Trade and Garage show
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/flight");
            Put(root, station + new Vec2(-46, 19));   // further north than the desktop one: no crew ship or name tag lands under the phone GUI's bigger panels and text
            HudShot.Take(root, cam, hud, 2340, 1080, true, "gdd/hud-phone");
        }

        /// <summary>The Max Fighter (the biggest grid, two decks, sixteen laser slots) fitted: deck 1 with modules of three marks, then the hull with its guns and thrusters.</summary>
        static void Fit(GameRoot root, Camera cam, HudView hud)
        {
            var sim = root.Driver.Sim;
            var stock = Locker.Of(sim.World, 1).Items;
            var was = sim.World.Ships.Get(1).Class;
            sim.World.Ships.Get(1).Class = "maxf";
            root.Driver.Step(2);
            Put(root, Vec2.Zero);
            // cell = row * 4 + column on deck 1 (4 x 7); a mark 2 module is 1 x 2, a mark 3 module 2 x 2
            var plan = new (string module, int mark, int cell)[]
            {
                ("shield", 3, 0), ("shield", 2, 2), ("generator", 2, 3), ("generator", 3, 8), ("cargo", 2, 10), ("cargo", 2, 11),
                ("repair", 1, 16), ("pickup", 1, 17), ("shield", 1, 18), ("generator", 1, 19), ("cargo", 3, 20), ("repair", 1, 22), ("cargo", 1, 23),
                ("laser", 1, 60), ("laser", 1, 61), ("laser", 1, 62), ("laser", 1, 63), ("heavy", 1, 64), ("heavy", 1, 65), ("heavy", 1, 66), ("heavy", 1, 67),
                ("laser", 1, 68), ("laser", 1, 69), ("laser", 1, 70), ("laser", 1, 71), ("heavy", 1, 72), ("heavy", 1, 73), ("heavy", 1, 74), ("heavy", 1, 75),
                ("thruster", 1, 56), ("thruster", 1, 57), ("thruster", 1, 58), ("thruster", 1, 59),
            };
            foreach (var (module, mark, cell) in plan)
            {
                stock.Add(module, mark, 1);
                sim.Send(new Command($"fit.place:{module}:{mark}", 1, new Vec2(cell, 0)));
            }
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            FreePictures();
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/fit", h => ScreenRemote.Open("Fit", -1f, "Deck-1"));
            hud.Close();
            FreePictures();
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/fit-hull", h => ScreenRemote.Open("Fit", -1f, "Hull"));
            hud.Close();
            FreePictures();
            sim.World.Ships.Get(1).Class = was;
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
        }

        /// <summary>The Mining Office at the station with 20 000 lode: a class for sale, every class drawn in the strip.</summary>
        static void Garage(GameRoot root, Camera cam, HudView hud)
        {
            var sim = root.Driver.Sim;
            Put(root, Station(hud, sim));
            sim.Send(new Command("debug.lode", 1, new Vec2(20000, 0)));
            root.Driver.Step(2);
            FreePictures();
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/garage", h =>
            {
                ScreenRemote.Open("Garage", -1f, "micro");
                var screen = h.FrameRoot.GetComponentsInChildren<MonoBehaviour>(true).First(c => c.GetType().Name == "GarageScreen");
                var next = screen.GetType().GetMethod("Next", BindingFlags.NonPublic | BindingFlags.Instance);
                for (var i = 0; i < 12; i++) next.Invoke(screen, null);   // the editor runs no Update: the pictures of the classes are drawn here, a few per pass
            });
            hud.Close();
            FreePictures();
        }

        /// <summary>The player's beam on a crew ship's shield (flight-fight) and then on its hull (flight-fight-hull, not in the document); the crew has turned angry, so its own beam is on the player's shield.</summary>
        static void Fight(GameRoot root, Camera cam, HudView hud)
        {
            var sim = root.Driver.Sim;
            var view = Object.FindAnyObjectByType<GameCamera>();
            var fighters = sim.World.Find<Fighter>();
            root.Driver.Step(30);   // the crews come in after the first ticks
            var crew = 0;
            for (var id = sim.World.NextId - 1; id >= 1 && crew == 0; id--)
                if (sim.World.Alive(id) && fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Find<Wreck>().Has(id)) crew = id;
            if (crew == 0) { Debug.LogError("GddShots: no crew ship to fight"); return; }
            var home = Vec2.Zero;
            var spot = new Vec2(10f, -4f);
            void Hold() { sim.World.Bodies.Get(crew) = Body.At(spot); sim.World.Bodies.Get(1) = Body.At(home); }
            void Tick(int n) { for (var i = 0; i < n; i++) { Hold(); root.Driver.Step(1); Hold(); Snapshot.DrawAll(root); } }
            Put(root, home);
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Heal, 1));
            fighters.Get(crew).Hp = fighters.Get(crew).HpMax; fighters.Get(crew).Shield = fighters.Get(crew).ShieldMax;
            view.SetZoom(0.6f);
            HudShot.Focus = SimSpace.ToWorld((home + spot) * 0.5f);
            Tick(2);
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Focus, crew));
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, crew));
            Tick(9);
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/flight-fight");   // both shields lit by the beams, the crew ship marked
            fighters.Get(crew).Shield = 0;   // and the hull: the beam burns it
            fighters.Get(crew).ShieldDown = 1000;
            Tick(17);
            HudShot.Take(root, cam, hud, 1920, 1080, false, "gdd/flight-fight-hull");
            HudShot.Focus = null;
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, crew));
            view.SetZoom(1f);
            Tick(2);
            sim.World.Bodies.Get(1) = Body.At(new Vec2(0f, 900f));   // away for longer than the crew forgets, then home with a whole ship
            root.Driver.Step(12 * 30);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            sim.Send(new Command(GD.Features.Combat.Sim.Combat.Heal, 1));
            root.Driver.Step(2);
        }

        /// <summary>Lets go of the ship pictures a screen left behind (an editor scene runs no OnDestroy, so a closed screen keeps its layer); call it with no screen open.</summary>
        static void FreePictures()
        {
            var owners = (ShipPicture[])typeof(ShipPicture).GetField("Owners", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            foreach (var o in owners.ToArray()) o?.Dispose();
        }
    }
}
