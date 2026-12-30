using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Trade.Sim;
using GD.Features.Trade.View;
using UnityEngine;

namespace GD.Features.Trade.Editor
{
    /// <summary>Trade's pictures for <c>node tools/unity.js shot</c>: each tab of the Trade screen over the station with 210 Iron in the hold, on a desktop and a phone (out/unity/trade-&lt;tab&gt;[-phone].png), the Buy hall with a platform's pop-up open (trade-popup[-phone].png;
    /// the phone at 1334 x 750 = 667 x 375 at 2x, the smallest landscape phone), the Buy hall on a 4:3 screen (trade-buy-4x3.png), the Buy hall at Rime Station with two M2 items (trade-buy-rime[-phone].png) and a locked one's pop-up (trade-popup-rime.png), M3 goods on the tightest phone (trade-buy-tight-phone, trade-popup-m3-phone.png), the longest name (trade-buy-longest[-phone].png), two platforms with nothing for sale (trade-buy-empty.png), and after selling it and buying a Repair Bot (trade-bought.png), its platform on the way up (trade-fetch.png).</summary>
    public static class TradeShot
    {
        [SnapshotShot(6)]
        public static void Take(GameRoot root, Camera cam)
        {
            var hud = Object.FindAnyObjectByType<HudView>();
            if (!hud) { Debug.LogError("Snapshot: no HudView in the game"); return; }
            HudShot.Crisp(() =>
            {
                HudShot.Go(root, hud, true);
                var sim = root.Driver.Sim;
                sim.World.Find<Hold>().Get(1).Items.Add("iron", 210);
                root.Driver.Step(2);
                foreach (var tab in new[] { "Sell", "Buy" })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-" + tab.ToLowerInvariant(), h => Open(tab));
                    HudShot.Take(root, cam, hud, 2340, 1080, true, "trade-" + tab.ToLowerInvariant() + "-phone", h => Open(tab));
                }
                sim.World.Find<Cells>().Get(1).Count = 2;
                sim.World.Find<ModuleParts>().Get(1).Count = 5;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-cells-some", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 667, 375, true, "trade-cells-some-phone", h => Open("Buy"));
                sim.World.Find<Cells>().Get(1).Max = 50; sim.World.Find<Cells>().Get(1).Count = 50;
                sim.World.Find<ModuleParts>().Get(1).Count = 23;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-cells-full", h => Open("Buy"));
                sim.World.Find<Cells>().Get(1).Max = 4; sim.World.Find<Cells>().Get(1).Count = 0;
                sim.World.Find<ModuleParts>().Get(1).Count = 0;
                HudShot.Take(root, cam, hud, 1600, 1200, false, "trade-buy-4x3", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-popup", h => Open("Buy-Pick-4"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-popup-phone", h => Open("Buy-Pick-1"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-buy-small-phone", h => Open("Buy"));
                Empty(root);
                SellAs(sim, "Rime Station");
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-buy-rime", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-buy-rime-phone", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-popup-rime", h => Open("Buy-Pick-1"));
                SellAs(sim, "Skein Station");   // M3 goods on the tightest phone: long names, and a pop-up whose words scroll
                HudShot.Take(root, cam, hud, 844, 390, true, "trade-buy-tight-phone", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 844, 390, true, "trade-popup-m3-phone", h => Open("Buy-Pick-0"));
                SellAs(sim, "Bloom Station");   // the longest name: Lightless Drive M3
                HudShot.Take(root, cam, hud, 844, 390, true, "trade-buy-longest-phone", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 1024, 768, false, "trade-buy-longest", h => Open("Buy"));
                SellAs(sim, "Flint Station", "krett");
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-foreign", h => Open("Buy"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-foreign-phone", h => Open("Sell"));
                SellAs(sim, "Earth Station");
                Many(sim);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-sell-many", h => Open("Sell-Ore-titanium"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-sell-many-phone", h => Open("Sell-Ore-titanium"));
                ref var hold = ref sim.World.Find<Hold>().Get(1);
                for (var i = 0; i < 6; i++) hold.Items.Add(hold.Items.IdAt(i), 4000 + 1700 * i);   // a late game's hold
                HudShot.Take(root, cam, hud, 667, 375, true, "trade-sell-thousands-phone", h => Open("Sell"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-sell-thousands", h => Open("Sell"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-slide", h =>
                {
                    Open("Sell");
                    var screen = h.FrameRoot.GetComponentInChildren<TradeScreen>();
                    screen.Show(1);
                    screen.Tick(.27f);
                });
                sim.Send(new Command(TradeFeature.BuyOf("repair", 1), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-sell-spares", h =>
                {
                    Open("Sell");
                    var screen = h.FrameRoot.GetComponentInChildren<TradeScreen>();
                    screen.NextGoods();
                    for (var i = 0; i < 80; i++) screen.Tick(.05f);
                });
                sim.Send(new Command(TradeFeature.Sell, 1));
                root.Driver.Step(2);
                sim.Send(new Command(TradeFeature.BuyOf("repair", 1), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-bought", h => Open("Sell"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-fetch", h => Fetch(root, h));
                hud.Close();
                HudShot.Go(root, hud, false);
            });

            void Empty(GameRoot root)
            {
                ShopItem[] items = null;
                ShopItem a = default, b = default;
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-buy-empty", h =>
                {
                    Open("Buy");
                    items = h.FrameRoot.GetComponentInChildren<TradeScreen>().Sells.Items;
                    (a, b) = (items[1], items[6]);
                    items[1] = items[6] = default;
                    Open("Buy");
                });
                if (items != null) (items[1], items[6]) = (a, b);
            }
        }

        /// <summary>Buys what stands on platform 6 in its pop-up, and most of the platform's way up.</summary>
        static void Fetch(GameRoot root, HudView hud)
        {
            Open("Buy-Pick-6");
            var screen = hud.FrameRoot.GetComponentInChildren<TradeScreen>();
            screen.PopupBuy.Button.onClick.Invoke();
            root.Driver.Step(2);
            screen.Refresh();
            screen.Tick(.6f);
        }

        /// <summary>The dock the ship is over sells what another station sells (the shop is found by the dock's name).</summary>
        static void SellAs(Simulation sim, string station, string race = null)
        {
            for (var id = 1; id < sim.World.NextId; id++) if (sim.World.Docks.Has(id)) { sim.World.Docks.Get(id).Name = station; sim.World.Docks.Get(id).Race = race; }
        }

        /// <summary>A big hold with some of every ore.</summary>
        static void Many(Simulation sim)
        {
            ref var hold = ref sim.World.Find<Hold>().Get(1);
            for (var i = 0; i < hold.Items.Count; i++) hold.Items.Add(hold.Items.IdAt(i), 8 + 12 * (i * 7 % 10));
        }

        /// <summary>The Trade screen on a tab, the way a scenario's snapshot opens it.</summary>
        static void Open(string tab) => GD.Core.View.ScreenRemote.Open(GD.Features.Trade.View.TradeView.Screen, -1f, tab);
    }
}
