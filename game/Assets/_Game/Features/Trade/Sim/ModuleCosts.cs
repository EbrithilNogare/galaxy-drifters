using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>The ore and salvage a module costs on top of lode, level and parts (data/modules.json <c>needs</c>, by mark; docs/design/02-resources.md → Salvage and ore as module cost). Ore is paid from the cargo
    /// (Core's <see cref="Hold"/>), salvage from Core's <see cref="Salvage"/>; Trade knows neither Mining nor Combat. A resource whose store does not exist counts as none held.</summary>
    public static class ModuleCosts
    {
        /// <summary>The stock a resource is kept in on that ship, or null when its feature is not in the game.</summary>
        public static Stock StockOf(World world, int ship, Resource resource)
        {
            if (resource.Src == Resource.Asteroid) return world.Find<Hold>() is { } holds && holds.Has(ship) ? holds.Get(ship).Items : null;
            if (resource.Src == Resource.Salvage || resource.Src == Resource.Drop) return world.Find<Salvage>() is { } salvage && salvage.Has(ship) ? salvage.Get(ship).Items : null;
            return null;
        }

        /// <summary>What of the module's costs the ship does not hold yet: the resource, how many it needs and how many it has; empty when it can pay.</summary>
        public static List<(Resource resource, int need, int have)> Missing(DataSet data, World world, int ship, ModuleKind module, int mark)
        {
            var missing = new List<(Resource, int, int)>();
            foreach (var (id, amount) in module.Needs(mark))
            {
                var resource = Resource.Find(data, id);
                var stock = StockOf(world, ship, resource);
                var have = stock == null ? 0 : stock.Of(id);
                if (have < amount) missing.Add((resource, amount, have));
            }
            return missing;
        }

        /// <summary>What buying a module at a mark asks of a ship, in the order the Sim refuses it: the pilot's level, the technology, the module parts, the ore and salvage, then the lode. The Sim's buy and the Trade screen's rows both read this, so a rule is changed here only.</summary>
        public readonly struct BuyTerms
        {
            public readonly int Price, Level, Parts, PartsHave;
            public readonly bool Reached, Enough, Known;
            /// <summary>What a shop says of a module whose technology the pilot does not have.</summary>
            public const string NoTech = "Needs a technology from a mission";
            public readonly List<(Resource resource, int need, int have)> Missing;

            public BuyTerms(int price, Mark mark, int level, int partsHave, List<(Resource resource, int need, int have)> missing, bool known = true)
            {
                Known = known;
                Price = price; Level = mark.Level; Parts = mark.Parts; PartsHave = partsHave; Missing = missing;
                Reached = level >= mark.Level;
                Enough = mark.Parts == 0 || partsHave >= mark.Parts;
            }

            /// <summary>Why the ship cannot buy with that much lode (the words the Sim answers with), or null when it can.</summary>
            public string Refusal(int lode)
            {
                if (!Reached) return "Needs level " + Level + ".";
                if (!Known) return NoTech + ".";
                if (!Enough) return "Not enough module parts.";
                var words = Words(Missing);
                if (words != null) return words + ".";
                return lode < Price ? "Not enough lode." : null;
            }
        }

        /// <summary>The terms of buying <paramref name="module"/> at that mark for that ship (Core's <see cref="Rank"/>, <see cref="ModuleParts"/>, <see cref="Hold"/> and <see cref="Salvage"/>; a missing store counts as none held, the level as 1).</summary>
        public static BuyTerms Terms(DataSet data, World world, int ship, ModuleKind module, int number)
        {
            var mark = Mark.Find(data, number);
            var parts = world.Find<ModuleParts>();
            return new BuyTerms(Perks.Whole(world, ship, Perk.Buy, TradeTuning.BuyPrice(module, mark)), mark, Rank.LevelOf(world, ship), parts != null && parts.Has(ship) ? parts.Get(ship).Count : -1, Missing(data, world, ship, module, number), Techs.Has(world, ship, module.Tech));
        }

        /// <summary>"Missing 120 Cryonite, 10 Scrap" for what <see cref="Missing"/> found, or null when nothing is.</summary>
        public static string Words(List<(Resource resource, int need, int have)> missing)
        {
            if (missing.Count == 0) return null;
            var text = "Missing ";
            for (var i = 0; i < missing.Count; i++) text += (i > 0 ? ", " : "") + (missing[i].need - missing[i].have) + " " + missing[i].resource.Name;
            return text;
        }

        /// <summary>Takes the costs from the stocks (call only when <see cref="Missing"/> is empty).</summary>
        public static void Pay(DataSet data, World world, int ship, ModuleKind module, int mark)
        {
            foreach (var (id, amount) in module.Needs(mark)) StockOf(world, ship, Resource.Find(data, id)).Add(id, -amount);
        }
    }
}
