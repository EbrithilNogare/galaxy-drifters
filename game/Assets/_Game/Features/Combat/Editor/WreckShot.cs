using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The wrecks of the ships that fly near the start, close up, for <c>node tools/unity.js shot</c> (out/unity/wreck-*.png): hot after 3 seconds, cooling at 7, turning to ash at 11 and half gone at 15.</summary>
    public static class WreckShot
    {
        [SnapshotShot(94)]
        public static void Wrecks(GameRoot root, Camera cam)
        {
            var sim = root.Driver.Sim;
            var fighters = sim.World.Find<Fighter>();
            for (int tries = 0; tries < 60; tries++) root.Driver.Step(30);
            Snapshot.DrawAll(root);
            var seen = new Dictionary<string, Transform>();
            for (int id = 1; id < sim.World.NextId; id++)
                if (fighters.Has(id) && root.Bodies.Of(id) is { } b && b) { var key = sim.World.Npcs.Has(id) ? sim.World.Npcs.Get(id).Class : "player"; if (!seen.ContainsKey(key)) seen[key] = b; }
            Debug.Log("Snapshot: wreck ships " + string.Join(" ", seen.Keys));
            var place = new Vector3(3000f, 0f, 3000f);
            foreach (var pair in seen)
                foreach (var (looted, name) in new[] { (-1f, "glowing"), (.45f, "going-out"), (1.8f, "ash"), (3.2f, "crumbling") })
                {
                    var holder = new GameObject("Shot").transform;
                    holder.position = place;
                    var hull = new WreckHull(pair.Value, holder, 11);
                    hull.Root.localRotation = Quaternion.Euler(0f, 35f, 0f);
                    hull.Pose(8f, looted);
                    var back = cam.transform.position; var turn = cam.transform.rotation; var ortho = cam.orthographicSize; var fov = cam.fieldOfView;
                    cam.transform.position = place - cam.transform.forward * (cam.orthographic ? 60f : hull.Size * 0.62f / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f));
                    cam.orthographicSize = hull.Size * 0.62f;
                    Snapshot.Render(cam, 900, 640, "wreck-" + pair.Key + "-" + name);
                    cam.transform.SetPositionAndRotation(back, turn); cam.orthographicSize = ortho; cam.fieldOfView = fov;
                    hull.Destroy();
                    Object.DestroyImmediate(holder.gameObject);
                }
        }
    }
}
