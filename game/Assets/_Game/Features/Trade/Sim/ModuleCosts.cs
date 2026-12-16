using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;

namespace GD.Features.Trade.Sim
{
    /// <summary>The ore and salvage a module costs on top of lode, level and parts (data/modules.json <c>needs</c>, by mark; docs/design/02-resources.md → Salvage and ore as module cost). Ore is paid from the cargo
    /// (Core's <see cref="Hold"/>), salvage from Core's <see cref="Salvage"/>; Trade knows neither Mining nor Combat. A resource whose store does not exist counts as none held.</summary>
    public static class ModuleCosts
    {
        /// <summary>The stock a resource is kept in on that ship, or null when its feature is not in the game (or the resource is an alien drop, which no store holds yet).</summary>
        public static Stock StockOf(World world, int ship, Resource resource)
        {
            if (resource.Src == Resource.Asteroid) return world.Find<Hold>() is { } holds && holds.Has(ship) ? holds.Get(ship).Items : null;
            if (resource.Src == Resource.Salvage) return world.Find<Salvage>() is { } salvage && salvage.Has(ship) ? salvage.Get(ship).Items : null;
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
