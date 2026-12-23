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
    /// <summary>Greyfield in pictures for <c>node tools/unity.js shot</c> (out/unity/greyfield-*.png, desktop 1920 × 1080): the start among its fixed rocks, beside Harrow Station, and the Map's system level.
    /// It runs last, like the Shallows' (the game is built afresh in Greyfield from a save through GameRoot's carry-over).</summary>
    public static class GreyfieldShot
    {
        [SnapshotShot(206)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "greyfield" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Greyfield has no HudView"); return; }
            var station = SolFeature.Of(root.Driver.Sim).Stations[0];
            HudShot.Crisp(() =>
            {
                Put(root, new Vec2(0f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "greyfield-start");
                Put(root, station.At + new Vec2(60f, 40f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "greyfield-station");
                Put(root, station.At + new Vec2(30f, 46f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "greyfield-end");
                Put(root, station.At + new Vec2(-8f, -6f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "greyfield-core");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "greyfield-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
