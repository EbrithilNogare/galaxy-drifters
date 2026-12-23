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
    /// <summary>The Web Spinner in pictures (out/unity/spinner-*.png): on the Fit screen of a Mili, in the shop of Skein Station, and its web round the ship with two Krett scouts held in it (a phone too).</summary>
    public static class WebSpinnerShot
    {
        [SnapshotShot(221)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Show("wehla");
            Show("trikk");
        }

        static void Show(string where)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = where, X = 290, Y = 130, Xp = 220000, Level = 40, Lode = 400000, Flying = "mili" };
            save.Lab.Done.Add("wenna");
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var (id, n) in new[] { ("spinner", 2), ("thruster", 1), ("silkcargo", 1) }) save.Stock.Add(new Stocked(id, id == "thruster" ? 1 : 3, n));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed("spinner", 3, 0), new Placed("silkcargo", 3, 3) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            if (!hud) { Debug.LogError("Snapshot: no HUD"); return; }
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                if (where == "wehla")
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "spinner-fit", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "spinner-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-0"));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "silkcargo-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-2"));
                    return;
                }
                var scouts = new List<int>();
                for (int id = 2; id < sim.World.NextId && scouts.Count < 2; id++) if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_scout") scouts.Add(id);
                if (scouts.Count < 2) { Debug.LogError("Snapshot: no scouts in Trikk"); return; }
                Hold(root, scouts, 20);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "spinner-web");
                HudShot.Take(root, cam, hud, 1334, 750, true, "spinner-web-phone");
            });
        }

        /// <summary>Steps with the ship and both scouts held in their places, all whole.</summary>
        static void Hold(GameRoot root, List<int> scouts, int ticks)
        {
            var world = root.Driver.Sim.World;
            void One()
            {
                world.Bodies.Set(1, Body.At(new Vec2(-150f, 180f)));
                world.Bodies.Set(scouts[0], Body.At(new Vec2(-133f, 184f)));
                world.Bodies.Set(scouts[1], Body.At(new Vec2(-127f, 173f)));
                foreach (var id in new[] { 1, scouts[0], scouts[1] }) if (world.Find<Fighter>().Has(id)) { ref var f = ref world.Find<Fighter>().Get(id); f.Hp = f.HpMax; }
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
