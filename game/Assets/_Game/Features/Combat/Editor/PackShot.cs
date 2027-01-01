using System.Collections.Generic;
using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>A Krett pack in pictures (docs/design/04-combat-death.md → Packs): out/unity/pack-calm.png (three scouts beside the player's ship), pack-fight.png (they shoot, beams from their hulls) and pack-called.png and
    /// -phone (the line when they call the next pack, which is on its way). In the Kilns, with two packs put there by hand.</summary>
    public static class PackShot
    {
        [SnapshotShot(210)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "kilns" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Kilns has no HudView"); return; }
            var sim = root.Driver.Sim;
            var here = new Vec2(100f, -200f);
            var pack = Pack(sim, here + new Vec2(12f, 5f));
            Pack(sim, here + new Vec2(150f, 60f));
            HudShot.Crisp(() =>
            {
                Hold(root, here, 2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pack-calm");
                sim.Send(new Command(Sim.Combat.Fire, pack[0]));
                Hold(root, here, 1);
                sim.Send(new Command(Sim.Combat.Fire, pack[0]));   // stops: one hit wakes them all
                Hold(root, here, 100);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pack-fight");
                Hold(root, here, 12 * Simulation.TickRate - 60);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "pack-called");
                HudShot.Take(root, cam, hud, 2532, 1170, true, "pack-called-phone");
            });
        }

        /// <summary>A real group of a system in a fight, as many as fly there: out/unity/group-fight.png and -phone.</summary>
        [SnapshotShot(209)]
        public static void Group(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "setik" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var home = StarSystem.Find(GameData.Load(), "setik").Homes.First(h => h.Id == "patrol-2").At;
            var here = home + new Vec2(-12f, -8f);
            var ids = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - home).Length < 30f).ToArray();
            if (!hud || ids.Length < 6) { Debug.LogError("Snapshot: no HUD, or no group at its place: " + ids.Length); return; }
            HudShot.Crisp(() =>
            {
                Hold(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, ids[0]));
                Hold(root, here, 75);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "group-fight");
                HudShot.Take(root, cam, hud, 2532, 1170, true, "group-fight-phone");
            });
        }

        /// <summary>A Wenna group with its weaver at work: out/unity/weaver.png and -phone.</summary>
        [SnapshotShot(208)]
        public static void Weaver(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "wehla" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            int weaver = Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "wenna_worker");
            if (!hud || weaver == 0) { Debug.LogError("Snapshot: no HUD, or no weaver in Wehla"); return; }
            var at = sim.World.Bodies.Get(weaver).Pos;
            var here = at + new Vec2(-22f, -6f);
            var mates = Enumerable.Range(1, sim.World.NextId - 1).Where(id => id != weaver && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && (sim.World.Bodies.Get(id).Pos - at).Length < 50f && fighters.Has(id)).ToArray();
            HudShot.Crisp(() =>
            {
                Hold(root, here, 2);
                sim.Send(new Command(Sim.Combat.Fire, mates[0]));
                Hold(root, here, 30);
                foreach (var m in mates) fighters.Get(m).Shield = fighters.Get(m).ShieldMax * .3f;
                Hold(root, here, 20);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "weaver");
                HudShot.Take(root, cam, hud, 2532, 1170, true, "weaver-phone");
            });
        }

        /// <summary>A Tesk surveyor with two warships, its mines on their way: out/unity/surveyor.png and -phone.</summary>
        [SnapshotShot(207)]
        public static void Surveyor(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "tessar" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Tessar has no HudView"); return; }
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).Class = "max";   // the ship of that hour: a Nano would not live long enough for a picture
            root.Driver.Step(2);
            int surveyor = Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "tesk_worker");
            if (surveyor == 0) { Debug.LogError("Snapshot: no surveyor in Tessar"); return; }
            var here = sim.World.Bodies.Get(surveyor).Pos + new Vec2(-30f, -6f);
            HudShot.Crisp(() =>
            {
                Hold(root, here, 3);
                sim.Send(new Command(Sim.Combat.Fire, surveyor));
                Hold(root, here, 218);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "surveyor");
                HudShot.Take(root, cam, hud, 2532, 1170, true, "surveyor-phone");
            });
        }

        /// <summary>An Oolm carrier that lets its small ones out: out/unity/carrier.png and -phone.</summary>
        [SnapshotShot(206)]
        public static void Carrier(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "lohun" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Lohun has no HudView"); return; }
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).Class = "max";   // the ship of that hour: a Nano would not live long enough for a picture
            root.Driver.Step(2);
            int carrier = Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "oolm_carrier");
            if (carrier == 0) { Debug.LogError("Snapshot: no carrier in Lohun"); return; }
            var here = sim.World.Bodies.Get(carrier).Pos + new Vec2(-30f, -6f);
            HudShot.Crisp(() =>
            {
                Hold(root, here, 3);
                foreach (var id in Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "oolm_scout" && (sim.World.Bodies.Get(id).Pos - here).Length < 70f).Take(2).ToArray()) sim.World.Destroy(id);
                sim.Send(new Command(Sim.Combat.Fire, carrier));
                for (int i = 0; i < 15 * Simulation.TickRate && !sim.Events.Items.ToArray().Any(e => e.Type == ShipEvents.Budded); i++) Hold(root, here, 1);
                Hold(root, here, 9);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "carrier");
                HudShot.Take(root, cam, hud, 2532, 1170, true, "carrier-phone");
            });
        }

        /// <summary>A Wakeful hunter that was shot from too far: out/unity/surge-flare.png and surge-dash.png.</summary>
        [SnapshotShot(205)]
        public static void Surge(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "breakers" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            int hunter = Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "bigs");
            if (!hud || hunter == 0) { Debug.LogError("Snapshot: no HUD, or no hunter in the Breakers"); return; }
            sim.World.Ships.Get(1).Class = "mids";
            var here = sim.World.Bodies.Get(hunter).Pos + new Vec2(-52f, -6f);
            var tuning = CombatTuning.Of(GameData.Load());
            HudShot.Crisp(() =>
            {
                Hold(root, here, 3);
                sim.Send(new Command(Sim.Combat.Fire, hunter));
                Hold(root, here, 4);
                ref var hunts = ref sim.World.Find<Fighter>().Get(hunter);
                hunts.LanceTick = 0; hunts.Angry = hunts.Firing = true; hunts.Target = 1;
                sim.World.Npcs.Get(hunter).Follow = 1;
                sim.World.Find<Fighter>().Get(hunter).Surge = tuning.SurgeFrom;   // as after three seconds of shots from too far
                Hold(root, here, 16);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "surge-flare");
                Hold(root, here, 12);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "surge-dash");
            });
        }

        /// <summary>A Mid Speed lost to a Krett warship: the Garage says how (in Trikk, which has a station to wake at) (out/unity/loss-report.png and -phone.png).</summary>
        [SnapshotShot(206)]
        public static void Report(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "trikk", X = 75, Y = 305, Flying = "mids", Lode = 40000, Level = 9 };
            save.Ships.Add(new OwnedShip { Id = "mids", Paint = "steel", Hp = 400 });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            int hunter = Enumerable.Range(1, sim.World.NextId - 1).FirstOrDefault(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_warship");
            if (!hud || hunter == 0) { Debug.LogError("Snapshot: no HUD, or no Krett warship in Trikk"); return; }
            var here = sim.World.Bodies.Get(hunter).Pos + new Vec2(-16f, -4f);
            sim.Emit(new GD.Core.Sim.Event(ShipEvents.Alarm, hunter, 1));
            for (int i = 0; i < 3600 && sim.World.Ships.Get(1).Class == "mids"; i++) { sim.World.Bodies.Get(1) = Body.At(here); root.Driver.Step(1); }
            if (sim.World.Ships.Get(1).Class == "mids") Debug.LogError("Snapshot: no loss to report");
            Snapshot.DrawAll(root);
            for (int i = 0; i < 20; i++) { root.Driver.Step(10); Snapshot.DrawAll(root); }
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "loss-report", h => ScreenRemote.Open?.Invoke("Garage", -1f, "mids"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "loss-report-phone", h => ScreenRemote.Open?.Invoke("Garage", -1f, "mids"));
            });
        }

        /// <summary>Damage one can see (out/unity/scorch.png and -phone.png): your ship at 40 % of its hull, and hunters and raiders whole, under a half and under a quarter.</summary>
        [SnapshotShot(207)]
        public static void Damage(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "breakers" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(3);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sim = root.Driver.Sim;
            sim.World.Ships.Get(1).Class = "mids";
            var at = new Vec2(0f, 260f);
            var all = new List<(int id, Vec2 by, float share)>();
            foreach (var (foe, y) in new[] { ("bigs", -19f), ("mili", 18f) })
            {
                var some = Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && sim.World.Npcs.Get(id).FoeId == foe).Take(3).ToList();
                for (var i = 0; i < some.Count; i++) all.Add((some[i], new Vec2(-26f + i * 26f, y), new[] { 1f, .4f, .15f }[i]));
            }
            void One()
            {
                sim.World.Bodies.Set(1, Body.At(at));
                root.Driver.Step(1);
                var fighters = sim.World.Find<Fighter>();
                foreach (var (id, by, share) in all) { sim.World.Bodies.Get(id) = Body.At(at + by); if (fighters.Has(id)) { ref var f = ref fighters.Get(id); f.Shield = 0f; f.Hp = f.HpMax * share; f.Angry = f.Firing = false; } }
                { ref var f = ref fighters.Get(1); f.Shield = 0f; f.Hp = f.HpMax * .4f; }
                sim.World.Bodies.Set(1, Body.At(at));
            }
            HudShot.Crisp(() =>
            {
                for (var i = 0; i < 6; i++) One();
                Snapshot.DrawAll(root);
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "scorch");
                HudShot.Take(root, cam, hud, 1334, 750, true, "scorch-phone");
            });
        }

        static List<int> Pack(Simulation sim, Vec2 at)
        {
            var ids = new List<int>();
            foreach (var by in new[] { new Vec2(0f, 0f), new Vec2(7f, 3f), new Vec2(5f, -6f) })
            {
                var id = sim.World.Create();
                sim.World.Bodies.Set(id, Body.At(at + by));
                sim.World.Npcs.Set(id, new Npc { Class = "micro", Foe = "krett_scout" });
                sim.World.Find<Pilot>().Set(id, new Pilot { Class = "micro", Kind = CastKind.Crew, Member = -1, Heading = Heading.North, PrevHeading = Heading.North, Target = at + by, Wait = 100000 });
                ids.Add(id);
            }
            return ids;
        }

        /// <summary>Steps with the player's ship held in its place and whole.</summary>
        static void Hold(GameRoot root, Vec2 at, int ticks)
        {
            var world = root.Driver.Sim.World;
            for (int i = 0; i < ticks; i++)
            {
                world.Bodies.Set(1, Body.At(at));
                if (world.Find<Fighter>().Has(1)) { ref var f = ref world.Find<Fighter>().Get(1); f.Hp = f.HpMax * .7f; }
                root.Driver.Step(1);
            }
            Snapshot.DrawAll(root);
            for (int i = 0; i < 8; i++) { world.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }   // a beam grows from the first frame that drew it
            Snapshot.DrawAll(root);
        }
    }
}
