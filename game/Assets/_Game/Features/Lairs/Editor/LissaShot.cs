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
    /// <summary>Lissa in pictures (out/unity/lissa-*.png): in her silk with the threads running out, beside a spinner (a phone too), her silk torn, and new spinners running out.</summary>
    public static class LissaShot
    {
        [SnapshotShot(222)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var shape = Ships.Find(GameData.Load(), "mids").Shape;
            var save = new SaveData { System = "wehla", Flying = "mids", X = 290f, Y = 130f, Level = 30, Xp = 130000 };
            save.Ships.Add(new OwnedShip { Id = "mids", Hp = 400 });
            var setup = new Core.Sim.ShipSetup { Ship = "mids" };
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
            for (int id = 1; id < world.NextId; id++) if (lairs.Has(id) && lairs.Get(id).Id == "lissa") nest = id;
            if (!hud || nest == 0) { Debug.LogError("Snapshot: no HUD or no lair in Wehla"); return; }
            var middle = lairs.Get(nest).At;

            void Hold(Vec2 off, float seconds)
            {
                for (int i = 0; i < seconds * Simulation.TickRate; i++)
                {
                    world.Bodies.Set(1, Body.At(middle + off));
                    ref var f = ref world.Find<Fighter>().Get(1); f.Hp = f.HpMax * .8f;
                    root.Driver.Step(1);
                }
                Snapshot.DrawAll(root);
                world.Bodies.Set(1, Body.At(middle + off)); root.Driver.Step(1);
                Snapshot.DrawAll(root);
                eye.LookAt(root.Bodies.Of(1).position);
            }

            HudShot.Crisp(() =>
            {
                Hold(new Vec2(0f, 20f), 2f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lissa-silk");
                var first = world.Bodies.Get(lairs.Get(nest).Spires[0]).Pos;
                Hold((first - middle) * .8f, .1f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lissa-spinner");
                HudShot.Take(root, cam, hud, 1334, 750, true, "lissa-spinner-phone");
                foreach (var s in (int[])lairs.Get(nest).Spires.Clone()) world.Destroy(s);
                Hold(new Vec2(0f, 24f), .2f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lissa-torn");
                Hold(new Vec2(0f, 24f), 51f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lissa-spun");
            });
        }
    }
}
