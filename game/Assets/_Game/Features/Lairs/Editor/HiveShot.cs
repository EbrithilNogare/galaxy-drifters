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
    /// <summary>The Hive in pictures (out/unity/hive-*.png): shut, its mouth opens, it breathes in (from the edge of the guns, a phone too, and with the ship in the circle), and the bite.</summary>
    public static class HiveShot
    {
        [SnapshotShot(238)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var shape = Ships.Find(GameData.Load(), "maxf").Shape;
            var save = new SaveData { System = "hollow", Flying = "maxf", X = 330f, Y = 200f, Level = 38, Xp = 260000 };
            save.Ships.Add(new OwnedShip { Id = "maxf", Hp = 3000 });
            var setup = new Core.Sim.ShipSetup { Ship = "maxf" };
            setup.Fitting.Add(new Placed("thruster", 1, shape.Inner));
            for (int l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("laser", 1, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("laser", 1, shape.Outer)); save.Stock.Add(new Stocked("thruster", 1, 1));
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
            for (int id = 1; id < world.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "hive") nest = id;
            if (!hud || nest == 0) { Debug.LogError("Snapshot: no HUD or no lair in the Hollow"); return; }
            var middle = lairs.Get(nest).At;

            var loud = 6f;
            void Hold(Vec2 off, float seconds)
            {
                for (int i = 0; i < seconds * Simulation.TickRate; i++)
                {
                    world.Bodies.Set(1, new Body { Pos = middle + off, Vel = new Vec2(0f, loud) });
                    ref var f = ref world.Find<Fighter>().Get(1); f.Hp = f.HpMax;
                    root.Driver.Step(1);
                }
                Snapshot.DrawAll(root);
                world.Bodies.Set(1, Body.At(middle + off)); root.Driver.Step(1);
                Snapshot.DrawAll(root);
                eye.LookAt(root.Bodies.Of(1).position);
            }

            void To(MawPhase phase, Vec2 off, float more)
            {
                for (var k = 0; k < 900 && lairs.Get(nest).Mouth != phase; k++) Hold(off, 1.5f / Simulation.TickRate);
                Hold(off, more);
            }

            HudShot.Crisp(() =>
            {
                Hold(new Vec2(-6f, -26f), 3f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hive-shut");
                To(MawPhase.Opens, new Vec2(-8f, -30f), 1.6f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hive-opens");
                To(MawPhase.Breathes, new Vec2(-10f, -33f), 1.5f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hive-breathes");
                HudShot.Take(root, cam, hud, 1334, 750, true, "hive-breathes-phone");
                Hold(new Vec2(-4f, -15f), 1f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hive-near");
                To(MawPhase.Shut, new Vec2(-4f, -15f), .15f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hive-bites");
            });
        }
    }
}
