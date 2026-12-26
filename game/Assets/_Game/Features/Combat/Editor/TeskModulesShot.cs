using System.Collections.Generic;
using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Combat.Sim;
using GD.Features.Combat.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GD.Features.Combat.Editor
{
    /// <summary>The Tesk modules in pictures (out/unity/tesk-*.png): each fitted on a Mili and in the hall of Folio Station, and what the Garage and the HUD say after a ship with a Vault Cargo is lost.</summary>
    public static class TeskModulesShot
    {
        [SnapshotShot(237)]
        public static void Take(GameRoot old, Camera oldCam)
        {
            Show("vault", 4, 0);
            Show("ledger", 0, 1);
            Hand();
            Loss();
        }

        static GameRoot Game(Vec2 at, out HudView hud, out Camera cam, params Placed[] fitting)
        {
            EditorSceneManager.OpenScene(ProjectSetup.BootScene);
            var root = Object.FindAnyObjectByType<GameRoot>();
            var save = new SaveData { System = "setik", Home = "setik", X = at.X, Y = at.Y, Xp = 220000, Level = 40, Lode = 600000, Flying = "mili" };
            save.Lab.Done.Add("tesk");
            save.Ships.Add(new OwnedShip { Id = "mili", Paint = "steel", Hp = 300 });
            foreach (var id in new[] { "vault", "ledger", "thruster", "shield" }) save.Stock.Add(new Stocked(id, id == "vault" || id == "ledger" ? 3 : 1, 4));
            foreach (var id in new[] { "vault", "ledger" }) save.Stock.Add(new Stocked(id, 1, 1));   // what the Fit screen's Carry pose takes in hand
            save.Setups.Add(new Core.Sim.ShipSetup { Ship = "mili", Fitting = new List<Placed>(fitting) });
            typeof(GameRoot).GetField("carried", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, save);
            cam = root.Show();
            root.Driver.Freeze();
            root.Driver.Step(4);
            hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) Debug.LogError("Snapshot: no HUD");
            return root;
        }

        static Vec2 Folio => GD.Features.Sol.Sim.StarSystem.Find(GameData.Load(), "setik").Stations[0].At;

        static void Show(string module, int cell, int platform)
        {
            var root = Game(Folio, out var hud, out var cam, new Placed(module, 3, cell), new Placed("shield", 1, module == "vault" ? 0 : 1), new Placed("thruster", 1, 9));
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tesk-fit-" + module, h => ScreenRemote.Open?.Invoke("Fit", -1f, null));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tesk-shop-" + module, h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-" + platform));
                if (platform == 1) HudShot.Take(root, cam, hud, 844, 390, true, "tesk-shop-small", h => ScreenRemote.Open?.Invoke("Trade", -1f, "Buy-Pick-1"));
            });
        }

        /// <summary>In hand over an empty ship: where it lands, and what the line under the ship says it does.</summary>
        static void Hand()
        {
            var root = Game(Folio, out var hud, out var cam, new Placed("thruster", 1, 9));
            HudShot.Crisp(() =>
            {
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tesk-hand-vault", h => ScreenRemote.Open?.Invoke("Fit", -1f, "Carry-vault-7"));
                HudShot.Take(root, cam, hud, 844, 390, true, "tesk-hand-ledger-small", h => ScreenRemote.Open?.Invoke("Fit", -1f, "Carry-ledger-0"));
            });
        }

        /// <summary>A real loss: a rock beyond the rim hits the bare hull, and every View plays what follows.</summary>
        static void Loss()
        {
            var root = Game(Folio, out var hud, out var cam, new Placed("vault", 3, 4), new Placed("thruster", 1, 9));
            var world = root.Driver.Sim.World;
            var cargo = world.Find<Hold>().Get(1).Items;
            cargo.Add("iron", 1500); cargo.Add("pyrax", 700); cargo.Add("titanium", 2500);
            var circle = world.Find<Place>().Get(1);
            void Frame() { root.Draw(); root.Bodies.Draw(); Object.FindAnyObjectByType<CombatView>()?.Draw(); hud.Draw(); }
            for (var t = 0; t < 3600 && world.Ships.Get(1).Class == "mili"; t++)
            {
                world.Bodies.Get(1) = Body.At(circle.Middle + new Vec2(circle.Radius * 1.3f, 0f));
                ref var f = ref world.Find<Fighter>().Get(1);
                f.Hp = 1f; f.Shield = 0f;
                root.Driver.Step(1);
            }
            for (var t = 0; t < 70; t++) { Frame(); root.Driver.Step(1); }
            Frame();
            if (hud.OpenScreen != "Garage") Debug.LogError("Snapshot: the Garage did not open after the loss");
            HudShot.Crisp(() =>
            {
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tesk-loss", null);
                HudShot.Take(root, cam, hud, 844, 390, true, "tesk-loss-small", null);
                hud.Close();
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "tesk-loss-hold", null);
            });
        }
    }
}
