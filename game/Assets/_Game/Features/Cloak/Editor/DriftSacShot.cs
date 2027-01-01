using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Cloak.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Cloak.Editor
{
    /// <summary>The Oolm's Drift Sac in pictures (out/unity/drift-*.png): fitted on a Mili, in the hall of Bloom Station, and the ship that lies still in the Sieve, gone from sight.</summary>
    public static class DriftSacShot
    {
        [SnapshotShot(213)]
        public static void Take(GameRoot unused, Camera unusedCam)
        {
            HudShot.Crisp(() =>
            {
                if (!Load("lohun", -285f, 5f, out var root, out var cam, out var hud)) return;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "drift-fit", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                foreach (var module in new[] { "drift", "echo", "muffler", "bell" })
                {
                    if (!Load("lohun", -285f, 5f, out root, out cam, out hud, module, true)) return;
                    HudShot.Take(root, cam, hud, 1920, 1080, false, module + "-fit-turned", h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                }
                if (!Load("lohun", -285f, 5f, out root, out cam, out hud)) return;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "drift-shop", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-2"));
                foreach (var phone in new[] { false, true })
                {
                    if (!Load("sieve", -125f, -150f, out root, out cam, out hud)) return;
                    root.Driver.Step(3 * Simulation.TickRate);
                    var cloak = Object.FindAnyObjectByType<CloakView>();
                    int w = phone ? 844 : 1920, h = phone ? 390 : 1080;
                    cloak.Draw(.5f);
                    HudShot.Take(root, cam, hud, w, h, phone, phone ? "drift-adrift-phone" : "drift-adrift", h2 => cloak.DrawThrough(h2.Root.Canvas.worldCamera, w, h, phone));
                }
            });
        }

        static bool Load(string system, float x, float y, out GameRoot root, out Camera cam, out HudView hud, string module = "drift", bool turned = false)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = system, X = x, Y = y, Xp = 220000, Level = 40, Lode = 900000, Flying = "mili" };
            save.Lab.Done.Add("oolm");
            save.Lab.Parts = 9;
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            save.Stock.Add(new Stocked(module, 3, 1));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed(module, 3, 0, turned) } });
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
