using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The named bounties in pictures (out/unity/bounty-*.png): the Wanted board at a Krett station (open, from a level, taken, won), a taken bounty on the Active tab, on the HUD, and each of the five ships with its
    /// escort where it flies; the screens on a desktop and a phone (844 x 390).</summary>
    public static class MissionsBountyShot
    {
        static GameRoot root;
        static Camera cam;
        static HudView hud;

        [SnapshotShot(240)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            HudShot.Crisp(() =>
            {
                Screens();
                Space();
            });
        }

        static bool Load(SaveData save)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) Debug.LogError("Snapshot: no HudView in the game");
            return hud;
        }

        static SaveData Pilot(string system, float x, float y, int xp = 300000)
        {
            var shape = Ships.Find(GameData.Load(), "bigs").Shape;
            var save = new SaveData { System = system, Flying = "bigs", X = x, Y = y, Xp = xp, Shield = 100000 };
            save.Ships.Add(new OwnedShip { Id = "bigs", Hp = 800 });
            var setup = new Core.Sim.ShipSetup { Ship = "bigs" };
            for (var e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 2, shape.Inner + e));
            for (var l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("heavy", 2, shape.Inner + shape.Engines + l));
            save.Stock.Add(new Stocked("thruster", 2, shape.Engines));
            save.Stock.Add(new Stocked("heavy", 2, shape.Outer));
            save.Setups.Add(setup);
            save.Lab.Done.AddRange(new[] { "krett", "wenna" });
            save.Missions.Done.AddRange(new[] { "night-shift", "past-mars", "copper" });
            return save;
        }

        static void Screens()
        {
            const float x = -310f, y = 45f;   // Flint Station (data/systems.json)
            if (!Load(Pilot("kilns", x, y))) return;
            Both("bounty-board", s => { s.Show(MissionsScreen.TabContracts); s.OpenBounty("shardback"); });
            Both("bounty-board-shut", s => s.Show(MissionsScreen.TabContracts));
            var sim = root.Driver.Sim;
            sim.Send(new Command(MissionsFeature.TakeOf("shardback"), 1));
            root.Driver.Step(2);
            Both("bounty-board-taken", s => { s.Show(MissionsScreen.TabContracts); s.OpenBounty("shardback"); });
            Both("bounty-active", s => s.Show(MissionsScreen.TabActive, MissionsFeature.BountyKey("shardback")));
            Both("bounty-told", s => { s.Show(MissionsScreen.TabActive, MissionsFeature.BountyKey("shardback")); s.Tell(true); });
            Both("bounty-hud", null);

            var full = Pilot("kilns", x, y);
            full.Bounties.Taken.AddRange(new[] { "shardback", "long-thread" });
            full.Bounties.Won.Add("debtor");
            full.Missions.Contracts.Add(new SavedJob("iron", 150, 40, 180, 0));
            full.Missions.Contracts.Add(new SavedJob("copper", 1250, 0, 3000, 1));
            full.Missions.Track = "b:long-thread";
            if (!Load(full)) return;
            Both("bounty-active-many", s => s.Show(MissionsScreen.TabActive, MissionsFeature.BountyKey("long-thread")));
            Both("bounty-hud-long", null);

            if (!Load(Pilot("kilns", x, y, 0))) return;
            Both("bounty-board-early", s => { s.Show(MissionsScreen.TabContracts); s.OpenBounty("shardback"); });
            var done = Pilot("kilns", x, y);
            done.Bounties.Won.Add("shardback");
            if (!Load(done)) return;
            Both("bounty-board-won", s => s.Show(MissionsScreen.TabContracts));
        }

        /// <summary>One picture on a desktop and one on a phone; <paramref name="pose"/> sets the Missions screen up (null: no screen, the flight's HUD).</summary>
        static void Both(string name, System.Action<MissionsScreen> pose)
        {
            void On(HudView h)
            {
                if (pose == null) { h.Close(); return; }
                h.Open(MissionsView.Screen);
                var screen = Object.FindAnyObjectByType<MissionsScreen>();
                pose(screen);
                screen.PoseTable(-1f);
            }
            HudShot.Take(root, cam, hud, 1920, 1080, false, name, On);
            HudShot.Take(root, cam, hud, 844, 390, true, name + "-phone", On);
            hud.Close();
        }

        static void Space()
        {
            if (!Load(new SaveData())) return;
            var all = new List<Bounty>(Bounties.Of(root.Driver.Sim));
            foreach (var b in all)
            {
                var save = Pilot(b.System, b.At.X, b.At.Y - 26f);
                save.Bounties.Taken.Add(b.Id);
                if (!Load(save)) return;
                var world = root.Driver.Sim.World;
                var boss = Enumerable.Range(1, world.NextId - 1).FirstOrDefault(id => world.Npcs.Has(id) && world.Npcs.Get(id).FoeId == b.Id);
                if (boss == 0) { Debug.LogError("Snapshot: no ship of the bounty " + b.Id); continue; }
                root.Driver.Step(45);
                Snapshot.DrawAll(root);
                var eye = Object.FindAnyObjectByType<GameCamera>();
                var at = world.Bodies.Get(boss).Pos;
                eye.LookAt(new Vector3((at.X + world.Bodies.Get(1).Pos.X) / 2f, root.Bodies.Of(boss).position.y, (at.Y + world.Bodies.Get(1).Pos.Y) / 2f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "bounty-space-" + b.Id);
                if (b.Id == "shardback") HudShot.Take(root, cam, hud, 844, 390, true, "bounty-space-shardback-phone");
            }
        }
    }
}
