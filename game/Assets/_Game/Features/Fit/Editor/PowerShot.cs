using GD.App.View;
using GD.Core.Sim;
using GD.Core.View;
using GD.EditorTools;
using GD.Features.Fit.Sim;
using GD.Features.Fit.View;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using UnityEngine;

namespace GD.Features.Fit.Editor
{
    /// <summary>The pictures of the fitting milestone's last rules, for <c>node tools/unity.js shot</c> (out/unity/): the HUD's energy row after about a minute of a fight on a Nano with no Generator (power-drained), the Max Fighter with an
    /// M4 Shield, Generator and Cargo on deck 1 and in the module list (fit-m4, fit-m4-held), and the Trade screen's Buy tab with M3 offers that still lack ore and salvage (trade-missing). Taken last: it grants XP.</summary>
    public static class PowerShot
    {
        [SnapshotShot(99)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                var sim = root.Driver.Sim;
                HudShot.Go(root, hud, false);
                sim.World.Ships.Get(1).CombatUntil = 0;
                sim.Send(new Command(FitFeature.Take, 1, new Vec2(1, 0)));   // the Nano's Generator: 4 power made, 5 needed, a battery of 60
                root.Driver.Step(2);
                Debug.Log($"PowerShot: ship {sim.World.Ships.Get(1).Class}, fit answer \"{sim.World.Find<Fitted>().Get(1).Message}\"");
                sim.World.Ships.Get(1).CombatUntil = sim.Tick + 4000;   // in a fight, the way a hit or firing guns leaves it
                root.Driver.Step(1750);
                var b = sim.World.Find<Battery>().Get(1);
                Debug.Log($"PowerShot: battery {b.Charge} of {b.Max}, modules at {b.Power}");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "power-drained");
                sim.World.Ships.Get(1).CombatUntil = 0;
                sim.Send(new Command(FitFeature.PlaceOf("generator", 1), 1, new Vec2(1, 0)));
                root.Driver.Step(2);

                var stock = Locker.Of(sim.World, 1).Items;
                foreach (var kind in new[] { "shield", "generator", "cargo" }) { stock.Add(kind, 4, 2); stock.Add(kind, 3, 1); }
                sim.World.Ships.Get(1).Class = "maxf";   // boarded for the picture
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                sim.Send(new Command(FitFeature.PlaceOf("shield", 4), 1, new Vec2(0, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("cargo", 4), 1, new Vec2(2, 0)));
                sim.Send(new Command(FitFeature.PlaceOf("generator", 4), 1, new Vec2(8, 0)));
                root.Driver.Step(2);
                Snapshot.DrawAll(root);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-m4", h => h.Open(FitView.Screen));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "fit-m4-held", h => { h.Open(FitView.Screen); h.FrameRoot.GetComponentInChildren<FitScreen>().Select("generator", 4); });
                hud.Close();

                HudShot.Go(root, hud, true);
                sim.Send(new Command("levels.grant", 1, new Vec2(100000, 0)));
                root.Driver.Step(2);
                sim.World.Find<ModuleParts>().Get(1).Count = 10;
                sim.World.Find<Hold>().Get(1).Items.Add("titanium", 150);   // the M3 Cargo needs 200 Titanium and 10 Scrap
                sim.World.Find<Salvage>().Get(1).Items.Add("scrap", 4);
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-missing", h => ScreenRemote.Open("Trade", -1f, "Buy"));
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }
    }
}
