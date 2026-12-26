using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>Gives the ship its lode on the first tick (data/start.json), then carries out the deals of the tick's commands. A deal needs the ship to be over a <see cref="Dock"/>, but a ship with a Ledger sells cargo anywhere (<see cref="TradeFeature.SellPercent"/>); the cargo is Core's
    /// <see cref="Hold"/> (Mining's store, none without Mining) and the modules go to the <see cref="Locker"/>.</summary>
    public sealed class TradeSystem : ISystem, IHasStores, ISaves
    {
        readonly DataSet data;
        readonly TradeTuning tuning;
        readonly int startLode;
        Store<Purse> purses;
        Store<Wallet> wallets;
        Store<Market> markets;

        public TradeSystem(DataSet data)
        {
            this.data = data;
            tuning = TradeTuning.Of(data);
            startLode = StartKit.Of(data).Lode;
        }

        public void AddStores(World world)
        {
            if (purses != null) throw new InvalidOperationException("this TradeSystem already belongs to a Simulation: make one per Simulation (TradeFeature.Systems)");
            purses = world.AddStore<Purse>(Purse.Hash, Purse.State);
            wallets = world.AddStore<Wallet>(Wallet.Hash);   // what spenders such as the lab see of the lode (Core's Wallet): Trade keeps it in step with the purse
            markets = world.AddStore<Market>(Market.Hash);   // what a piece of cargo is worth, for features that price it (contracts)
        }

        public void Tick(Simulation sim)
        {
            var world = sim.World;
            for (int id = 1; id < world.NextId; id++)
            {
                if (world.Ships.Has(id) && !purses.Has(id)) purses.Set(id, new Purse { Lode = startLode });
                if (!purses.Has(id)) continue;
                if (!wallets.Has(id)) wallets.Set(id, new Wallet { Lode = purses.Get(id).Lode });
                if (!markets.Has(id)) markets.Set(id, new Market { ValueByTier = tuning.ResourceValue });
                ref var wallet = ref wallets.Get(id);
                // what others paid since the last step; a spender that skipped TryPay must not push the purse below 0 (a negative purse would sell and buy with debt), so it stops at 0
                purses.Get(id).Lode = (int)Math.Min((long)Math.Max(0, purses.Get(id).Lode - wallet.Spent) + wallet.Earned, int.MaxValue);   // and what earners (missions) paid
                if (wallet.Earned > 0) purses.Get(id).Version++;
                wallet.Spent = 0; wallet.Earned = 0;
            }
            foreach (var c in sim.Commands)
            {
                if (c.Type == TradeFeature.Grant && purses.Has(c.Entity) && c.Point.X > 0f)
                {
                    ref var rich = ref purses.Get(c.Entity);
                    rich.Lode = (int)Math.Min((long)rich.Lode + (long)c.Point.X, GD.Core.Sim.Save.MaxSingle);
                    rich.Version++;
                    continue;
                }
                if (!c.Type.StartsWith("trade.", StringComparison.Ordinal) || !world.Alive(c.Entity) || !purses.Has(c.Entity) || !world.Bodies.Has(c.Entity)) continue;
                ref var purse = ref purses.Get(c.Entity);
                string no;
                if (c.Type == TradeFeature.Sell || c.Type.StartsWith(TradeFeature.Sell + ":", StringComparison.Ordinal))
                {
                    var percent = TradeFeature.SellPercent(sim, c.Entity, out no);
                    if (no == null) no = Sell(sim, c, percent, ref purse);
                }
                else
                {
                    no = Docked(world, c.Entity, out var dock);
                    if (no == null) no = Deal(sim, c, dock, ref purse);
                }
                if (no == null) { purse.Message = null; purse.Version++; }
                else { purse.Message = no; purse.Refused++; }
            }
            for (int id = 1; id < world.NextId; id++)
                if (purses.Has(id)) wallets.Get(id).Lode = purses.Get(id).Lode;
        }

        /// <summary>The save's lode are the purse's (less what a spender took and plus what an earner paid since Trade's last step).</summary>
        public void Save(Simulation sim, int player, SaveData into, long unixNow)
        {
            if (!purses.Has(player)) return;
            var w = wallets.Has(player) ? wallets.Get(player) : default;
            into.Lode = (int)Math.Min((long)Math.Max(0, purses.Get(player).Lode - w.Spent) + w.Earned, GD.Core.Sim.Save.MaxSingle);
        }

        public void Load(Simulation sim, int player, SaveData from, long unixNow)
        {
            purses.Set(player, new Purse { Lode = from.Lode });
            wallets.Set(player, new Wallet { Lode = from.Lode });
        }

        string Deal(Simulation sim, in Command c, in Dock dock, ref Purse purse)
        {
            if (c.Type == TradeFeature.Cell) return BuyCell(sim, c, ref purse);
            var no = Speech.WhyNot(sim.World, c.Entity, dock);   // fuel cells are sold to everybody, the rest needs a common language
            if (no != null) return no;
            if (c.Type.StartsWith(TradeFeature.Resell + ":", StringComparison.Ordinal)) return Resell(sim, c, ref purse);
            if (c.Type.StartsWith(TradeFeature.Buy + ":", StringComparison.Ordinal)) return Buy(sim, c, dock, ref purse);
            return null;
        }

        /// <summary>One fuel cell for <see cref="TradeTuning.CellPrice"/> lode, when Core's <see cref="Cells"/> store (the lab's) has room for it.</summary>
        string BuyCell(Simulation sim, in Command c, ref Purse purse)
        {
            var cells = sim.World.Find<Cells>();
            if (cells == null || !cells.Has(c.Entity)) return "You have no store for fuel cells.";
            ref var store = ref cells.Get(c.Entity);
            if (!store.HasRoom) return "The cell store is full.";
            if (purse.Lode < tuning.CellPrice) return "Not enough lode.";
            purse.Lode -= tuning.CellPrice;
            store.Count++;
            sim.Emit(new Event(TradeFeature.CellBought, c.Entity, tuning.CellPrice));
            return null;
        }

        static string Docked(World world, int ship, out Dock dock) =>
            Dock.At(world, world.Bodies.Get(ship).Pos, out dock) ? null : TradeFeature.NotDocked;

        string Sell(Simulation sim, in Command c, int percent, ref Purse purse)
        {
            var holds = sim.World.Find<Hold>();
            if (holds == null || !holds.Has(c.Entity)) return "You have nothing to sell.";
            var items = holds.Get(c.Entity).Items;
            var words = c.Type.Split(':');   // trade.sell, trade.sell:iron or trade.sell:iron:10
            var only = words.Length > 1 ? words[1] : null;
            var some = 0;
            if (words.Length > 3 || (words.Length == 3 && (!int.TryParse(words[2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out some) || some < 1))) return "That is not an amount.";
            var sold = false;
            for (int i = 0; i < items.Count; i++)
            {
                var held = items.AmountAt(i);
                if (held <= 0 || (only != null && items.IdAt(i) != only)) continue;
                if (some > held) return "You do not have that many.";
                var n = some > 0 ? some : held;
                var lode = TradeFeature.Pays(tuning, sim.World, c.Entity, Resource.Find(data, items.IdAt(i)).Tier, held, n, percent);
                items.Add(items.IdAt(i), -n);
                purse.Lode += lode;
                sim.Emit(new Event(TradeFeature.Sold, c.Entity, lode, value: n));
                sim.Emit(new Event(TradeFeature.OreSoldOf(items.IdAt(i)), c.Entity, lode, value: n));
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
            if (module.Price == 0) return "Nobody buys this one.";   // it came with a skill
            var spares = sim.World.Spares;
            if (!spares.Has(c.Entity) || spares.Get(c.Entity).Free.Count(module.Id, number) < 1) return "You have none to spare: take it out of the ship first.";
            var owned = Locker.Of(sim.World, c.Entity).Items;
            if (module.IsEngine && Engines(owned) <= 1) return "Keep your last engine: no engine, no flight.";   // speed comes only from engines: a ship with none could never leave the station
            spares.Get(c.Entity).Free.Add(module.Id, number, -1);
            owned.Add(module.Id, number, -1);
            var lode = tuning.ResellPrice(module, Mark.Find(data, number));
            purse.Lode += lode;
            sim.Emit(new Event(TradeFeature.Resold, c.Entity, lode));
            return null;
        }

        /// <summary>How many engine copies (modules that give thrust, any mark) the stock holds.</summary>
        int Engines(ModuleStock stock)
        {
            var n = 0;
            for (int i = 0; i < stock.Entries; i++) if (ModuleKind.Find(data, stock.At(i).Module) is { IsEngine: true }) n += stock.At(i).Count;
            return n;
        }

        string Buy(Simulation sim, in Command c, in Dock dock, ref Purse purse)
        {
            var parts = c.Type.Split(':');
            var shop = TradeFeature.ShopAt(data, dock.Name);
            if (shop == null) return "Nobody here sells anything.";
            var module = parts.Length == 3 ? ModuleKind.Find(data, parts[1]) : null;
            if (module == null || !int.TryParse(parts[2], out var number) || !shop.Sells(module.Id, number)) return "This is not sold here.";
            var terms = ModuleCosts.Terms(data, sim.World, c.Entity, module, number);
            var no = terms.Refusal(purse.Lode);
            if (no != null) return no;
            ModuleCosts.Pay(data, sim.World, c.Entity, module, number);
            if (terms.Parts > 0) sim.World.Find<ModuleParts>().Get(c.Entity).Count -= terms.Parts;
            var price = terms.Price;
            purse.Lode -= price;
            Locker.Of(sim.World, c.Entity).Items.Add(module.Id, number, 1);
            sim.Emit(new Event(TradeFeature.Bought, c.Entity, price));
            return null;
        }
    }
}
