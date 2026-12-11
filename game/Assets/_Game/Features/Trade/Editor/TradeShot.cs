using GD.App.View;
using GD.Core.Sim;
using GD.EditorTools;
using GD.Features.Hud.Editor;
using GD.Features.Hud.View;
using GD.Features.Trade.Sim;
using UnityEngine;

namespace GD.Features.Trade.Editor
{
    /// <summary>Trade's pictures for <c>node tools/unity.js shot</c>: the Trade screen over the station with 210 Iron in the hold (out/unity/trade.png), and after selling it and buying a Repair Bot (trade-bought.png).</summary>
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
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade", h => h.Open(GD.Features.Trade.View.TradeView.Screen));
                sim.Send(new Command(TradeFeature.Sell, 1));
                root.Driver.Step(2);
                sim.Send(new Command(TradeFeature.BuyOf("repair", 1), 1));
                root.Driver.Step(2);
                HudShot.Take(root, cam, hud, 1920, 1080, false, "trade-bought", h => h.Open(GD.Features.Trade.View.TradeView.Screen));
                HudShot.Take(root, cam, hud, 2340, 1080, true, "trade-phone", h => h.Open(GD.Features.Trade.View.TradeView.Screen));
                hud.Close();
                HudShot.Go(root, hud, false);
            });
        }
    }
}
