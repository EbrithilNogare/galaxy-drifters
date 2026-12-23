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
    /// <summary>The Swallow in pictures for <c>node tools/unity.js shot</c> (out/unity/swallow-*.png, desktop 1920 × 1080): the start, the ship near the black hole, a Krett pack, and the Map's system level. It runs last, like the Narrows' (the game is built afresh in the Drain from a save through GameRoot's carry-over).</summary>
    public static class SwallowShot
    {
        [SnapshotShot(211)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "swallow" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Swallow has no HudView"); return; }
            var sim = root.Driver.Sim;
            HudShot.Crisp(() =>
            {
                Put(root, SolFeature.Of(sim).Start);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "swallow-start");
                Put(root, new Vec2(30f, 12f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "swallow-hole");
                for (int id = 2; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Friendly || !sim.World.Bodies.Has(id)) continue;
                    Put(root, sim.World.Bodies.Get(id).Pos + new Vec2(-18f, 0f));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "swallow-den");
                    break;
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "swallow-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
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
