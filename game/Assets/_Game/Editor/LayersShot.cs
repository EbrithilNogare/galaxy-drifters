using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using UnityEngine;

namespace GD.EditorTools
{
    /// <summary>The fly heights of data/heights.json as a picture (out/unity/layers.png): the player's ship over a pilot's ship over the station, close up, with a rock and the dust below them all.
    /// The pilot is put half under the player's ship and half over the station's edge, so each layer shows in front of the one below it.</summary>
    public static class LayersShot
    {
        [SnapshotShot(7)]
        public static void Shots(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var station = Vec2.Zero;
            for (int id = 1; id < sim.World.NextId; id++) if (sim.World.Docks.Has(id) && sim.World.Bodies.Has(id)) station = sim.World.Bodies.Get(id).Pos;
            var edge = station + new Vec2(-30f, 0f);   // inside the disc, near its rim
            sim.World.Bodies.Get(1) = Body.At(edge + new Vec2(2.5f, 0.5f));
            var pilot = 3;
            while (pilot < sim.World.NextId && !sim.World.Npcs.Has(pilot)) pilot++;
            if (pilot < sim.World.NextId) sim.World.Bodies.Get(pilot) = Body.At(edge + new Vec2(-1.5f, 1.5f));
            root.Driver.Step(1);
            var zoom = Object.FindAnyObjectByType<GameCamera>();
            zoom.SetZoom(0.3f);
            Snapshot.DrawAll(root);
            zoom.LookAt(root.Bodies.Of(1).position);
            Snapshot.Render(cam, 1920, 1080, "layers");
            zoom.SetZoom(1f);
            sim.World.Bodies.Get(1) = Body.At(Vec2.Zero);
            root.Driver.Step(1);
            Snapshot.DrawAll(root);
        }
    }
}
