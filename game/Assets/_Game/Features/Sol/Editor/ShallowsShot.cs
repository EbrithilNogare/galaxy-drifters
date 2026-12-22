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
    /// <summary>The Shallows in pictures for <c>node tools/unity.js shot</c> (out/unity/shallows-*.png, desktop 1920 × 1080): the start among its fixed rocks, beside Adit Station, and the Map's system level.
    /// It runs last, like the Sieve's (the game is built afresh in the Shallows from a save through GameRoot's carry-over).</summary>
    public static class ShallowsShot
    {
        [SnapshotShot(205)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "shallows" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Shallows has no HudView"); return; }
            var station = SolFeature.Of(root.Driver.Sim).Stations[0];
            HudShot.Crisp(() =>
            {
                Put(root, new Vec2(0f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "shallows-start");
                Put(root, station.At + new Vec2(60f, 40f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "shallows-station");
                Put(root, station.At + new Vec2(8f, 38f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "shallows-gate");
                Put(root, station.At + new Vec2(-22f, -22f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "shallows-yard");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "shallows-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
