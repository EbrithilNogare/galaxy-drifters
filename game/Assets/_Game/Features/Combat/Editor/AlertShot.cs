using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Enemy states and the safe zone (task enemy-states) for <c>node tools/unity.js shot</c>, over the game with its HUD: a crew ship that is Alert (staged: Sol is Frontier, where nobody is alert, so the Sim's
    /// state is set by hand for the picture; out/unity/alert-mark.png) and the line a press on Fire gets over Earth Station (the Sim refuses it in the safe zone; weapons-locked.png). Before the Model Viewer's picture (100), which leaves the Boot scene; the clock then runs past the line's seconds, so later pictures do not show it.</summary>
    public static class AlertShot
    {
        [SnapshotShot(98)]
        public static void Alerts(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var view = Object.FindAnyObjectByType<CombatView>();
            var hud = Object.FindAnyObjectByType<HudView>();
            int crew = 0, dock = 0, friend = 0;
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (friend == 0 && sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id)) friend = id;   // a friendly pilot (the traffic of Sol): its label beside the enemy's
                if (crew == 0 && sim.World.Npcs.Has(id) && sim.World.Bodies.Has(id) && fighters.Has(id)) crew = id;
                if (dock == 0 && sim.World.Docks.Has(id) && sim.World.Bodies.Has(id)) dock = id;
            }
            if (crew == 0 || dock == 0 || !view || !hud) { Debug.LogError("Snapshot: no crew ship, station or HUD for the alert pictures"); return; }
            var crewWas = sim.World.Bodies.Get(crew).Pos;
            var station = sim.World.Bodies.Get(dock).Pos;
            var friendWas = friend == 0 ? Vec2.Zero : sim.World.Bodies.Get(friend).Pos;
            void Friend() { if (friend != 0) sim.World.Bodies.Get(friend) = Body.At(new Vec2(-14f, 6f)); }
            HudShot.Crisp(() =>
            {
                hud.Close();   // an earlier picture may have left a menu screen open
                Hold(sim, crew, Vec2.Zero, new Vec2(14f, 6f));
                Friend();
                root.Driver.Step(1);
                Hold(sim, crew, Vec2.Zero, new Vec2(14f, 6f));
                Friend();
                fighters.Get(crew).Alert = 5;   // after the step: Frontier's rule would end it in the next tick
                fighters.Get(1).Target = 0; fighters.Get(1).Firing = false;   // no ship focused: only the alert mark
                HudShot.Take(root, cam, hud, 1920, 1080, false, "alert-mark");
                Hold(sim, crew, Vec2.Zero, new Vec2(14f, 6f));
                Friend();
                HudShot.Take(root, cam, hud, 2532, 1170, true, "alert-mark-phone");
                fighters.Get(crew).Alert = 0;

                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                root.Driver.Step(1);
                view.Claim(Vector2.zero, sim.World.Bodies.Get(crew).Pos, 2);   // a double click: Fire, refused over the station
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                root.Driver.Step(1);
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                if (fighters.Get(1).Refused == 0) Debug.LogError("Snapshot: the press on Fire over Earth Station was not refused");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "weapons-locked");
                sim.World.Ships.Get(1).CombatUntil = 0;   // the picture's fight is over: Fit changes nothing in combat
                sim.Send(new Command("fit.take", 1, new Vec2(3, 0)));   // the Nano's engine slot: no engine, so a move order is refused too and its own line shows under the locked one
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                root.Driver.Step(1);
                sim.Send(new Command(Commands.MoveTo, 1, new Vec2(30, 0)));
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                root.Driver.Step(1);
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "weapons-locked-no-engine");
                sim.Send(new Command("fit.place:thruster:1", 1, new Vec2(3, 0)));
                Hold(sim, crew, station, station + new Vec2(-14f, 6f));
                root.Driver.Step(1);
            });
            view.Claim(Vector2.zero, new Vec2(400f, 400f), 1);   // a click in empty space drops the marker
            sim.World.Bodies.Get(crew) = Body.At(crewWas);
            if (friend != 0) sim.World.Bodies.Get(friend) = Body.At(friendWas);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(view.LockedTicks + 1);   // the line is gone again
            Snapshot.DrawAll(root);
        }

        static void Hold(Simulation sim, int crew, Vec2 player, Vec2 at)
        {
            sim.World.Bodies.Get(1) = Body.At(player);
            sim.World.Bodies.Get(crew) = Body.At(at);
        }
    }
}
