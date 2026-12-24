using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.IceField.Sim;
using GD.Features.IceField.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.IceField.Editor
{
    /// <summary>The Narrows in pictures for <c>node tools/unity.js shot</c> (out/unity/narrows-*.png, desktop 1920 × 1080): the ship at the Sunflower station, in the ice ring, beside it (a run of the ring's rocks about to be touched), and the Map's system level.
    /// It runs last: the game is built afresh in the Narrows from a save (the Editor has no device save, so the save goes through GameRoot's private carry-over, which is what a jump uses), and the pictures before it are of Sol.</summary>
    public static class IceShot
    {
        [SnapshotShot(200)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "narrows" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            var ice = Object.FindAnyObjectByType<IceFieldView>();
            var sim = root.Driver.Sim;
            var rings = IceFieldFeature.Of(sim)?.Rings;
            if (!hud || !ice || rings == null || rings.Count == 0) { Debug.LogError("Snapshot: the game in the Narrows has no HudView, IceFieldView or ring"); return; }
            var ring = rings[0];
            HudShot.Crisp(() =>
            {
                Put(root, new Vec2(40f, 6f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "narrows-station");
                var rock = ring.Rocks[ring.Rocks.Length * 55 / 100];
                Put(root, rock.At + new Vec2(-14f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "narrows-ice");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "narrows-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
