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
    /// <summary>Last Light in pictures for <c>node tools/unity.js shot</c> (out/unity/lastlight-*.png, desktop 1920 × 1080): where a jump from the Breakers arrives, 30 cells from a berth of sleepers (outside its wake range), and the Map's system level.
    /// It runs last, like the Breakers' (the game is built afresh in Last Light from a save through GameRoot's carry-over).</summary>
    public static class LastLightShot
    {
        /// <summary>Where a jump from the Breakers arrives (<c>Travel.After</c>: 0.9 of the radius from the star, on the side that faces the Breakers).</summary>
        static readonly Vec2 Arrival = new Vec2(-1002.9f, 192.8f);

        [SnapshotShot(208)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "lastlight", X = Arrival.X, Y = Arrival.Y });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Last Light has no HudView"); return; }
            var sim = root.Driver.Sim;
            var berth = SolFeature.Of(sim).HomeNamed("berth-c").At;
            HudShot.Crisp(() =>
            {
                Put(root, Arrival);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lastlight-arrival");
                Put(root, berth + new Vec2(-30f, -3f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lastlight-berth");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lastlight-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
