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
    /// <summary>The two Krett modules in pictures (out/unity/krett-*.png), at Splinter Station in Trikk: two Prism Plates (one turned) and two Shard Lasers in a Mili on the Fit screen, both in the shop, and the beam that splits between two scouts.</summary>
    public static class KrettModulesShot
    {
        [SnapshotShot(214)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "trikk", X = 75, Y = 305, Xp = 220000, Level = 40, Lode = 400000, Flying = "mili" };
            save.Lab.Done.Add("krett");
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var (id, mark, n) in new[] { ("prism", 3, 2), ("shard", 3, 2), ("thruster", 1, 1), ("cargo", 1, 2) }) save.Stock.Add(new Stocked(id, mark, n));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("prism", 3, 0), new Placed("prism", 3, 1, true), new Placed("cargo", 1, 6), new Placed("thruster", 1, 9), new Placed("shard", 3, 10), new Placed("shard", 3, 11) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var scouts = new List<int>();
            for (int id = 2; id < sim.World.NextId && scouts.Count < 3; id++) if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_scout") scouts.Add(id);
            if (!hud || scouts.Count < 3) { Debug.LogError("Snapshot: no HUD or no scouts in Trikk"); return; }
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "krett-fit", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                HudShot.Take(root, cam, hud, 1334, 750, true, "krett-fit-phone", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "krett-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "krett-shop-prism", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-1"));
                hud.Close();
                Hold(root, scouts, 3);
                sim.Send(new Command(Sim.Combat.Fire, scouts[0]));
                Hold(root, scouts, 40);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "krett-split");
            });
        }

        /// <summary>Steps with the ship and the scouts held in their places, all whole.</summary>
        static void Hold(GameRoot root, List<int> scouts, int ticks)
        {
            var world = root.Driver.Sim.World;
            void One()
            {
                world.Bodies.Set(1, Body.At(new Vec2(-150f, 180f)));
                world.Bodies.Set(scouts[0], Body.At(new Vec2(-133f, 184f)));
                world.Bodies.Set(scouts[1], Body.At(new Vec2(-127f, 173f)));
                world.Bodies.Set(scouts[2], Body.At(new Vec2(-124f, 190f)));
                world.Npcs.Get(scouts[2]).Foe = world.Npcs.Get(scouts[0]).Foe;
                foreach (var id in scouts) if (world.Find<Fighter>().Has(id)) { ref var f = ref world.Find<Fighter>().Get(id); f.Angry = true; f.Target = 1; }
                foreach (var id in new[] { 1, scouts[0], scouts[1], scouts[2] }) if (world.Find<Fighter>().Has(id)) { ref var f = ref world.Find<Fighter>().Get(id); f.Hp = f.HpMax; }
                root.Driver.Step(1);
            }
            for (int i = 0; i < ticks; i++) One();
            Snapshot.DrawAll(root);
            for (int i = 0; i < 8; i++) One();
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
