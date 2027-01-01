using System.Collections.Generic;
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
    /// <summary>The Umbra's Echo Dish in pictures (out/unity/echo-*.png): fitted on a Mili, in the hall of Hark Station, and flight in the dark of Uloh without it and with it.</summary>
    public static class EchoDishShot
    {
        [SnapshotShot(212)]
        public static void Take(GameRoot unused, Camera unusedCam)
        {
            HudShot.Crisp(() =>
            {
                if (!Load(true, -190f, -90f, out var root, out var cam, out var hud)) return;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "echo-fit", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                HudShot.Take(root, cam, hud, 844, 390, true, "echo-fit-phone", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "echo-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-0"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "muffler-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-1"));
                foreach (var fitted in new[] { false, true })
                    foreach (var phone in new[] { false, true })
                    {
                        if (!Load(fitted, -150f, -62f, out root, out cam, out hud)) return;
                        Object.FindAnyObjectByType<DarkSight>().Draw();
                        HudShot.Take(root, cam, hud, phone ? 844 : 1920, phone ? 390 : 1080, phone, "echo-dark-" + (fitted ? "dish" : "none") + (phone ? "-phone" : ""));
                    }
            });
        }

        static bool Load(bool fitted, float x, float y, out GameRoot root, out Camera cam, out HudView hud)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "uloh", X = x, Y = y, Xp = 220000, Level = 40, Lode = 400000, Flying = "mili" };
            save.Missions.Done.AddRange(new[] { "voice-dark", "their-harbour" });
            save.Lab.Parts = 9;
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked("echo", 3, 1));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = fitted ? new List<Placed> { new Placed("echo", 3, 0) } : new List<Placed>() });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) Debug.LogError("Snapshot: no HudView in the game");
            return hud;
        }
    }
}
