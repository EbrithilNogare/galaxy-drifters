using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Mining.View;
using UnityEngine;

namespace GD.Features.Mining.Editor
{
    /// <summary>Mining's mark on a tapped rock for <c>node tools/unity.js shot</c> (out/unity/): two rocks queued, the first one brackets-snap.png (the four orange corners still closing in), brackets.png (settled, the second rock's corners dimmer).
    /// The marks are drawn by a canvas of their own, so each picture is made through <see cref="HudShot.Take"/>, which puts the GUI over the world.</summary>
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
            // two rocks that lie close together and not in the station, nearest the start; the ship is put just beside the first
            int first = 0, second = 0;
            var best = float.MaxValue;
            for (int id = 1; id < sim.World.NextId; id++)
            {
                if (!rocks.Has(id) || sim.World.Pickups.Get(id).Taken != 0) continue;
                var at = sim.World.Bodies.Get(id).Pos;
                if (at.X > 20f) continue;   // west of the station, which is east of the start
                for (int other = id + 1; other < sim.World.NextId; other++)
                {
                    if (!rocks.Has(other) || sim.World.Pickups.Get(other).Taken != 0) continue;
                    var gap = (sim.World.Bodies.Get(other).Pos - at).Length;
                    var to = sim.World.Bodies.Get(other).Pos - (at + new Vec2(-14f, -8f));   // where the second lies from the ship, which will stand beside the first
                    if (gap < 20f || gap > 45f || at.Length > 120f || System.Math.Abs(to.X) > 50f || System.Math.Abs(to.Y) > 26f) continue;   // both on the screen
                    var score = at.Length + gap;
                    if (score < best) { best = score; first = id; second = other; }
                }
            }
            if (second == 0) { Debug.LogError("Snapshot: Mining has no two rocks near each other and the start"); return; }
            var firstAt = sim.World.Bodies.Get(first).Pos;
            sim.World.Bodies.Get(1) = Body.At(firstAt + new Vec2(-14f, -8f));
            sim.Send(new Command(Pickups.Take, first));
            sim.Send(new Command(Pickups.Take, second));
            root.Driver.Step(1);   // queued: nobody has moved yet
            mining.PoseTime = 100f;
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "brackets-snap", h => Marks(mining, cam, h, 100.05f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "brackets", h => Marks(mining, cam, h, 101f));
            });
            mining.PoseTime = null;
        }

        /// <summary>Draws the corners through the picture's GUI camera at this clock; the world camera takes the picture's size for a moment so the screen positions are the picture's.</summary>
        internal static void Marks(MiningView mining, Camera world, HudView hud, float clock)
        {
            mining.Marks.DrawThrough(hud.Root.Canvas.worldCamera, 1920, 1080, false);
            var rt = new RenderTexture(1920, 1080, 24);
            world.targetTexture = rt;
            world.aspect = 1920f / 1080f;
            mining.PoseTime = clock;
            mining.Draw();
            world.targetTexture = null;
            Object.DestroyImmediate(rt);
        }
    }
}
