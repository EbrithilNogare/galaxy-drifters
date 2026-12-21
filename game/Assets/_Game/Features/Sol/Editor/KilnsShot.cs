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
    /// <summary>The Kilns in pictures for <c>node tools/unity.js shot</c> (out/unity/kilns-*.png, desktop 1920 × 1080): the arrival (the blue giant in the sky), the two stations side by side and the Map's system level. It runs last, like the Drain's (the game is built afresh in the Kilns from a save through GameRoot's carry-over).</summary>
    public static class KilnsShot
    {
        [SnapshotShot(204)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "kilns" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Kilns has no HudView"); return; }
            var sim = root.Driver.Sim;
            HudShot.Crisp(() =>
            {
                Put(root, SolFeature.Of(sim).Start);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "kilns-arrival");
                var st = SolFeature.Of(sim).Stations;
                Put(root, (st[0].At + st[1].At) * 0.5f);   // in the gap between the two stations, the camera on the ship
                HudShot.Take(root, cam, hud, 1920, 1080, false, "kilns-stations");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "kilns-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
