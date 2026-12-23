using System.Collections.Generic;
using System.Linq;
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
    /// <summary>The Wenna in the Kilns in pictures (out/unity/wenna-*.png): a web round its rich rocks with the snipers calm, a sniper's silk whole, half torn and gone under fire, the warship, and the web on a phone.</summary>
    public static class WennaShot
    {
        [SnapshotShot(218)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var shape = Ships.Find(GameData.Load(), "mids").Shape;
            var save = new SaveData { System = "kilns", Flying = "mids", X = -350f, Y = 120f, Level = 20, Xp = 60000 };
            save.Ships.Add(new OwnedShip { Id = "mids", Hp = 400 });
            var setup = new Core.Sim.ShipSetup { Ship = "mids" };
            setup.Fitting.Add(new Placed("thruster", 1, shape.Inner));
            setup.Fitting.Add(new Placed("laser", 1, shape.Inner + shape.Engines));
            save.Stock.Add(new Stocked("laser", 1, 1)); save.Stock.Add(new Stocked("thruster", 1, 1));
            save.Setups.Add(setup);
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            var world = root.Driver.Sim.World;
            List<int> Of(string foe) => Enumerable.Range(1, world.NextId - 1).Where(id => world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == foe).ToList();
            var snipers = Of("wenna_scout"); var ship = Of("wenna_warship");
            if (!hud || snipers.Count < 3 || ship.Count == 0) { Debug.LogError("Snapshot: no HUD or no Wenna in the Kilns"); return; }

            void Hold(Vec2 me, (int id, Vec2 at)[] them, int ticks, float silk = -1f)
            {
                void One()
                {
                    world.Bodies.Set(1, Body.At(me));
                    foreach (var (id, at) in them) { world.Bodies.Set(id, Body.At(at)); ref var f = ref world.Find<Fighter>().Get(id); f.Hp = f.HpMax; if (silk >= 0f) f.Shield = f.ShieldMax * silk; }
                    ref var p = ref world.Find<Fighter>().Get(1); p.Hp = p.HpMax;
                    root.Driver.Step(1);
                }
                for (int i = 0; i < ticks; i++) One();
                Snapshot.DrawAll(root);
                for (int i = 0; i < 8; i++) One();
                Snapshot.DrawAll(root);
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
            }

            HudShot.Crisp(() =>
            {
                var web = new Vec2(250f, -230f);
                var calm = new[] { (snipers[0], web + new Vec2(-14f, 12f)), (snipers[1], web + new Vec2(15f, 8f)), (snipers[2], web + new Vec2(4f, -16f)) };
                Hold(web + new Vec2(0f, 4f), calm, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wenna-web");
                HudShot.Take(root, cam, hud, 1334, 750, true, "wenna-web-phone");
                var open = new Vec2(-60f, -330f);
                var near = new[] { (snipers[0], open + new Vec2(11f, 5f)), (ship[0], open + new Vec2(-16f, 4f)), (snipers[1], open + new Vec2(3f, 13f)) };
                Hold(open, near, 3, 1f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wenna-silk");
                root.Driver.Sim.Send(new Command(Sim.Combat.Fire, snipers[0]));
                Hold(open, near, 12, .5f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wenna-torn");
                Hold(open, near, 25, 0f);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wenna-bare");
            });
        }
    }
}
