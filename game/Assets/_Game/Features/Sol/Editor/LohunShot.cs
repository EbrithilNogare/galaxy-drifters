using System.Collections.Generic;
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
    /// <summary>Lohun in pictures (out/unity/lohun-*.png): the arrival beside Bloom Station, the map, an old Oolm wreck, and the trail of "Lights off": before its first mark, with the lights just off, at its second mark (a phone too).</summary>
    public static class LohunShot
    {
        [SnapshotShot(229)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, new SaveData { System = "lohun", Level = 40, Xp = 220000, Missions = new MissionsSave { Track = "m", Done = new List<string> { "night-shift", "past-mars", "copper", "impossible-star", "sieve", "pulse", "other-side", "home-aurelite", "three-four", "slowly-wehla", "burn", "map-wrecks", "out-dark" } } });
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(2);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: the game in Lohun has no HudView"); return; }
            HudShot.Crisp(() =>
            {
                Stay(root, SolFeature.Of(root.Driver.Sim).Start, 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-start");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-map", h => ScreenRemote.Open?.Invoke("Map", 5f, "System"));
                hud.Close();
                Stay(root, new Vec2(-165f, -222f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-wreck");
                Stay(root, new Vec2(-206f, 45f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-first-mark");
                Stay(root, new Vec2(-190f, 60f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-lights-off");
                Stay(root, new Vec2(-60f, 10f), 3);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "lohun-second-mark");
                HudShot.Take(root, cam, hud, 1334, 750, true, "lohun-second-mark-phone");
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
