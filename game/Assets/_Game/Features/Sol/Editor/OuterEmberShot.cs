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
    /// <summary>The four outer systems of the Ember Reach in pictures (out/unity/ember-*.png): each one's arrival, its map and the place that is only there.</summary>
    public static class OuterEmberShot
    {
        [SnapshotShot(223)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Show("kett", new Vec2(-190f, 200f));
            Show("skarr", new Vec2(190f, -70f));
            Show("ulwen", new Vec2(-250f, -172f));
            Show("senn", new Vec2(205f, -95f));
        }

        static void Show(string id, Vec2 there)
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
                Stay(root, SolFeature.Of(root.Driver.Sim).Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "ember-" + id);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "ember-" + id + "-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Stay(root, there, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "ember-" + id + "-there");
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
