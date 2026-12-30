using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>Plain speech in pictures (out/unity/speech-*.png): a Krett warship in Trikk and an Oolm in the dark of Lohun say what they want before they attack, desktop and phone.</summary>
    public static class PlainSpeechShot
    {
        [SnapshotShot(239)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            foreach (var (system, foe, race) in new[] { ("trikk", "krett_warship", "krett"), ("lohun", "oolm_scout", "oolm") })
            {
                EditorSceneManager.OpenScene(ProjectSetup.BootScene);
                var root = Object.FindAnyObjectByType<GameRoot>();
                var save = new SaveData { System = system, Level = 40, Xp = 220000, Lab = new LabSave() };
                save.Lab.Done.Add(race); save.Skills.Learned.Add("plain-speech");
                typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
                var cam = root.Show();
                root.Driver.Freeze();
                root.Driver.Step(4);
                var hud = Object.FindAnyObjectByType<HudView>();
                var eye = Object.FindAnyObjectByType<GameCamera>();
                var world = root.Driver.Sim.World;
                var one = 0;
                for (int id = 1; id < world.NextId && one == 0; id++) if (world.Npcs.Has(id) && !world.Npcs.Get(id).Friendly && world.Npcs.Get(id).FoeId == foe) one = id;
                if (!hud || one == 0) { Debug.LogError($"Snapshot: no HUD or no {foe} in {system}"); return; }
                HudShot.Crisp(() =>
                {
                    for (int i = 0; i < 2 * Simulation.TickRate; i++) { world.Bodies.Set(1, Body.At(world.Bodies.Get(one).Pos + new Vec2(-4f, -17f))); root.Driver.Step(1); if (i % 10 == 0) Snapshot.DrawAll(root); }
                    Snapshot.DrawAll(root);
                    eye.LookAt(root.Bodies.Of(1).position);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "speech-" + race);
                    HudShot.Take(root, cam, hud, 844, 390, true, "speech-" + race + "-phone");
                });
            }
        }
    }
}
