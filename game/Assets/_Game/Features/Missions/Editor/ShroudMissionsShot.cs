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
    /// <summary>The last missions of Shroud, main and side ones, in pictures (out/unity/shroud-*.png): each on the Missions screen, at the holo table and on the HUD's line, desktop and phone; The Tesk price with and without the gel in salvage.</summary>
    public static class ShroudMissionsShot
    {
        [SnapshotShot(217)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            foreach (var (mission, system, x, y, gel) in new[] { ("to-keep-the-relay", "leaving", 215f, -200f, 0), ("tesk-price", "setik", 0f, 0f, 0), ("tesk-price", "setik", 0f, 0f, 40), ("go-on", "leaving", 44f, 34f, 0), ("missing-sun", "hollow", 10f, 0f, 0), ("what-is-left", "hollow", 10f, 0f, 0), ("glass-hums", "setik", 0f, 0f, 0) })
            {
                EditorSceneManager.OpenScene(ProjectSetup.BootScene);
                var root = Object.FindAnyObjectByType<GameRoot>();
                var save = new SaveData { System = system, X = x, Y = y, Xp = 220000, Level = 40, Lode = 400000 };
                save.Missions = new MissionsSave();
                var all = GameData.Load().Get(MainMission.Topic());
                foreach (var id in all.Select(m => m.Id).TakeWhile(id => id != mission)) save.Missions.Done.Add(id);
                var key = all.Single(m => m.Id == mission).Side ? MissionsFeature.SideKey(mission) : MissionsFeature.Main;
                save.Missions.Track = key;
                typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
                var cam = root.Show();
                root.Driver.Freeze();
                root.Driver.Step(4);
                if (gel > 0) root.Driver.Sim.World.Find<Salvage>().Get(1).Items.Add("gel", gel);
                root.Driver.Step(1);
                var name = mission + (gel > 0 ? "-have" : "");
                var hud = Object.FindAnyObjectByType<HudView>();
                if (!hud) { Debug.LogError("Snapshot: no HUD in " + system); return; }
                HudShot.Crisp(() =>
                {
                    Snapshot.DrawAll(root);
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "shroud-" + name + "-hud", h => h.Close());
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "shroud-" + name, h => { h.Open(MissionsView.Screen); MissionsShot.Screen()?.Show(MissionsScreen.TabActive, key); });
                    HudShot.Take(root, cam, hud, 844, 390, true, "shroud-" + name + "-phone", h => { h.Open(MissionsView.Screen); MissionsShot.Screen()?.Show(MissionsScreen.TabActive, key); });
                });
            }
        }
    }
}
