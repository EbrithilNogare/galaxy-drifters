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
    /// <summary>Trikk, the Krett home, in pictures (out/unity/trikk-*.png): the arrival beside their station, a warship with its scouts calm and in a fight, also on a phone, and the system map.</summary>
    public static class TrikkShot
    {
        [SnapshotShot(213)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "trikk" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Trikk has no HudView"); return; }
            var sim = root.Driver.Sim;
            var warship = 0;
            for (int id = 2; id < sim.World.NextId && warship == 0; id++) if (sim.World.Npcs.Has(id) && sim.World.Npcs.Get(id).FoeId == "krett_warship") warship = id;
            if (warship == 0) { Debug.LogError("Snapshot: no Krett warship in Trikk"); return; }
            HudShot.Crisp(() =>
            {
                Put(root, SolFeature.Of(sim).Start);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trikk-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trikk-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Put(root, sim.World.Bodies.Get(warship).Pos + new Vec2(-20f, 0f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trikk-warship");
                root.Driver.Step(75);
                Snapshot.DrawAll(root);
                Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trikk-fight");
                HudShot.Take(root, cam, hud, 1334, 750, true, "trikk-fight-phone");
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
