using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Trade.Sim;
using UnityEngine;

namespace GD.Features.Trade.Editor
{
    /// <summary>Trade's pictures for <c>node tools/unity.js shot</c>: each tab of the Trade screen over the station with 210 Iron in the hold, on a desktop and a phone (out/unity/trade-&lt;tab&gt;[-phone].png), the Buy hall with a pedestal's pop-up open (trade-popup[-phone].png;
    /// the phone at 1334 x 750 = 667 x 375 at 2x, the smallest landscape phone), the Mk3 list with four modules (trade-buy-m3.png), and after selling it and buying a Repair Bot (trade-bought.png).</summary>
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
                foreach (var tab in new[] { "Sell", "Buy", "Cells" })
                {
                    HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-" + tab.ToLowerInvariant(), h => Open(tab));
                    HudShot.Take(root, cam, hud, 2340, 1080, true, "trade-" + tab.ToLowerInvariant() + "-phone", h => Open(tab));
                }
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-popup", h => Open("Buy-M1-Pick-4"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-popup-phone", h => Open("Buy-M1-Pick-1"));
                HudShot.Take(root, cam, hud, 1334, 750, true, "trade-buy-small-phone", h => Open("Buy-M1"));
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-buy-m3", h => Open("Buy-M3"));
                sim.Send(new Command(TradeFeature.Sell, 1));
                root.Driver.Step(2);
                sim.Send(new Command(TradeFeature.BuyOf("repair", 1), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-bought", h => Open("Sell"));
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }

        /// <summary>The Trade screen on a tab, the way a scenario's snapshot opens it.</summary>
        static void Open(string tab) => GD.Core.View.ScreenRemote.Open(GD.Features.Trade.View.TradeView.Screen, -1f, tab);
    }
}
