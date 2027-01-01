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
    /// <summary>The Lance of a Wakeful hunter in pictures (docs/design/04-combat-death.md → The Lance): out/unity/lance-aims, lance-locks, lance-closes, lance-burns (.png, and -phone); a Wenna warship's on its thread: thread-aims, thread-locks, thread-snaps; a Tesk warship's counted shots: salvo-marks, salvo-bursts; a Krett scout's ram: ram-locks, ram-flies; an Oolm warship's cloud: cloud-lies, cloud-fills, cloud-goes; arrows toward hunters outside the picture: threats.</summary>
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
                sim.World.Destroy(wenna);
                var tesk = Foe(sim, "tesk_warship", here + new Vec2(24f, 9f));
                Step(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, tesk));
                Step(root, here, 5);
                var at = here;
                bool Third() => fighters.Get(tesk).SalvoTick > 0 && fighters.Get(tesk).Salvo.Left(2, fighters.Get(tesk).SalvoTick) is > 0f and < .93f;
                for (var i = 0; i < 600 && !Third(); i++) { if (fighters.Get(tesk).SalvoTick > 0 && fighters.Get(tesk).Salvo.Left(0, fighters.Get(tesk).SalvoTick) >= 0f) at += new Vec2(-.12f, -.2f); Step(root, at, 1, new Vec2(-2.4f, -4f)); }
                Both(root, cam, hud, "salvo-marks");
                for (var i = 0; i < 100 && fighters.Get(tesk).Salvo.Left(1, fighters.Get(tesk).SalvoTick) >= 0f; i++) { at += new Vec2(.2f, -.05f); Step(root, at, 1, new Vec2(4f, -1f)); }
                Step(root, at, 2);
                Both(root, cam, hud, "salvo-bursts");
                sim.World.Destroy(tesk);
                var krett = Foe(sim, "krett_scout", here + new Vec2(15f, 6f), "micro");
                Step(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, krett));
                Step(root, here, 5);
                for (var i = 0; i < 600 && fighters.Get(krett).LanceCharge < .45f; i++) Step(root, here, 1);
                Both(root, cam, hud, "ram-locks");
                var out_ = here + new Vec2(-3f, 7f);
                for (var i = 0; i < 100 && !fighters.Get(krett).Ramming; i++) Step(root, out_, 1);
                Step(root, out_, 9);
                Both(root, cam, hud, "ram-flies");
                sim.World.Destroy(krett);
                var oolm = Foe(sim, "oolm_warship", here + new Vec2(22f, 8f));
                Step(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, oolm));
                Step(root, here, 5);
                for (var i = 0; i < 600 && !(fighters.Get(oolm).SalvoTick > 0 && fighters.Get(oolm).Salvo.Left(0, fighters.Get(oolm).SalvoTick) is > 0f and < .6f); i++) Step(root, here, 1);
                Both(root, cam, hud, "cloud-lies");
                for (var i = 0; i < 200 && fighters.Get(oolm).Salvo.Cloud(fighters.Get(oolm).SalvoTick) is < 0f or > .7f; i++) Step(root, here + new Vec2(-3f, -2f), 1);
                Both(root, cam, hud, "cloud-fills");
                for (var i = 0; i < 200 && fighters.Get(oolm).Salvo.Cloud(fighters.Get(oolm).SalvoTick) > .12f; i++) Step(root, here + new Vec2(-6f, -10f), 1);
                Both(root, cam, hud, "cloud-goes");
                sim.World.Destroy(oolm);
                Step(root, here, 30);
                var around = new[] { Foe(sim, "bigs", here + new Vec2(20f, 68f)), Foe(sim, "wenna_scout", here + new Vec2(-5f, -44.7f), "micro"), Foe(sim, "krett_scout", here + new Vec2(-118f, 40f), "micro"), Foe(sim, "krett_scout", here + new Vec2(-121f, 46f), "micro") };
                Step(root, here, 1);
                var me = 0;
                for (int i = 1; i < sim.World.NextId && me == 0; i++) if (sim.World.Ships.Has(i)) me = i;
                foreach (var hunter in around)
                {
                    ref var f = ref fighters.Get(hunter);
                    f.Angry = f.Firing = true; f.Target = me;
                    ref var n = ref sim.World.Npcs.Get(hunter); n.Follow = me; n.Keep = (sim.World.Bodies.Get(hunter).Pos - here).Length;   // it stays where it is
                }
                for (var i = 0; i < 600 && !fighters.Get(around[1]).LanceAiming; i++) Step(root, here, 1);
                Both(root, cam, hud, "threats");
            });
        }

        /// <summary>One enemy of that kind there, at rest.</summary>
        static int Foe(Simulation sim, string foe, Vec2 at, string shipClass = "bigs")
        {
            var id = sim.World.Create();
            sim.World.Bodies.Set(id, Body.At(at));
            sim.World.Npcs.Set(id, new Npc { Class = shipClass, Foe = foe == shipClass ? null : foe });
            sim.World.Find<Pilot>().Set(id, new Pilot { Class = shipClass, Kind = CastKind.Crew, Member = -1, Heading = Heading.North, PrevHeading = Heading.North, Target = at, Wait = 100000 });
            return id;
        }

        static void Both(GameRoot root, Camera cam, HudView hud, string name)
        {
            Snapshot.DrawAll(root);
            HudShot.Take(root, cam, hud, 1920, 1080, false, name);
            HudShot.Take(root, cam, hud, 2340, 1080, true, name + "-phone");
        }

        /// <summary>The player's ship stands there, whole.</summary>
        static void Step(GameRoot root, Vec2 here, int ticks, Vec2 flying = default)
        {
            var sim = root.Driver.Sim;
            for (var i = 0; i < ticks; i++)
            {
                for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Ships.Has(id)) { sim.World.Bodies.Get(id) = Body.At(here); sim.World.Bodies.Get(id).Vel = flying; sim.Send(new Command(Sim.Combat.Heal, id)); }
                root.Driver.Step(1);
            }
        }
    }
}
