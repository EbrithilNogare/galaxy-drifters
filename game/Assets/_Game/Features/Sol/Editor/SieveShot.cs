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
    /// <summary>The Sieve in pictures for <c>node tools/unity.js shot</c> (out/unity/sieve-*.png, desktop 1920 × 1080): the start among its fixed rocks, beside Riddle Station, a Wakeful den, and the Map's system level.
    /// It runs last, like the Narrows' (the game is built afresh in the Sieve from a save through GameRoot's carry-over).</summary>
    public static class SieveShot
    {
        [SnapshotShot(201)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "sieve" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Sieve has no HudView"); return; }
            var sim = root.Driver.Sim;
            var station = SolFeature.Of(sim).Stations[0];
            HudShot.Crisp(() =>
            {
                Put(root, new Vec2(0f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-start");
                Put(root, station.At + new Vec2(60f, 40f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-station");
                Put(root, station.At + new Vec2(34f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-gate");
                Put(root, station.At + new Vec2(-34f, 14f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-relay");
                for (int id = 2; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Friendly || !sim.World.Bodies.Has(id)) continue;
                    Put(root, sim.World.Bodies.Get(id).Pos + new Vec2(-18f, 0f));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-den");
                    break;
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "sieve-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
