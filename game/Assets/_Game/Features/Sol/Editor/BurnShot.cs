using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Sol.Sim;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Sol.Editor
{
    /// <summary>The Burn in pictures (out/unity/burn-*.png): the arrival among old hulks, a front from afar and close by while the Krett and the Wenna fight, the big ships' front, and the map; the battle on a phone too.</summary>
    public static class BurnShot
    {
        [SnapshotShot(219)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "burn" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Burn has no HudView"); return; }
            var system = SolFeature.Of(root.Driver.Sim);
            Vec2 Front(string name) => (system.Homes.Single(h => h.Id == "krett-" + name).At + system.Homes.Single(h => h.Id == "wenna-" + name).At) * .5f;
            HudShot.Crisp(() =>
            {
                Stay(root, system.Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "burn-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "burn-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Stay(root, new Vec2(-185f, 208f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "burn-hulks");
                var north = Front("north");
                Stay(root, north * (1f - 90f / north.Length), 360);
                Stay(root, north, 2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "burn-battle");
                HudShot.Take(root, cam, hud, 1334, 750, true, "burn-battle-phone");
                var west = Front("west");
                Stay(root, west * (1f - 90f / west.Length), 360);
                Stay(root, west, 2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "burn-warships");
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
