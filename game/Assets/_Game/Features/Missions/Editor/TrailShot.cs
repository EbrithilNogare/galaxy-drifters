using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Missions.Editor
{
    /// <summary>The trail in the Burn in pictures (out/unity/trail-*.png): the first mark breathing, found with the line running to the second (a phone too), the map with the next place, and the whole constellation.</summary>
    public static class TrailShot
    {
        [SnapshotShot(224)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, Save());
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in the Burn has no HudView"); return; }
            HudShot.Crisp(() =>
            {
                var marks = MissionOf().Marks;
                Stay(root, marks[0].At + new Vec2(18f, 6f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trail-next");
                Stay(root, marks[0].At, 3);
                Stay(root, marks[0].At + new Vec2(-16f, 8f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trail-found");
                HudShot.Take(root, cam, hud, 1334, 750, true, "trail-found-phone");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trail-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trail-mission", h => ScreenRemote.Open?.Invoke("Missions", -1f, null));
                hud.Close();
                for (int i = 1; i < marks.Length; i++) Stay(root, marks[i].At, 2);
                Stay(root, marks[4].At + new Vec2(14f, 10f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trail-star");
            });
        }

        static GD.Features.Missions.Sim.MainMission MissionOf() => System.Linq.Enumerable.First(GameData.Load().Get(GD.Features.Missions.Sim.MainMission.Topic()), m => m.Id == "map-wrecks");

        static SaveData Save()
        {
            var save = new SaveData { System = "burn", X = 336f, Y = 90f, Level = 30, Xp = 130000 };
            save.Missions = new MissionsSave { Track = "m" };
            foreach (var m in GameData.Load().Get(GD.Features.Missions.Sim.MainMission.Topic())) if (m.Id != "map-wrecks") save.Missions.Done.Add(m.Id);
            return save;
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
