using System.Linq;
using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Missions.Sim;
using GD.Features.Missions.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The first missions of Ember Reach in pictures (out/unity/ember-*.png): each on the Missions screen and on the HUD's line, one also on a phone.</summary>
    public static class EmberMissionsShot
    {
        [SnapshotShot(216)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            foreach (var (mission, system, x, y, progress) in new[] { ("other-side", "kilns", -350f, 120f, 0), ("home-aurelite", "kilns", -310f, 195f, 40), ("three-four", "trikk", 0f, 360f, 0) })
            {
                EditorSceneManager.OpenScene(ProjectSetup.BootScene);
                var root = Object.FindAnyObjectByType<GameRoot>();
                var save = new SaveData { System = system, X = x, Y = y, Xp = 60000, Level = 14, Lode = 40000 };
                save.Missions = new MissionsSave { Track = MissionsFeature.Main, Progress = progress };
                foreach (var id in new[] { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "home-aurelite" }.TakeWhile(id => id != mission)) save.Missions.Done.Add(id);
                typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
                var cam = root.Show();
                root.Driver.Freeze();
                root.Driver.Step(4);
                var hud = Object.FindAnyObjectByType<HudView>();
                if (!hud) { Debug.LogError("Snapshot: no HUD in " + system); return; }
                HudShot.Crisp(() =>
                {
                    Snapshot.DrawAll(root);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "ember-" + mission + "-hud", h => h.Close());
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "ember-" + mission, h => { h.Open(MissionsView.Screen); MissionsShot.Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                    HudShot.Take(root, cam, hud, 1334, 750, true, "ember-" + mission + "-phone", h => { h.Open(MissionsView.Screen); MissionsShot.Screen()?.Show(MissionsScreen.TabActive, MissionsFeature.Main); });
                });
            }
        }
    }
}
