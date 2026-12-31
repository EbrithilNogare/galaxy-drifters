using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>Uloh in pictures (out/unity/uloh-*.png): the Umbra harbour, the map, the voice, what they hear of a drifting and of a flying ship, their horns (a phone too), and the circle in which the harbour listens.</summary>
    public static class UlohShot
    {
        [SnapshotShot(231)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, Kitted(new SaveData { System = "uloh", Level = 40, Xp = 220000, Missions = new MissionsSave { Track = "m", Done = new List<string> { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "home-aurelite", "three-four", "slowly-wehla", "burn", "map-wrecks", "out-dark", "lights-off", "tesk-ledger" } } }));
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Uloh has no HudView"); return; }
            var sim = root.Driver.Sim;
            HudShot.Crisp(() =>
            {
                Stay(root, StarSystem.Find(GameData.Load(), "uloh").Stations[0].At + new Vec2(0f, -14f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-harbour");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                var one = 0;
                for (int id = 2; id < sim.World.NextId && one == 0; id++) if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "umbra_scout") one = id;
                Stay(root, new Vec2(40f, 104f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-voice");
                var war = 0;
                for (int id = 2; id < sim.World.NextId && war == 0; id++) if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "umbra_warship") war = id;
                var here = new Vec2(300f, -500f);
                Beside(root, here, 0f, (one, new Vec2(15f, 9f)), (war, new Vec2(-17f, 9f)));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-quiet");
                Beside(root, here, .5f, (one, new Vec2(15f, 9f)), (war, new Vec2(-17f, 9f)));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-heard");
                for (var k = 0; k < 90 && !sim.World.Find<GD.Features.Combat.Sim.Fighter>().Get(war).Beaming; k++) Beside(root, here, .5f, (one, new Vec2(13f, 8f)), (war, new Vec2(-14f, 9f)));
                for (var k = 0; k < 4; k++) Beside(root, here, .5f, (one, new Vec2(13f, 8f)), (war, new Vec2(-14f, 9f)));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-horns");
                HudShot.Take(root, cam, hud, 1334, 750, true, "uloh-horns-phone");
                root.Driver.Sim.World.Bodies.Set(one, Body.At(new Vec2(-600f, 600f)));
                sim.World.Find<GD.Features.Missions.Sim.Orders>().Get(1).SideDone.Add("voice-dark");   // with the price paid, the harbour's mission opens beside the story
                sim.World.Find<GD.Features.Missions.Sim.Orders>().Get(1).MainDone.AddRange(new[] { "to-keep-the-relay", "tesk-price" });
                Stay(root, new Vec2(-70f, -50f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "uloh-listen");
            });
        }

        /// <summary>The ship and others held in their places, its own speed that share of the usual.</summary>
        static void Beside(GameRoot root, Vec2 at, float throttle, params (int id, Vec2 off)[] others)
        {
            var world = root.Driver.Sim.World;
            for (int i = 0; i < 3; i++)
            {
                world.Bodies.Set(1, new Body { Pos = at, Vel = new Vec2(0f, Ships.Cells(world.Stats.Get(1).Speed) * throttle) });
                foreach (var (id, off) in others) { world.Bodies.Set(id, Body.At(at + off)); }
                root.Driver.Step(1);
            }
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }

        /// <summary>The start kit fitted: a bare save has a ship without an engine.</summary>
        static SaveData Kitted(SaveData save)
        {
            var kit = StartKit.Of(GameData.Load());
            save.Flying = kit.Ship; save.Ships[0].Id = kit.Ship;
            foreach (var (module, mark, count) in kit.Modules) save.Stock.Add(new Stocked(module, mark, count));
            save.Setups.Add(new GD.Core.Sim.ShipSetup { Ship = kit.Ship, Fitting = new List<Placed>(kit.Fitting) });
            return save;
        }

        /// <summary>Steps with the ship held in its place.</summary>
        static void Stay(GameRoot root, Vec2 at, int ticks)
        {
            for (int i = 0; i < ticks; i++) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }
            Snapshot.DrawAll(root);
            for (int i = 0; i < 8; i++) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
