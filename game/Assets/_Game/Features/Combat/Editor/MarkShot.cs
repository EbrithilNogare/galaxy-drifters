using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The four marker colours (decisions 2026-12-13) for <c>node tools/unity.js shot</c>: the ally ring (green, drawn round your own ship: no company ship flies yet, out/unity/mark-ally.png), Earth traffic clicked (grey, mark-neutral.png),
    /// an angry crew ship focused (orange, mark-hostile.png) and the same ship under your fire (red, mark-attack.png). Clicks go through CombatView.Claim, as the pointer's do; everything is calm again after.</summary>
    public static class MarkShot
    {
        [SnapshotShot(18)]
        public static void Marks(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var view = Object.FindAnyObjectByType<CombatView>();
            int crew = 0, traffic = 0;
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || !sim.World.Bodies.Has(id)) continue;
                if (fighters.Has(id) && crew == 0) crew = id;
                else if (!fighters.Has(id) && traffic == 0) traffic = id;
            }
            if (crew == 0 || traffic == 0 || !view) { Debug.LogError("Snapshot: no crew ship or Earth traffic to mark"); return; }
            var crewWas = sim.World.Bodies.Get(crew).Pos;
            var trafficWas = sim.World.Bodies.Get(traffic).Pos;
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            Hold(sim, crew, traffic);
            root.Driver.Step(1);
            var camera = Object.FindAnyObjectByType<GameCamera>();
            camera.SetZoom(camera.ZoomMin);
            // no ship of your company flies yet and your own ship is never picked (a tap on it is a move): the ally ring is drawn round your ship by hand, in the colour Mark gives an ally
            Hold(sim, crew, traffic);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
            camera.LookAt(SimSpace.ToWorld(Vec2.Zero));
            view.Ring.Show(root.Bodies.Of(1).position, 5.5f, view.Mark(sim, 1, fighters), sim.Tick);
            Snapshot.Render(cam, 960, 540, "mark-ally");
            Shot(root, cam, sim, crew, traffic, new Vec2(-10f, 3f), "mark-neutral", () => view.Claim(Vector2.zero, new Vec2(-10f, 3f), 1));
            Shot(root, cam, sim, crew, traffic, new Vec2(10f, 3f), "mark-hostile", () => view.Claim(Vector2.zero, new Vec2(10f, 3f), 1), () =>   // a fighter: the Sim is told to focus it
            {
                fighters.Get(crew).Angry = true;   // angry, but not with you
                fighters.Get(crew).Target = 0;
                fighters.Get(crew).Firing = false;
            });
            Shot(root, cam, sim, crew, traffic, new Vec2(10f, 3f), "mark-attack", () => { view.Claim(Vector2.zero, new Vec2(10f, 3f), 2); root.Driver.Step(2); });
            view.Claim(Vector2.zero, new Vec2(10f, 3f), 2);   // stop firing
            root.Driver.Step(1);
            fighters.Get(crew).Angry = false; fighters.Get(crew).Target = 0; fighters.Get(crew).Firing = false;
            fighters.Get(crew).Shield = fighters.Get(crew).ShieldMax;
            view.Claim(Vector2.zero, new Vec2(400f, 400f), 1);   // a click in empty space drops the marker
            sim.World.Bodies.Get(crew) = Body.At(crewWas);   // both back where they flew, out of the later pictures
            sim.World.Bodies.Get(traffic) = Body.At(trafficWas);
            camera.SetZoom(1f);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }

        static void Hold(Simulation sim, int crew, int traffic)
        {
            sim.World.Bodies.Get(crew) = Body.At(new Vec2(10f, 3f));
            sim.World.Bodies.Get(traffic) = Body.At(new Vec2(-10f, 3f));
        }

        static void Shot(GameRoot root, Camera cam, Simulation sim, int crew, int traffic, Vec2 at, string name, System.Action click, System.Action after = null)
        {
            Hold(sim, crew, traffic);
            click();
            Hold(sim, crew, traffic);
            root.Driver.Step(1);
            Hold(sim, crew, traffic);
            after?.Invoke();
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(SimSpace.ToWorld(at));
            Snapshot.Render(cam, 960, 540, name);
        }
    }
}
