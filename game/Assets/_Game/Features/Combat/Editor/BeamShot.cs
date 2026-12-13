using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Combat's beam pictures for <c>node tools/unity.js shot</c> (out/unity/): a crew ship of the Mining Operation that is still calm (this runs before the other fight pictures) (crew-passive.png), then the player's beam on its shield, early and late in the burst
    /// (beam-shield-1.png, beam-shield-2.png; the crew has turned angry and its own red beam is on the player: crew-fight.png is the same moment as the first), then its shield taken away and the beam on the hull
    /// (beam-hull-1.png, beam-hull-2.png). The Sim runs a tick at a time and every view draws after each tick, so the sparks are born the way they are in play.</summary>
    public static class BeamShot
    {
        static readonly Vec2 Spot = new Vec2(13f, 5f);

        [SnapshotShot(19)]
        public static void Beams(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            int crew = 0;
            for (int id = sim.World.NextId - 1; id >= 1 && crew == 0; id--) if (sim.World.Alive(id) && fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id) && !sim.World.Find<Wreck>().Has(id)) crew = id;
            if (crew == 0) { Debug.LogError("Snapshot: Combat has no crew ship to fight"); return; }
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);   // the earlier pictures moved the ship
            sim.Send(new Command(Combat.Sim.Combat.Heal, 1));
            fighters.Get(crew).Hp = fighters.Get(crew).HpMax; fighters.Get(crew).Shield = fighters.Get(crew).ShieldMax;
            Debug.Log("Snapshot: beam shots on crew ship " + crew + " (" + sim.World.Npcs.Get(crew).Class + ")");
            Hold(sim, crew);
            Tick(root, sim, crew, 2);
            Snapshot.Render(cam, 1280, 720, "crew-passive");
            sim.Send(new Command(Combat.Sim.Combat.Focus, crew));
            sim.Send(new Command(Combat.Sim.Combat.Fire, crew));
            Tick(root, sim, crew, 9);
            Snapshot.Render(cam, 1280, 720, "beam-shield-1");
            Snapshot.Render(cam, 1280, 720, "crew-fight");
            Tick(root, sim, crew, 4);
            Snapshot.Render(cam, 1280, 720, "beam-shield-2");
            // the shield gone: the beam burns the hull
            fighters.Get(crew).Shield = 0;
            fighters.Get(crew).ShieldDown = 1000;
            Tick(root, sim, crew, 9);
            Snapshot.Render(cam, 1280, 720, "beam-hull-1");
            Tick(root, sim, crew, 8);   // past the beam's rest and its swell: it burns at full length
            Snapshot.Render(cam, 1280, 720, "beam-hull-2");
            sim.Send(new Command(Combat.Sim.Combat.Fire, crew));   // stop firing
            Tick(root, sim, crew, 2);
            // whatever comes after starts calm: the player is far away for longer than forgetSeconds, so every angry crew ship lets go, then it is back at the start with a whole ship
            sim.World.Bodies.Get(1) = Body.At(new Vec2(0f, 900f));
            root.Driver.Step(12 * 30);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            sim.Send(new Command(Combat.Sim.Combat.Heal, 1));
            root.Driver.Step(2);
        }

        static void Hold(Simulation sim, int crew) { if (sim.World.Alive(crew) && sim.World.Bodies.Has(crew)) sim.World.Bodies.Get(crew) = Body.At(Spot); }

        /// <summary>Ticks with the crew ship held at its spot (it would fly off or after the player) and every view drawn after each, so the beams and the sparks follow the clock.</summary>
        static void Tick(GameRoot root, Simulation sim, int crew, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                Hold(sim, crew);
                root.Driver.Step(1);
                Hold(sim, crew);
                Snapshot.DrawAll(root);
                var mid = (sim.World.Bodies.Get(1).Pos + Spot) * 0.5f;
                Object.FindAnyObjectByType<GameCamera>().LookAt(new Vector3(mid.X, 0f, mid.Y));
            }
        }
    }
}
