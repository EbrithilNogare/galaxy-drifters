using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Lairs.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Lairs.Editor
{
    /// <summary>The Auditor in pictures (out/unity/auditor-*.png): his lair at first sight, a clerk that leaves him, the fight with his clerks round the ship (phones too) and the map with him on it.</summary>
    public static class AuditorShot
    {
        [SnapshotShot(236)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var shape = Ships.Find(GameData.Load(), "max").Shape;
            var save = new SaveData { System = "setik", Flying = "max", X = -200f, Y = 460f, Level = 30, Xp = 130000 };
            save.Ships.Add(new OwnedShip { Id = "max", Hp = 2400 });
            var setup = new Core.Sim.ShipSetup { Ship = "max" };
            for (int e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 1, shape.Inner + e));
            for (int l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("laser", 1, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("laser", 1, shape.Outer)); save.Stock.Add(new Stocked("thruster", 1, shape.Engines));
            save.Setups.Add(setup);
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var eye = Object.FindAnyObjectByType<GameCamera>();
            var world = root.Driver.Sim.World;
            var lairs = world.Find<Lair>();
            var nest = 0;
            for (int id = 1; id < world.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "auditor") nest = id;
            if (!hud || nest == 0) { Debug.LogError("Snapshot: no HUD or no lair in Setik"); return; }

            void Hold(Vec2 off, float seconds)   // that far from him
            {
                for (int i = 0; i < seconds * Simulation.TickRate; i++)
                {
                    world.Bodies.Set(1, Body.At(world.Bodies.Get(lairs.Get(nest).Boss).Pos + off));
                    ref var f = ref world.Find<Fighter>().Get(1); f.Hp = f.HpMax * .8f;
                    root.Driver.Step(1);
                }
                Snapshot.DrawAll(root); Snapshot.DrawAll(root);
                eye.LookAt(root.Bodies.Of(1).position);
            }

            HudShot.Crisp(() =>
            {
                Hold(new Vec2(36f, -8f), .3f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "auditor-sight");
                for (var k = 0; k < 600 && lairs.Get(nest).DronesOut == 0; k++) Hold(new Vec2(28f, -8f), 1.5f / Simulation.TickRate);
                Hold(new Vec2(28f, -8f), .3f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "auditor-clerk");
                Hold(new Vec2(28f, -8f), 22f);
                root.Driver.Sim.Send(new Command(Combat.Sim.Combat.Fire, lairs.Get(nest).Boss));
                Hold(new Vec2(28f, -8f), 1.5f);
                for (var k = 0; k < 60 && !world.Find<Fighter>().Get(1).Beaming; k++) Hold(new Vec2(28f, -8f), 1.5f / Simulation.TickRate);
                for (var k = 0; k < 8; k++) Hold(new Vec2(28f, -8f), 1.5f / Simulation.TickRate);   // the beams swell in over some frames
                HudShot.Take(root, cam, hud, 1920, 1080, false, "auditor-fight");
                HudShot.Take(root, cam, hud, 2340, 1080, true, "auditor-fight-phone");
                HudShot.Take(root, cam, hud, 844, 390, true, "auditor-fight-tight");
                Hold(new Vec2(4f, -40f), .5f);   // he is beyond the top edge of a phone: his name and bars wait at the edge
                HudShot.Take(root, cam, hud, 844, 390, true, "auditor-far-tight");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "auditor-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                HudShot.Take(root, cam, hud, 844, 390, true, "auditor-map-tight", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
            });
        }
    }
}
