using GD.App.View;
using GD.EditorTools;
using GD.Features.Mining.Sim;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>Mining's pictures for <c>node tools/unity.js shot</c>: a rock being emptied, early and late (out/unity/rock.png, rock-late.png).</summary>
    public static class RockShot
    {
        [SnapshotShot(10)]
        public static void Take(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var rocks = sim.World.Find<Rock>();
            int rock = 0;
            for (int id = 1; id < sim.World.NextId && rock == 0; id++) if (rocks.Has(id)) rock = id;
            if (rock == 0) { Debug.LogError("Snapshot: Mining has no rock to take"); return; }
            sim.World.Pickups.Get(rock).Taken = sim.Tick;
            root.Driver.Step(14);
            Snapshot.DrawAll(root);
            Snapshot.Render(cam, 1280, 720, "rock");
            root.Driver.Step(16);
            Snapshot.DrawAll(root);
            Snapshot.Render(cam, 1280, 720, "rock-late");
        }
    }
}
