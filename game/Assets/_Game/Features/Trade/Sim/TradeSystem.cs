using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>Gives the ship its coins on the first tick (data/start.json), then carries out the deals of the tick's commands. A deal needs the ship to be over a <see cref="Dock"/>; the cargo is Core's
    /// <see cref="Hold"/> (Mining's store, none without Mining) and the modules go to the <see cref="Locker"/>.</summary>
    public sealed class TradeSystem : ISystem, IHasStores
    {
        readonly DataSet data;
        readonly TradeTuning tuning;
        readonly int startCoins;
        Store<Purse> purses;
        Store<Wallet> wallets;

        public TradeSystem(DataSet data)
        {
            this.data = data;
            tuning = TradeTuning.Of(data);
            startCoins = StartKit.Of(data).Coins;
        }

        public void AddStores(World world)
        {
            if (purses != null) throw new InvalidOperationException("this TradeSystem already belongs to a Simulation: make one per Simulation (TradeFeature.Systems)");
            purses = world.AddStore<Purse>(Purse.Hash, Purse.State);
            wallets = world.AddStore<Wallet>(Wallet.Hash);   // what spenders such as the lab see of the coins (Core's Wallet): Trade keeps it in step with the purse
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Ships.Has(id) && !purses.Has(id)) purses.Set(id, new Purse { Coins = startCoins });
                if (!purses.Has(id)) continue;
                if (!wallets.Has(id)) wallets.Set(id, new Wallet { Coins = purses.Get(id).Coins });
                ref var wallet = ref wallets.Get(id);
                purses.Get(id).Coins -= wallet.Spent;   // what others paid since the last step
                wallet.Spent = 0;
            }
            foreach (var c in sim.Commands)
            {
                if (!c.Type.StartsWith("trade.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !purses.Has(c.Entity) || !world.Bodies.Has(c.Entity)) continue;
                ref var purse = ref purses.Get(c.Entity);
                var no = Docked(world, c.Entity, out var dock);
                if (no == null) no = c.Type.StartsWith(TradeFeature.Resell + ":", StringComparison.Ordinal) ? Resell(sim, c, ref purse) : c.Type.StartsWith(TradeFeature.Sell, StringComparison.Ordinal) ? Sell(sim, c, ref purse) : c.Type.StartsWith(TradeFeature.Buy + ":", StringComparison.Ordinal) ? Buy(sim, c, dock, ref purse) : null;
                if (no == null) { purse.Message = null; purse.Version++; }
                else { purse.Message = no; purse.Refused++; }
            }
            for (int id = 1; id < world.NextId; id++)
                if (purses.Has(id)) wallets.Get(id).Coins = purses.Get(id).Coins;
        }

        static string Docked(World world, int ship, out Dock dock) =>
            Dock.At(world, world.Bodies.Get(ship).Pos, out dock) ? null : "Only at a station.";

        string Sell(Simulation sim, in Command c, ref Purse purse)
        {
            var holds = sim.World.Find<Hold>();
            if (holds == null || !holds.Has(c.Entity)) return "You have nothing to sell.";
            var items = holds.Get(c.Entity).Items;
            var only = c.Type.Length > TradeFeature.Sell.Length + 1 && c.Type[TradeFeature.Sell.Length] == ':' ? c.Type.Substring(TradeFeature.Sell.Length + 1) : null;
            var sold = false;
            for (int i = 0; i < items.Count; i++)
            {
                var n = items.AmountAt(i);
                if (n <= 0 || (only != null && items.IdAt(i) != only)) continue;
                var tier = Resource.Find(data, items.IdAt(i)).Tier;
                var coins = (int)(n * tuning.ResourceValue[tier]);
                items.Add(items.IdAt(i), -n);
                purse.Coins += coins;
                sim.Emit(new Event(TradeFeature.Sold, c.Entity, coins, value: n));
                sold = true;
            }
            return sold ? null : "You have nothing to sell.";
        }

        /// <summary>A module the ship owns and has not fitted goes back for a share of its price (data/trade.json sellShare). Which ones are free is Core's <see cref="Spare"/>, written by the fitting feature.</summary>
        string Resell(Simulation sim, in Command c, ref Purse purse)
        {
            var parts = c.Type.Split(':');
            var module = parts.Length == 3 ? ModuleKind.Find(data, parts[1]) : null;
            if (module == null || !int.TryParse(parts[2], out var number) || Mark.Find(data, number) == null) return "That is not a module.";
            var spares = sim.World.Spares;
            if (!spares.Has(c.Entity) || spares.Get(c.Entity).Free.Count(module.Id, number) < 1) return "You have none to spare: take it out of the ship first.";
            spares.Get(c.Entity).Free.Add(module.Id, number, -1);
            Locker.Of(sim.World, c.Entity).Items.Add(module.Id, number, -1);
            var coins = (int)(module.Price * Mark.Find(data, number).Price * tuning.SellShare);
            purse.Coins += coins;
            sim.Emit(new Event(TradeFeature.Resold, c.Entity, coins));
            return null;
        }

        string Buy(Simulation sim, in Command c, in Dock dock, ref Purse purse)
        {
            var parts = c.Type.Split(':');
            var shop = TradeFeature.ShopAt(data, dock.Name);
            if (shop == null) return "Nobody here sells anything.";
            var module = parts.Length == 3 ? ModuleKind.Find(data, parts[1]) : null;
            if (module == null || !int.TryParse(parts[2], out var number) || number != shop.Mark || Array.IndexOf(shop.Modules, module.Id) < 0) return "This is not sold here.";
            var price = module.Price * Mark.Find(data, number).Price;
            if (purse.Coins < price) return "Not enough coins.";
            purse.Coins -= price;
            Locker.Of(sim.World, c.Entity).Items.Add(module.Id, number, 1);
            sim.Emit(new Event(TradeFeature.Bought, c.Entity, price));
            return null;
        }
    }
}
