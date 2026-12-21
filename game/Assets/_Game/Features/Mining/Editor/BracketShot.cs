using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Mining.View;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>Mining's mark on a tapped rock for <c>node tools/unity.js shot</c> (out/unity/): a tapped rock, brackets-snap.png (the four orange corners still closing in), brackets.png (settled).
    /// The corners are in the 3D scene, so every picture of the world has them; brackets-phone.png is 844 x 390.</summary>
    public static class BracketShot
    {
        [SnapshotShot(11)]
        public static void Brackets(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            var mining = Object.FindAnyObjectByType<MiningView>();
            if (!hud || !mining) { Debug.LogError("Snapshot: no HudView or MiningView in the game"); return; }
            var sim = root.Driver.Sim;
            var rocks = sim.World.Find<Sim.Rock>();
            // the rock nearest the start (not east of it, where the station is); the ship is put just beside it
            int first = 0;
            var best = float.MaxValue;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!rocks.Has(id) || sim.World.Pickups.Get(id).Taken != 0) continue;
                var at = sim.World.Bodies.Get(id).Pos;
                if (at.X <= 20f && at.Length < best) { best = at.Length; first = id; }
            }
            if (first == 0) { Debug.LogError("Snapshot: Mining has no rock near the start"); return; }
            var firstAt = sim.World.Bodies.Get(first).Pos;
            sim.World.Bodies.Get(1) = Body.At(firstAt + new Vec2(-14f, -8f));
            sim.Send(new Command(Pickups.Take, first));
            root.Driver.Step(1);   // queued: nobody has moved yet
            mining.PoseTime = 100f;
            Snapshot.DrawAll(root);   // the corners are made at this clock: they start to close in now
            HudShot.Crisp(() =>
            {
                mining.PoseTime = 100.05f;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "brackets-snap");
                mining.PoseTime = 101f;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "brackets");
                HudShot.Take(root, cam, hud, 844, 390, true, "brackets-phone");
            });
            mining.PoseTime = null;
        }
    }
}
