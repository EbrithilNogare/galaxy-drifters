using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.SystemRules.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.SystemRules.Editor
{
    /// <summary>Pictures of the short sight of a dark system, zoomed out and in and on a phone. No dark system is built yet: the Fence's pirates stand in one.</summary>
    public static class DarkSightShot
    {
        [SnapshotShot(211)]
        public static void Take(GameRoot unused, Camera unusedCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "fence" });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            var sight = Object.FindAnyObjectByType<DarkSight>();
            var sim = root.Driver.Sim;
            sim.World.Conditions.Set(1, new Conditions { Speed = 1f, Sensors = .5f, Forgets = .5f, View = 600f, Clear = 120f });
            for (int id = 2; id < sim.World.NextId; id++)
            {
                if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).Friendly || !sim.World.Bodies.Has(id)) continue;
                sim.World.Bodies.Get(1) = Body.At(sim.World.Bodies.Get(id).Pos + new Vec2(-18f, 0f));
                break;
            }
            root.Driver.Step(1);
            var eye = Object.FindAnyObjectByType<GameCamera>();
            HudShot.Crisp(() =>
            {
                foreach (var (name, w, h, big, near) in new[] { ("dark-sight", 1920, 1080, false, false), ("dark-sight-near", 1920, 1080, false, true), ("dark-sight-phone", 2340, 1080, true, false) })
                {
                    eye.SetZoom(near ? eye.ZoomMax * .5f : eye.ZoomMax);
                    sight.Draw();
                    HudShot.Take(root, cam, hud, w, h, big, name);
                }
                eye.SetZoom(eye.ZoomMax);
            });
        }
    }
}
