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
    /// <summary>The Breakers in pictures for <c>node tools/unity.js shot</c> (out/unity/breakers-*.png, desktop 1920 × 1080): the arrival under the red sun, beside a den of Wakeful, and the Map's system level.
    /// It runs last, like Greyfield's (the game is built afresh in the Breakers from a save through GameRoot's carry-over).</summary>
    public static class BreakersShot
    {
        [SnapshotShot(207)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "breakers" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Breakers has no HudView"); return; }
            var sim = root.Driver.Sim;
            var system = SolFeature.Of(sim);
            var den = system.HomeNamed("den-c").At;
            HudShot.Crisp(() =>
            {
                Put(root, system.Start);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "breakers-arrival");
                Put(root, den + new Vec2(-28f, -12f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "breakers-den");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "breakers-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
