using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Hush.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Hush.Editor
{
    /// <summary>The Hollow in pictures for <c>node tools/unity.js shot</c> (out/unity/hollow-*.png): a dead star, its warning growing, the warning from afar, the ripples in the dark, the swarm drifting past a ship that lies still, the hunt, one that falls apart, hangs there and knits itself together, and the Map; phones too.</summary>
    public static class HushShot
    {
        static GameRoot root;
        static Camera cam;
        static HudView hud;
        static Simulation Sim => root.Driver.Sim;

        [SnapshotShot(236)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Open();
            if (!hud) { Debug.LogError("Snapshot: the game in the Hollow has no HudView"); return; }
            var plan = HushFeature.Of(GameData.Load(), "hollow");
            var star = plan.Stars[0].At;
            var beside = star + new Vec2(6f, -40f);
            HudShot.Crisp(() =>
            {
                Stay(beside, 3);
                Desk("hollow-star");
                Phone("hollow-star");
                Phase(HushPhase.Waking, .5f, plan);
                Stay(beside, 3);
                Desk("hollow-waking-half");
                Phase(HushPhase.Waking, .02f, plan);
                Stay(beside, 3);
                Desk("hollow-waking");
                Phone("hollow-waking");
                Stay(star + new Vec2(66f, -28f), 3);
                Desk("hollow-waking-far");
                Phase(HushPhase.Waking, .0005f, plan);
                Stay(beside, 7 * Simulation.TickRate);
                Desk("hollow-out");
                Stay(beside, 9 * Simulation.TickRate);
                Desk("hollow-passing");
                Phone("hollow-passing");
                var all = Members();
                var small = all[0]; var hulk = all[all.Count - 1];
                Far(all);
                Moving(beside, 3, (all[0], new Vec2(52f, 20f), new Vec2(-7f, -1f)), (all[1], new Vec2(-46f, 26f), new Vec2(4f, -6f)), (hulk, new Vec2(-58f, -20f), new Vec2(6f, 2f)));
                Desk("hollow-ripple");
                Phone("hollow-ripple");
                Far(all);
                Moving(beside, 3, (small, new Vec2(17f, 8f), new Vec2(-5f, 3f)), (hulk, new Vec2(-19f, 9f), new Vec2(5f, 2f)), (all[1], new Vec2(24f, -6f), new Vec2(-3f, 6f)));
                Desk("hollow-near");
                Phone("hollow-near");
                Sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, small));
                for (var k = 0; k < 150 && !(Fighting(small).Beaming && Fighting(hulk).Beaming && Fighting(1).Beaming); k++) { Fighting(small).Hp = Fighting(small).HpMax; Moving(beside, 1, (small, new Vec2(17f, 8f), default), (hulk, new Vec2(-19f, 9f), default)); }
                Desk("hollow-hunt");
                foreach (var (one, at, name) in new[] { (small, new Vec2(13f, 7f), "hollow-apart"), (hulk, new Vec2(-15f, 7f), "hollow-apart-hulk") })
                {
                    Far(all);
                    Sim.World.Npcs.Get(one).Apart = 0;
                    Moving(beside, 2, (one, at, default));
                    if (!Fighting(1).Firing || Fighting(1).Target != one) Sim.Send(new Command(GD.Features.Combat.Sim.Combat.Fire, one));   // a second press would stop the guns
                    Moving(beside, 2, (one, at, default));
                    Fighting(one).Hp = .01f;
                    for (var k = 0; k < 90 && Sim.World.Npcs.Get(one).Apart == 0; k++) { Far(all, one); Moving(beside, 1, (one, at, default)); }
                    foreach (var (seconds, part) in new[] { (.4f, "-1"), (2f, "-2"), (24f, "-3"), (36.2f, "-4"), (38.2f, "-5") })
                    {
                        var left = (int)((40f - seconds) * Simulation.TickRate);
                        while (Sim.World.Npcs.Get(one).Apart > left) { Far(all, one); Moving(beside, 1, (one, at, default)); if (Swarm().Phase == HushPhase.Out) Swarm().Left = 1000; }
                        Moving(beside, 1, (one, at, default));
                        Desk(name + part);
                        if (part == "-3") Phone(name + part);
                    }
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "hollow-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
            });
        }

        static void Desk(string name) => HudShot.Take(root, cam, hud, 1920, 1080, false, name);
        static void Phone(string name) { HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone"); HudShot.Take(root, cam, hud, 844, 390, true, name + "-tight"); }

        static ref HushSwarm Swarm()
        {
            var all = Sim.World.Find<HushSwarm>();
            var id = 1;
            while (!all.Has(id)) id++;
            return ref all.Get(id);
        }

        static ref Fighter Fighting(int id) => ref Sim.World.Find<Fighter>().Get(id);

        static List<int> Members()
        {
            var ids = new List<int>();
            foreach (var m in Swarm().Members) if (m != 0) ids.Add(m);
            return ids;
        }

        /// <summary>The star's clock put to a phase, that share of it left; the first star wakes.</summary>
        static void Phase(HushPhase phase, float left, HushPlan plan)
        {
            ref var s = ref Swarm();
            if (s.Phase == HushPhase.Calm) { s.Left = 1; root.Driver.Step(1); }
            Swarm().Star = 0; Swarm().Left = Mathf.Max(1, (int)(plan.WarnSeconds * left * Simulation.TickRate));
        }

        /// <summary>Everybody but one is far away and forgets the ship.</summary>
        static void Far(List<int> all, int but = 0)
        {
            for (var i = 0; i < all.Count; i++) if (all[i] != but && Sim.World.Alive(all[i])) Sim.World.Bodies.Set(all[i], Body.At(new Vec2(-700f, 60f * i)));
        }

        static void Stay(Vec2 at, int ticks) => Moving(at, ticks);

        /// <summary>Steps with the ship held in its place, whole, and others put beside it with a speed.</summary>
        static void Moving(Vec2 at, int ticks, params (int id, Vec2 off, Vec2 way)[] others)
        {
            for (var i = 0; i < ticks; i++)
            {
                Sim.World.Bodies.Set(1, Body.At(at));
                if (Sim.World.Find<Fighter>().Has(1)) { ref var me = ref Fighting(1); me.Hp = me.HpMax; }
                root.Driver.Step(1);
                foreach (var (id, off, way) in others) Sim.World.Bodies.Set(id, new Body { Pos = at + off, Prev = at + off, Vel = way });
                if (ticks < 10 || i % 30 == 0) { Snapshot.DrawAll(root); Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position); }
            }
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
            Snapshot.DrawAll(root);
        }

        /// <summary>A game in the Hollow with a Max, its slots full of level 3 lasers and thrusters.</summary>
        static void Open()
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var shape = Ships.Find(GameData.Load(), "max").Shape;
            var save = new SaveData { System = "hollow", Home = "narrows", Level = 40, Xp = 220000, Flying = "max", Shield = 100000 };
            save.Ships.Add(new OwnedShip { Id = "max", Hp = 100000 });
            var setup = new GD.Core.Sim.ShipSetup { Ship = "max", Fitting = new List<Placed>() };
            for (var e = 0; e < shape.Engines; e++) setup.Fitting.Add(new Placed("thruster", 3, shape.Inner + e, false));
            for (var l = 0; l < shape.Outer; l++) setup.Fitting.Add(new Placed("heavy", 3, shape.Inner + shape.Engines + l, false));
            save.Stock.Add(new Stocked("thruster", 3, shape.Engines)); save.Stock.Add(new Stocked("heavy", 3, shape.Outer));
            save.Setups.Add(setup);
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
        }
    }
}
