using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>The Fence in pictures for <c>node tools/unity.js shot</c> (out/unity/fence-*.png, desktop 1920 × 1080): the start among its fixed rocks, beside Stile Station, the pirate den, and the Map's system level (the exact rings).
    /// It runs last, like the Narrows' (the game is built afresh in the Fence from a save through GameRoot's carry-over).</summary>
    public static class FenceShot
    {
        [SnapshotShot(202)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "fence" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Fence has no HudView"); return; }
            var sim = root.Driver.Sim;
            var station = SolFeature.Of(sim).Stations[0];
            HudShot.Crisp(() =>
            {
                Put(root, new Vec2(0f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-start");
                Put(root, station.At + new Vec2(60f, 40f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-station");
                Put(root, station.At + new Vec2(0f, -44f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-gate");
                Put(root, station.At + new Vec2(0f, 22f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-lane");
                var baseAt = SolFeature.Of(sim).Landmarks[0].At;
                Put(root, baseAt + new Vec2(-125f, -10f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-base-near");
                Put(root, baseAt);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-base");
                for (int id = 2; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Friendly || !sim.World.Bodies.Has(id)) continue;
                    Put(root, sim.World.Bodies.Get(id).Pos + new Vec2(-18f, 0f));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-den");
                    break;
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fence-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
            });
        }

        static void Put(GameRoot root, Vec2 at)
        {
            root.Driver.Sim.World.Bodies.Set(1, Body.At(at));
            root.Driver.Step(2);
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
