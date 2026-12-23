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
    /// <summary>Wehla in pictures (out/unity/wehla-*.png): the arrival beside Skein Station, the map, the heart of the great web (a phone too) and an old Wenna wreck.</summary>
    public static class WehlaShot
    {
        [SnapshotShot(220)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "wehla" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Wehla has no HudView"); return; }
            HudShot.Crisp(() =>
            {
                Stay(root, SolFeature.Of(root.Driver.Sim).Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wehla-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wehla-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Stay(root, new Vec2(-270f, -60f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wehla-heart");
                HudShot.Take(root, cam, hud, 1334, 750, true, "wehla-heart-phone");
                Stay(root, new Vec2(200f, 235f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "wehla-wreck");
            });
        }

        /// <summary>Steps with the ship held in its place.</summary>
        static void Stay(GameRoot root, Vec2 at, int ticks)
        {
            for (int i = 0; i < ticks; i++) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }
            Snapshot.DrawAll(root);
            for (int i = 0; i < 8; i++) { root.Driver.Sim.World.Bodies.Set(1, Body.At(at)); root.Driver.Step(1); }
            Snapshot.DrawAll(root);
            Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
        }
    }
}
