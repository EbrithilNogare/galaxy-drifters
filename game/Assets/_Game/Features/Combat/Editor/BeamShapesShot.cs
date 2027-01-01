using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The shape of the beam by the level of the gun (out/unity/beam-shape-*.png): a Mid Speed with four lasers of level 1 to 4 burns a scout in Trikk, then level 4 as the strongest shot, then leech shots.</summary>
    public static class BeamShapesShot
    {
        static readonly string[] Names = { "1", "2", "3", "4", "4-strong", "leech" };

        [SnapshotShot(215)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            for (var n = 0; n < Names.Length; n++) One(Names[n], Mathf.Min(n + 1, 4));
        }

        static void One(string name, int level)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "trikk", X = -150, Y = 180, Xp = 220000, Level = 40, Lode = 400000, Flying = "mids" };
            save.Ships.Add(new OwnedShip { Id = "mids", Paint = "steel", Hp = 600 });
            var shape = Ships.Find(GameData.Load(), "mids").Shape;
            var fitting = new List<Placed>();
            for (var e = 0; e < shape.Engines; e++) fitting.Add(new Placed("thruster", 1, shape.Inner + e));
            for (var l = 0; l < shape.Outer; l++) fitting.Add(new Placed("laser", level, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("laser", level, shape.Outer));
            save.Stock.Add(new Stocked("thruster", 1, shape.Engines));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mids", Fitting = fitting });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var world = sim.World;
            var foe = 0;
            for (var id = 2; id < world.NextId && foe == 0; id++) if (world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == "krett_scout") foe = id;
            if (!hud || foe == 0) { Debug.LogError("Snapshot: no HUD or no scout in Trikk"); return; }
            void Hold(int ticks)
            {
                for (var i = 0; i < ticks; i++)
                {
                    world.Bodies.Set(1, Body.At(new Vec2(-150f, 180f)));
                    world.Bodies.Set(foe, Body.At(new Vec2(-133f, 184f)));
                    foreach (var id in new[] { 1, foe }) if (world.Find<Fighter>().Has(id)) { ref var f = ref world.Find<Fighter>().Get(id); f.Hp = f.HpMax; }
                    Load();
                    root.Driver.Step(1);
                }
                Load();
                Snapshot.DrawAll(root);
            }
            void Load()
            {
                if (name != Names[3] && level == 4) world.Find<GunLoad>().Set(1, name == "leech" ? new GunLoad { Next = 1f, Now = 1f, Leech = 1000, Share = .5f } : new GunLoad { Next = 3f, Now = 3f });
            }
            HudShot.Crisp(() =>
            {
                Hold(3);
                sim.Send(new Command(Sim.Combat.Fire, foe));
                Hold(40);
                for (var i = 0; i < 40 && !world.Find<Fighter>().Get(1).Beaming; i++) Hold(1);
                Hold(8);
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "beam-shape-" + name);
            });
        }
    }
}
