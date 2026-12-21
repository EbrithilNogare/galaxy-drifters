using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>The trade feature (task slice-trade; docs/design/02-resources.md → Economy, 07-ui-controls.md → GUI): over a station's dock the player sells the cargo for lode and buys the modules the station's
    /// shop lists (data/shops.json, by the dock's name). Modules bought go into Core's <see cref="Locker"/>; the fitting feature puts them in the ship. Commands (entity = the ship): <see cref="Sell"/> and <see cref="Buy"/>.
    /// Its lines in App/Sim/FeatureList.cs are <see cref="Topics"/> and <see cref="Systems"/>; its View is TradeView.</summary>
    public static class TradeFeature
    {
        /// <summary>Sell the whole cargo (type <c>trade.sell</c>) or one resource (<c>trade.sell:iron</c>, use <see cref="SellOf"/>). Only over a dock.</summary>
        public const string Sell = "trade.sell";
        /// <summary>Debug tool, anywhere: adds <c>point.x</c> lode to the purse. Entity = the ship.</summary>
        public const string Grant = "debug.lode";
        /// <summary>Buy one module: type <c>trade.buy:&lt;module id&gt;:&lt;mark&gt;</c> (use <see cref="BuyOf"/>). Only over a dock whose shop lists it.</summary>
        public const string Buy = "trade.buy";
        /// <summary>Sell a module that is owned but not fitted back, for <see cref="TradeTuning.SellShare"/> of its price: type <c>trade.resell:&lt;module id&gt;:&lt;mark&gt;</c> (use <see cref="ResellOf"/>). Only over a dock.</summary>
        public const string Resell = "trade.resell";
        /// <summary>Buy one fuel cell for <see cref="TradeTuning.CellPrice"/> lode: type <c>trade.cell</c>. Only over a dock, and only when Core's <see cref="Cells"/> store exists (the lab makes it) and has room.</summary>
        public const string Cell = "trade.cell";
        /// <summary>A fuel cell was bought: entity = the ship, other = the lode it cost.</summary>
        public const string CellBought = "cell.bought";
        /// <summary>A resource was sold: entity = the ship, other = the lode it paid, value = the pieces. One event per resource.</summary>
        public const string Sold = "cargo.sold";
        /// <summary>A module was bought: entity = the ship, other = the lode it cost.</summary>
        public const string Bought = "module.bought";
        /// <summary>A module was sold back: entity = the ship, other = the lode it paid.</summary>
        public const string Resold = "module.resold";

        public static string SellOf(string resource) => Sell + ":" + resource;
        public static string ResellOf(string module, int mark) => Resell + ":" + module + ":" + mark.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public static string BuyOf(string module, int mark) => Buy + ":" + module + ":" + mark.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static Topic[] Topics() => new Topic[] { TradeTuning.Topic(), Shop.Topic() };

        public static ISystem[] Systems(DataSet data) => new ISystem[] { new TradeSystem(data) };

        /// <summary>Every shop of a station (one for each mark it sells), in file order; empty when it sells nothing.</summary>
        public static List<Shop> ShopsAt(DataSet data, string station)
        {
            var list = new List<Shop>();
            foreach (var s in data.Get(Shop.Topic())) if (s.Station == station) list.Add(s);
            return list;
        }

        /// <summary>The shop of the station that lists this module at this mark, or null.</summary>
        public static Shop ShopFor(DataSet data, string station, string module, int mark)
        {
            foreach (var s in ShopsAt(data, station)) if (s.Mark == mark && System.Array.IndexOf(s.Modules, module) >= 0) return s;
            return null;
        }
    }

    /// <summary>The player's lode, on the ship that flies. <see cref="Message"/> says why the last deal was refused (<see cref="Refused"/> counts them), <see cref="Version"/> grows with every deal (the View redraws by it).</summary>
    public struct Purse
    {
        public int Lode;
        public string Message;
        public int Refused, Version;

        internal static ulong Hash(ulong h, in Purse p) => SimHash.Mix(SimHash.Text(SimHash.Mix(h, (ulong)(uint)p.Lode), p.Message), ((ulong)(uint)p.Refused << 32) | (uint)p.Version);

        internal static void State(in Purse p, Json e) => e.Add("lode", Json.Of(p.Lode)).Add("tradeRefused", Json.Of(p.Refused));
    }

    /// <summary>What a shop pays for the cargo, data/trade.json (one entry, "default"; design/gdd-data.js → shipRules): <see cref="ResourceValue"/> is the lode per piece by resource tier (index 0 is never used),
    /// <see cref="SellShare"/> the share of its price a module sells back for.</summary>
    public sealed class TradeTuning : IEntry
    {
        public const string Default = "default";

        public string Id { get; }
        public float[] ResourceValue { get; }
        public float SellShare { get; }
        /// <summary>The lode one fuel cell costs at any dock.</summary>
        public int CellPrice { get; }

        public TradeTuning(Fields f)
        {
            Id = f.String("id"); ResourceValue = f.Floats("resourceValue"); SellShare = f.Float("sellShare"); CellPrice = f.Int("cellPrice");
            if (CellPrice < 1 || CellPrice > 100000) throw f.Bad("cellPrice", $"is {CellPrice}, must be 1 to 100000");
            if (ResourceValue.Length != 6) throw f.Bad("resourceValue", $"has {ResourceValue.Length} numbers, must be 6 (one for each tier 0 to 5)");
            foreach (var v in ResourceValue) if (!(v >= 0 && v <= 100000)) throw f.Bad("resourceValue", $"has {v}, must be 0 to 100000");
            if (!(SellShare >= 0 && SellShare <= 1)) throw f.Bad("sellShare", $"is {SellShare}, must be 0 to 1");
        }

        /// <summary>The lode that <paramref name="n"/> pieces of a resource of that tier sell for (cut off to whole lode): the sale and the offer the screen shows.</summary>
        public int Worth(int tier, int n) => (int)(n * ResourceValue[tier]);

        /// <summary>The lode a module costs at a mark: the module's price times the mark's.</summary>
        public static int BuyPrice(ModuleKind module, Mark mark) => module.Price * mark.Price;

        /// <summary>The lode a spare module sells back for: <see cref="SellShare"/> of what it costs.</summary>
        public int ResellPrice(ModuleKind module, Mark mark) => (int)(BuyPrice(module, mark) * SellShare);

        public static Topic<TradeTuning> Topic() => new Topic<TradeTuning>("trade", f => new TradeTuning(f));

        public static TradeTuning Of(DataSet data)
        {
            foreach (var e in data.Get(Topic())) if (e.Id == Default) return e;
            throw new DataException(new[] { "trade.json: no entry \"default\"" });
        }
    }

    /// <summary>What a station sells, one entry of data/shops.json: its <see cref="Station"/> (the name of the dock) and the modules it lists, all at one mark (a station that sells two marks has two entries).</summary>
    public sealed class Shop : IEntry, ILinks
    {
        public string Id { get; }
        public string Station { get; }
        public int Mark { get; }
        public string[] Modules { get; }

        public Shop(Fields f)
        {
            Id = f.String("id"); Station = f.String("station"); Mark = f.Int("mark"); Modules = f.Strings("modules");
            if (Modules.Length == 0) throw f.Bad("modules", $"is empty");
            if (Mark < 1 || Mark > 9) throw f.Bad("mark", $"is {Mark}, must be a mark number from 1 to 9");
        }

        public IEnumerable<(string Topic, string Id)> Links()
        {
            yield return ("marks", Mark.ToString(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var m in Modules) yield return ("modules", m);
        }

        public static Topic<Shop> Topic() => new Topic<Shop>("shops", f => new Shop(f));
    }
}
