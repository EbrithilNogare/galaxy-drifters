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
    /// <summary>The stars of the Ember Reach in pictures (out/unity/star-*.png): each system seen from where you arrive, and the black hole close by.</summary>
    public static class StarsShot
    {
        [SnapshotShot(225)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            foreach (var id in new[] { "swallow", "kilns", "trikk", "kett", "skarr", "burn", "wehla", "ulwen", "senn" }) Show(id);
        }

        static void Show(string id)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = id });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game there has no HudView"); return; }
            HudShot.Crisp(() =>
            {
                Stay(root, id == "swallow" ? new Vec2(0f, 22f) : SolFeature.Of(root.Driver.Sim).Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "star-" + id);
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
