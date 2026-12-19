using System;
using System.Reflection;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.Features.Sol.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The Wakeful pictures (decisions 2026-12-19: the Wakeful fly their class's own model in red): the raider, the big raider and the leader close up in the Wakeful paint, each beside a friendly pilot of the same class
    /// where the game has one (out/unity/wakeful-mili.png, wakeful-bigs.png, wakeful-maxf.png), and a fight with a kiter at the default zoom in the Narrows (wakeful-fight.png).
    /// Not part of <c>node tools/unity.js shot</c> (it needs the Narrows and a posed world): run it with the editor and graphics, <c>-executeMethod GD.EditorTools.WakefulShot.Run</c>.</summary>
    public static class WakefulShot
    {
        public static void Run()
        {
            try { Pictures(); }
            catch (Exception e) { Debug.LogError("WakefulShot: " + e); }   // one failed picture must not strand the project's lock file
        }

        static void Pictures()
        {
            ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new SaveData { System = "narrows", X = 0, Y = 0 });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            LookShot.Warm(cam);
            var sim = root.Driver.Sim;
            var view = UnityEngine.Object.FindAnyObjectByType<GameCamera>();

            int kiter = Enemy(sim, "kiter"), bigs = Enemy(sim, "bigs"), friend = Friend(sim, "mili");
            var stand = new Vec2(-40f, -80f);
            Pose(sim, 1, stand + new Vec2(0f, 40f));   // the player's ship out of the picture
            Pose(sim, kiter, stand + new Vec2(-5.5f, 0f)); Pose(sim, friend, stand + new Vec2(5.5f, 0f));
            Frame(root, cam, view, "wakeful-mili", stand, view.ZoomMin * 2.4f);
            Pose(sim, kiter, stand + new Vec2(0f, 90f)); Pose(sim, friend, stand + new Vec2(0f, 100f));
            Pose(sim, bigs, stand);
            Frame(root, cam, view, "wakeful-bigs", stand, view.ZoomMin * 2.4f);
            Pose(sim, bigs, stand + new Vec2(0f, 110f));
            var leader = Spawn(sim, "maxf", CastKind.Crew, false, stand + new Vec2(-8.5f, 0f));
            var ally = Spawn(sim, "maxf", CastKind.Pilot, true, stand + new Vec2(8.5f, 0f));
            Frame(root, cam, view, "wakeful-maxf", stand, view.ZoomMin * 3.4f);
            sim.World.Destroy(leader); sim.World.Destroy(ally);
            Pose(sim, bigs, new Vec2(-700f, -500f)); Pose(sim, friend, new Vec2(700f, -500f));   // out of the fight
            root.Driver.Step(1);
            Fight(root, cam, view, kiter);
        }

        static int Enemy(Simulation sim, string foe)
        {
            for (int id = 2; id < sim.World.NextId; id++)
                if (sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Npcs.Get(id).Friendly && sim.World.Npcs.Get(id).FoeId == foe) return id;
            throw new InvalidOperationException("no " + foe + " in the Narrows");
        }

        static int Friend(Simulation sim, string cls)
        {
            var pilots = sim.World.Find<Pilot>();
            for (int id = 2; id < sim.World.NextId; id++)
                if (pilots.Has(id) && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).Friendly && sim.World.Npcs.Get(id).Class == cls && pilots.Get(id).Kind == CastKind.Pilot) return id;
            throw new InvalidOperationException("no friendly " + cls);
        }

        /// <summary>A ship standing still at a point with its nose to the east, as the pictures want it.</summary>
        static void Pose(Simulation sim, int id, Vec2 at)
        {
            sim.World.Bodies.Set(id, Body.At(at));
            var pilots = sim.World.Find<Pilot>();
            if (!pilots.Has(id)) return;
            ref var p = ref pilots.Get(id);
            p.Heading = p.PrevHeading = 0f; p.Wait = 100000; p.Target = at; p.Far = false; p.Mode = Pilot.Wander;
        }

        static int Spawn(Simulation sim, string cls, CastKind kind, bool friendly, Vec2 at)
        {
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(at));
            sim.World.Find<Pilot>().Set(id, new Pilot { Class = cls, Kind = kind, Home = 0, Member = -1, Slot = 900 + id, Wait = 100000, Target = at, Seed = 1 });
            sim.World.Npcs.Set(id, new Npc { Class = cls, Friendly = friendly, Name = friendly ? "Hana" : null, Level = friendly ? 7 : 0 });
            return id;
        }

        static void Frame(GameRoot root, Camera cam, GameCamera view, string name, Vec2 look, float zoom)
        {
            root.Driver.Step(1);   // the new ships get their models
            LookShot.Frame(root, cam, zoom, name, look, Vec2.Zero);
        }

        static void Fight(GameRoot root, Camera cam, GameCamera view, int kiter)
        {
            var sim = root.Driver.Sim;
            var at = sim.World.Bodies.Get(kiter).Pos;
            sim.World.Bodies.Get(1) = Body.At(at + new Vec2(-14f, 0f));
            sim.Send(new Command("combat.focus", kiter));
            sim.Send(new Command("combat.fire", kiter));
            for (int i = 0; i < 4 * Simulation.TickRate; i++) { sim.Step(); if (i % 30 == 0) sim.Send(new Command("debug.heal", 1)); }
            var player = sim.World.Bodies.Get(1).Pos;
            var other = sim.World.Bodies.Get(kiter).Pos;
            Debug.Log($"WakefulShot: the kiter is {(other - player).Length:0.0} cells from the player after 4 s");
            LookShot.Frame(root, cam, 1f, "wakeful-fight", (player + other) * 0.5f, Vec2.Zero);
            for (int k = 1; k <= 3; k++)
            {
                for (int i = 0; i < 12; i++) sim.Step();
                LookShot.Frame(root, cam, 1f, "wakeful-fight-" + k, (sim.World.Bodies.Get(1).Pos + sim.World.Bodies.Get(kiter).Pos) * 0.5f, Vec2.Zero);
            }
        }
    }
}
