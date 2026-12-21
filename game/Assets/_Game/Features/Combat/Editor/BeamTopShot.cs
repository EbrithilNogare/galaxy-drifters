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
    /// <summary>Where the beams are drawn (decisions 2026-12-15: the player's beam over every ship, an NPC's behind the hulls nearer the camera, every beam from its gun's barrel end, half as thick as before) →
    /// out/unity/beam-top-*.png (1920 × 1080): the player on the north side with a crew ship south of it (nearer the camera, so its hull is in front of the beam's end), both burning
    /// (<c>beam-top-south</c>); the same with the crew north of the player (<c>beam-top-north</c>); a close look at the barrels (<c>beam-top-close</c>); and the Fit screen opened in the middle of the fight
    /// (<c>beam-top-fit</c>, <c>-lab</c>, <c>-garage</c>; <c>beam-top-hud</c> is the same moment with no screen), which must cover the beam. <see cref="Run"/> takes only these.</summary>
    public static class BeamTopShot
    {
        public static void Run()
        {
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            DataBake.Run();
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(1);
            LookShot.Warm(cam);
            Shots(root, cam);
        }

        [SnapshotShot(21)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            root.Driver.Step(30);   // the crews come in after the first ticks
            var fighters = sim.World.Find<Fighter>();
            int crew = 0;
            for (int id = sim.World.NextId - 1; id >= 1 && crew == 0; id--) if (sim.World.Alive(id) && fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Find<Wreck>().Has(id)) crew = id;
            if (crew == 0) { Debug.LogError("Snapshot: Combat has no crew ship to fight"); return; }
            var home = new Vec2(-40f, -30f);   // away from the station: only the two ships
            var view = Object.FindAnyObjectByType<GameCamera>();
            var hud = Object.FindAnyObjectByType<HudView>();
            HudShot.Crisp(() =>
            {
                Fight(root, sim, fighters, crew, home, new Vec2(1.5f, -9f), view, 12);
                Snapshot.Render(cam, 1920, 1080, "beam-top-south");
                view.SetZoom(0f);
                Frame(root, view, home, new Vec2(1.5f, -9f), 0.35f);
                Snapshot.Render(cam, 1920, 1080, "beam-top-close");
                view.SetZoom(0.6f);
                if (hud)
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "beam-top-hud");   // the same moment with the GUI and no screen: the beams are there
                    foreach (var screen in new[] { "Fit", "Lab", "Garage" })   // the 3D screens (a picture of the ship on a RawImage): each must cover the beams
                    {
                        HudShot.Take(root, cam, hud, 1920, 1080, false, "beam-top-" + screen.ToLowerInvariant(), h => h.Open(screen));
                        hud.Close();
                    }
                }
                Fight(root, sim, fighters, crew, home, new Vec2(-1.5f, 9f), view, 12);
                Snapshot.Render(cam, 1920, 1080, "beam-top-north");
            });
            sim.Send(new Command(Combat.Sim.Combat.Fire, crew));   // stop firing
            root.Driver.Step(2);
            sim.World.Bodies.Get(1) = Body.At(new Vec2(0f, 900f));   // far away for longer than the crew forgets, then home with a whole ship
            root.Driver.Step(12 * 30);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            sim.Send(new Command(Combat.Sim.Combat.Heal, 1));
            root.Driver.Step(2);
            view.SetZoom(1f);
            Snapshot.DrawAll(root);
        }

        /// <summary>The player at <paramref name="at"/>, the crew ship at <paramref name="offset"/> from it with no shield, the player firing at it; runs <paramref name="ticks"/> ticks past the crew's anger so both beams burn.</summary>
        static void Fight(GameRoot root, Simulation sim, Store<Fighter> fighters, int crew, Vec2 at, Vec2 offset, GameCamera view, int ticks)
        {
            sim.Send(new Command(Combat.Sim.Combat.Heal, 1));
            sim.Send(new Command(Combat.Sim.Combat.Focus, crew));
            sim.Send(new Command(Combat.Sim.Combat.Fire, crew));
            view.SetZoom(0.6f);
            for (var i = 0; i < ticks + 14; i++)
            {
                sim.World.Bodies.Get(crew) = Body.At(at + offset);
                sim.World.Bodies.Get(1) = Body.At(at);
                fighters.Get(crew).Shield = 0; fighters.Get(crew).ShieldDown = 100000; fighters.Get(crew).Hp = fighters.Get(crew).HpMax;
                root.Driver.Step(1);
                sim.World.Bodies.Get(crew) = Body.At(at + offset);
                sim.World.Bodies.Get(1) = Body.At(at);
                Snapshot.DrawAll(root);
                Frame(root, view, at, offset, 0.5f);
            }
            Debug.Log($"Snapshot: beam-top: beams lit {Object.FindAnyObjectByType<GD.Features.Combat.View.CombatView>().Fx.BeamsLit} (offset {offset.X},{offset.Y})");
        }

        static void Frame(GameRoot root, GameCamera view, Vec2 at, Vec2 offset, float along) => view.LookAt(SimSpace.ToWorld(at + offset * along));
    }
}
