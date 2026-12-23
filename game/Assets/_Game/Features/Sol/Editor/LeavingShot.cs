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
    /// <summary>The Leaving in pictures for <c>node tools/unity.js shot</c> (out/unity/leaving-*.png, desktop 1920 × 1080): the start, the hole in its broken ring, the torn side of the ring, a hidden Oolm close by, the same one seen, a warship, and the Map's plate.</summary>
    public static class LeavingShot
    {
        [SnapshotShot(228)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "leaving", Level = 40, Xp = 220000 });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Leaving has no HudView"); return; }
            var sim = root.Driver.Sim;
            HudShot.Crisp(() =>
            {
                Put(root, SolFeature.Of(sim).Start);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "leaving-start");
                Put(root, new Vec2(-6f, 22f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "leaving-hole");
                Put(root, new Vec2(24f, -28f));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "leaving-break");
                Beside("oolm_scout", 14f, "leaving-hidden");
                Beside("oolm_warship", 20f, "leaving-warship");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "leaving-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
            });

            void Beside(string foe, float away, string name)
            {
                for (var id = 2; id < sim.World.NextId; id++)
                {
                    if (!sim.World.Npcs.Has(id) || sim.World.Npcs.Get(id).FoeId != foe || !sim.World.Bodies.Has(id)) continue;
                    Put(root, sim.World.Bodies.Get(id).Pos + new Vec2(-away, 0f));
                    HudShot.Take(root, cam, hud, 1920, 1080, false, name);
                    for (var i = 0; i < 40 && Cloaked.Is(sim.World, id); i++) root.Driver.Step(15);
                    root.Driver.Step(6);
                    Snapshot.DrawAll(root);
                    Object.FindAnyObjectByType<GameCamera>().LookAt(root.Bodies.Of(1).position);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, name + "-seen");
                    return;
                }
                Debug.LogError("Snapshot: no " + foe + " in the Leaving");
            }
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
