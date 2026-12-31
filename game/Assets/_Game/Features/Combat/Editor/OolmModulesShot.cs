using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The Oolm modules in pictures (out/unity/oolm-*.png): each fitted on a Mili, and in the hall of Bloom Station.</summary>
    public static class OolmModulesShot
    {
        [SnapshotShot(230)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Show("lightless", 0);
            Show("budding", 1);
            Show("lightless", 0, true);
            Show("budding", 1, true);
        }

        static void Show(string module, int pedestal, bool turned = false)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "lohun", X = -285, Y = 5, Xp = 220000, Level = 40, Lode = 400000, Flying = "mili" };
            save.Lab.Done.Add("oolm");
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var id in new[] { "lightless", "budding", "thruster" }) save.Stock.Add(new Stocked(id, id == "thruster" ? 1 : 3, 1));
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed> { new Placed(module, 3, 0, turned) } });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            var cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HUD"); return; }
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "oolm-fit-" + module + (turned ? "-turned" : ""), h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                if (!turned) HudShot.Take(root, cam, hud, 1920, 1080, false, "oolm-shop-" + module, h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-" + pedestal));
            });
        }
    }
}
