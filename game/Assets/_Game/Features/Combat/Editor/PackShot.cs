using System.Collections.Generic;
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
