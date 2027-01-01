using GD.Core.Sim;
using GD.Core.View;
using GD.Data;
using GD.Features.Trade.Sim;

namespace GD.Features.Trade.View
{
    /// <summary>Trade's View: the lode of the HUD and the Trade screen (docs/design/07-ui-controls.md → GUI; design/gdd-data.js → ui.screens → trade; <see cref="TradeScreen"/>). It only turns presses into
    /// commands and draws what the Sim says. The key that opens it is the HUD's, shown over a station.</summary>
    public static class TradeView
    {
        public const string Screen = "Trade";

        public static void Start(ViewContext view)
        {
            view.Hud.Amount(HudSlots.Lode, Lode);
            view.Hud.Unlocks((sim, player, into) => { foreach (var mark in view.Data.Get(Mark.Topic())) into.Add(new Unlock(mark.Level, "Fit", mark.Name + " modules")); });
            view.Hud.Sale = new Ledger(view);
            view.Hud.GoodsOf = (sim, player, station) => Goods(view.Data, sim, player, station);
            view.Hud.Half(Screen);
            view.Hud.Screen(Screen, (content, big) => content.gameObject.AddComponent<TradeScreen>().Init(view, big));
            view.Hud.About(Screen, "lode");
        }

        /// <summary>The keys of the cargo window for a ship with a Ledger: what each ore brings here, and the command that sells it.</summary>
        sealed class Ledger : ICargoSale
        {
            readonly ViewContext view;

            public Ledger(ViewContext view) { this.view = view; }

            public bool Here(Simulation sim, int player, out int percent)
            {
                percent = 0;
                if (!sim.World.Stats.Has(player) || sim.World.Stats.Get(player).Remote <= 0f) return false;
                percent = TradeFeature.SellPercent(sim, player, out _);
                return true;
            }

            public int Pays(Simulation sim, int player, string ore, int percent)
            {
                var held = Hold.Count(sim.World, player, ore);
                return TradeFeature.Pays(TradeTuning.Of(view.Data), sim.World, player, Resource.Find(view.Data, ore).Tier, held, held, percent);
            }

            public void Sell(string ore) => view.Driver.Sim?.Send(new Command(TradeFeature.SellOf(ore), view.Player));
        }

        /// <summary>What a station sells, for the Map.</summary>
        static ShopGood[] Goods(DataSet data, Simulation sim, int player, string station) => TradeFeature.ShopAt(data, station) is { } shop
            ? System.Array.ConvertAll(shop.Items, i => { var module = ModuleKind.Find(data, i.Module); return new ShopGood(module.Name, i.Mark, ModuleCosts.Terms(data, sim.World, player, module, i.Mark).Price, module.NameAt(i.Mark)); }) : null;

        static long? Lode(Simulation sim, int player)
        {
            var purses = sim.World.Find<Purse>();
            return purses != null && purses.Has(player) ? purses.Get(player).Lode : (long?)null;
        }
    }
}
