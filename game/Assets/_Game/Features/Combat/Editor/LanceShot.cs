using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The Lance of a Wakeful hunter in pictures (docs/design/04-combat-death.md → The Lance): out/unity/lance-aims, lance-locks, lance-closes, lance-burns (.png, and -phone); a Wenna warship's on its thread: thread-aims, thread-locks, thread-snaps.</summary>
    public static class LanceShot
    {
        [SnapshotShot(211)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "sieve" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var here = new Vec2(150f, -250f);
            var id = Foe(sim, "bigs", here + new Vec2(20f, 9f));
            HudShot.Crisp(() =>
            {
                Step(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, id));
                Step(root, here, 5);
                var fighters = sim.World.Find<Fighter>();
                for (var i = 0; i < 600 && !fighters.Get(id).LanceAiming; i++) Step(root, here, 1);
                Step(root, here, 10);
                Both(root, cam, hud, "lance-aims");
                while (!fighters.Get(id).LanceLocked) Step(root, here, 1);
                Step(root, here, 4);
                Both(root, cam, hud, "lance-locks");
                while (fighters.Get(id).LanceCharge < .7f) Step(root, here, 1);
                Both(root, cam, hud, "lance-closes");
                while (fighters.Get(id).LanceLocked) Step(root, here, 1);
                Step(root, here + new Vec2(-5f, 9f), 2);
                Both(root, cam, hud, "lance-burns");
                sim.World.Destroy(id);
                var wenna = Foe(sim, "wenna_warship", here + new Vec2(31f, 11f));
                Step(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, wenna));
                Step(root, here, 5);
                for (var i = 0; i < 600 && !fighters.Get(wenna).LanceAiming; i++) Step(root, here, 1);
                Step(root, here, 10);
                Both(root, cam, hud, "thread-aims");
                while (fighters.Get(wenna).LanceCharge < .3f) Step(root, here, 1);
                Both(root, cam, hud, "thread-locks");
                fighters.Get(wenna).Shield = 0f;
                Step(root, here, 4);
                Both(root, cam, hud, "thread-snaps");
            });
        }

        /// <summary>One big enemy of that kind there, at rest.</summary>
        static int Foe(Simulation sim, string foe, Vec2 at)
        {
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(at));
            sim.World.Npcs.Set(id, new Npc { Class = "bigs", Foe = foe == "bigs" ? null : foe });
            sim.World.Find<Pilot>().Set(id, new Pilot { Class = "bigs", Kind = CastKind.Crew, Member = -1, Heading = Heading.North, PrevHeading = Heading.North, Target = at, Wait = 100000 });
            return id;
        }

        static void Both(GameRoot root, Camera cam, HudView hud, string name)
        {
            Snapshot.DrawAll(root);
            HudShot.Take(root, cam, hud, 1920, 1080, false, name);
            HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone");
        }

        /// <summary>The player's ship stands there, whole.</summary>
        static void Step(GameRoot root, Vec2 here, int ticks)
        {
            var sim = root.Driver.Sim;
            for (var i = 0; i < ticks; i++)
            {
                for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Ships.Has(id)) { sim.World.Bodies.Get(id) = Body.At(here); sim.Send(new Command(Sim.Combat.Heal, id)); }
                root.Driver.Step(1);
            }
        }
    }
}
