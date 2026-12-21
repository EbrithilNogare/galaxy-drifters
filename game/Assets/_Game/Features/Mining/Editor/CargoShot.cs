using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Mining.View;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>A full hold for <c>node tools/unity.js shot</c> (out/unity/cargo-full.png): the hold filled, a rock tapped and reached; the pickup is refused, so the rock's corners
    /// flash red, "HOLD FULL" shows under the ship and the HUD's cargo bar says FULL. Then the hold is emptied again for the pictures after it.</summary>
    public static class CargoShot
    {
        [SnapshotShot(12)]
        public static void Full(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var mining = Object.FindAnyObjectByType<MiningView>();
            if (!hud || !mining) { Debug.LogError("Snapshot: no HudView or MiningView in the game"); return; }
            var sim = root.Driver.Sim;
            var rocks = sim.World.Find<Sim.Rock>();
            int rock = 0;
            var best = float.MaxValue;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!rocks.Has(id) || sim.World.Pickups.Get(id).Taken != 0) continue;
                var at = sim.World.Bodies.Get(id).Pos;
                if (at.X < 20f && at.Length < best) { best = at.Length; rock = id; }
            }
            if (rock == 0) { Debug.LogError("Snapshot: Mining has no rock to refuse"); return; }
            var rockAt = sim.World.Bodies.Get(rock).Pos;
            sim.World.Bodies.Get(1) = Body.At(rockAt + new Vec2(-9f, -4f));
            sim.Send(new Command(Sim.Mining.Fill, 1));
            root.Driver.Step(1);
            sim.Send(new Command(Pickups.Take, rock));
            root.Driver.Step(1);
            mining.PoseTime = 200f;
            Snapshot.DrawAll(root);   // the rock is in the queue
            for (int i = 0; i < 300 && sim.World.Find<Errand>().Get(1).Count > 0; i++) root.Driver.Step(1);
            Snapshot.DrawAll(root);   // reached with a full hold: refused
            Debug.Log($"Snapshot: refused rocks {mining.Refused}, tag \"{mining.Marks.TagLabel?.Name}\"");
            HudShot.Crisp(() =>
            {
                mining.PoseTime = 200.09f;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "cargo-full");
                HudShot.Take(root, cam, hud, 844, 390, true, "cargo-full-phone");
            });
            mining.PoseTime = null;
            sim.World.Find<Hold>().Get(1).Items.Clear();
            root.Driver.Step(1);
        }
    }
}
