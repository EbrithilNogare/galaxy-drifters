using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Combat's pictures for <c>node tools/unity.js shot</c>: the first pilot hit on its shield with the focus ring and bolts, its wreck, and the loot flying to the ship
    /// (out/unity/fight.png, wreck.png, loot.png).</summary>
    public static class FightShot
    {
        [SnapshotShot(20)]
        public static void Fight(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            var wrecks = sim.World.Find<Wreck>();
            int pilot = 0;
            for (int id = 1; id < sim.World.NextId && pilot == 0; id++) if (fighters.Has(id) && !sim.World.Ships.Has(id) && sim.World.Bodies.Has(id)) pilot = id;
            if (pilot == 0) { Debug.LogError("Snapshot: Combat has no pilot to fight"); return; }
            // the pilot is hit while it sits right on top of the ship: it gets angry and must be pushed out at once, not hide the ship (out/unity/angry.png)
            int ship = 0;
            for (int id = 1; id < sim.World.NextId && ship == 0; id++) if (sim.World.Ships.Has(id)) ship = id;
            sim.World.Bodies.Get(pilot) = Body.At(sim.World.Bodies.Get(ship).Pos + new Vec2(0.5f, 0.5f));
            sim.Send(new Command(Combat.Sim.Combat.Focus, pilot));
            sim.Send(new Command(Combat.Sim.Combat.Fire, pilot));
            root.Driver.Step(20);
            Snapshot.DrawAll(root);
            Debug.Log("Snapshot: angry pilot " + (sim.World.Bodies.Get(pilot).Pos - sim.World.Bodies.Get(ship).Pos).Length + " cells from the ship");
            Snapshot.Render(cam, 1280, 720, "angry");
            sim.World.Bodies.Get(pilot) = Body.At(new Vec2(-8, 7));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            Snapshot.Render(cam, 1280, 720, "fight");
            fighters.Get(pilot).Hp = 1;
            fighters.Get(pilot).Shield = 0;
            root.Driver.Step(30);
            Snapshot.DrawAll(root);
            Debug.Log("Snapshot: pilot " + pilot + " alive=" + sim.World.Alive(pilot) + " wrecks=" + wrecks.Count + " views=" + root.Bodies.Count);
            Snapshot.Render(cam, 1280, 720, "wreck");
            for (int id = 1; id < sim.World.NextId; id++)
                if (wrecks.Has(id)) sim.World.Pickups.Get(id).Taken = sim.Tick;
            root.Driver.Step(14);
            Snapshot.DrawAll(root);
            Snapshot.Render(cam, 1280, 720, "loot");
        }
    }
}
