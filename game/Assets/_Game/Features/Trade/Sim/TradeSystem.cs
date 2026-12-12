using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>Gives the ship its coins on the first tick (data/start.json), then carries out the deals of the tick's commands. A deal needs the ship to be over a <see cref="Dock"/>; the cargo is Core's
    /// <see cref="Hold"/> (Mining's store, none without Mining) and the modules go to the <see cref="Locker"/>.</summary>
    public sealed class TradeSystem : ISystem, IHasStores, ISaves
    {
        readonly DataSet data;
        readonly TradeTuning tuning;
        readonly int startCoins;
        Store<Purse> purses;
        Store<Wallet> wallets;
        Store<Market> markets;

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
            markets = world.AddStore<Market>(Market.Hash);   // what a piece of cargo is worth, for features that price it (contracts)
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Ships.Has(id) && !purses.Has(id)) purses.Set(id, new Purse { Coins = startCoins });
                if (!purses.Has(id)) continue;
                if (!wallets.Has(id)) wallets.Set(id, new Wallet { Coins = purses.Get(id).Coins });
                if (!markets.Has(id)) markets.Set(id, new Market { ValueByTier = tuning.ResourceValue });
                ref var wallet = ref wallets.Get(id);
                // what others paid since the last step; a spender that skipped TryPay must not push the purse below 0 (a negative purse would sell and buy with debt), so it stops at 0
                purses.Get(id).Coins = (int)Math.Min((long)Math.Max(0, purses.Get(id).Coins - wallet.Spent) + wallet.Earned, int.MaxValue);   // and what earners (missions) paid
                if (wallet.Earned > 0) purses.Get(id).Version++;
                wallet.Spent = 0; wallet.Earned = 0;
            }
            foreach (var c in sim.Commands)
            {
                if (c.Type == TradeFeature.Grant && purses.Has(c.Entity) && c.Point.X > 0f)
                {
                    ref var rich = ref purses.Get(c.Entity);
                    rich.Coins = (int)Math.Min((long)rich.Coins + (long)c.Point.X, GD.Core.Sim.Save.MaxSingle);
                    rich.Version++;
                    continue;
                }
                if (!c.Type.StartsWith("trade.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !purses.Has(c.Entity) || !world.Bodies.Has(c.Entity)) continue;
                ref var purse = ref purses.Get(c.Entity);
                var no = Docked(world, c.Entity, out var dock);
                if (no == null) no = Deal(sim, c, dock, ref purse);
                if (no == null) { purse.Message = null; purse.Version++; }
                else { purse.Message = no; purse.Refused++; }
            }
            for (int id = 1; id < world.NextId; id++)
                if (purses.Has(id)) wallets.Get(id).Coins = purses.Get(id).Coins;
        }

        /// <summary>The save's coins are the purse's (less what a spender took and plus what an earner paid since Trade's last step).</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!purses.Has(player)) return;
            var w = wallets.Has(player) ? wallets.Get(player) : default;
            into.Coins = (int)Math.Min((long)Math.Max(0, purses.Get(player).Coins - w.Spent) + w.Earned, GD.Core.Sim.Save.MaxSingle);
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            purses.Set(player, new Purse { Coins = from.Coins });
            wallets.Set(player, new Wallet { Coins = from.Coins });
        }

        string Deal(Simulation sim, in Command c, in Dock dock, ref Purse purse)
        {
            if (c.Type == TradeFeature.Cell) return BuyCell(sim, c, ref purse);
            if (c.Type.StartsWith(TradeFeature.Resell + ":", StringComparison.Ordinal)) return Resell(sim, c, ref purse);
            if (c.Type.StartsWith(TradeFeature.Sell, StringComparison.Ordinal)) return Sell(sim, c, ref purse);
            if (c.Type.StartsWith(TradeFeature.Buy + ":", StringComparison.Ordinal)) return Buy(sim, c, dock, ref purse);
            return null;
        }

        /// <summary>One fuel cell for <see cref="TradeTuning.CellPrice"/> coins, when Core's <see cref="Cells"/> store (the lab's) has room for it.</summary>
        string BuyCell(Simulation sim, in Command c, ref Purse purse)
        {
            var cells = sim.World.Find<Cells>();
            if (cells == null || !cells.Has(c.Entity)) return "You have no store for fuel cells.";
            ref var store = ref cells.Get(c.Entity);
            if (!store.HasRoom) return "The cell store is full.";
            if (purse.Coins < tuning.CellPrice) return "Not enough coins.";
            purse.Coins -= tuning.CellPrice;
            store.Count++;
            sim.Emit(new Event(TradeFeature.CellBought, c.Entity, tuning.CellPrice));
            return null;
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
            if (TradeFeature.ShopsAt(data, dock.Name).Count == 0) return "Nobody here sells anything.";
            var module = parts.Length == 3 ? ModuleKind.Find(data, parts[1]) : null;
            if (module == null || !int.TryParse(parts[2], out var number) || TradeFeature.ShopFor(data, dock.Name, module.Id, number) == null) return "This is not sold here.";
            var mark = Mark.Find(data, number);
            var price = module.Price * mark.Price;
            var ranks = sim.World.Find<Rank>();   // Levels writes it; without it the player is level 1
            var level = ranks != null && ranks.Has(c.Entity) ? Math.Max(1, ranks.Get(c.Entity).Level) : 1;
            if (level < mark.Level) return "Needs level " + mark.Level + ".";
            var owned = sim.World.Find<ModuleParts>();
            if (mark.Parts > 0 && (owned == null || !owned.Has(c.Entity) || owned.Get(c.Entity).Count < mark.Parts)) return "Not enough module parts.";
            if (purse.Coins < price) return "Not enough coins.";
            if (mark.Parts > 0) owned.Get(c.Entity).Count -= mark.Parts;
            purse.Coins -= price;
            Locker.Of(sim.World, c.Entity).Items.Add(module.Id, number, 1);
            sim.Emit(new Event(TradeFeature.Bought, c.Entity, price));
            return null;
        }
    }
}
