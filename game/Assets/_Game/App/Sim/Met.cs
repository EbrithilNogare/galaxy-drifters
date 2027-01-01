using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Achievements.Sim;
using GD.Features.Guide.Sim;
using GD.Features.Keys.Sim;
using GD.Features.Map.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;

namespace GD.App.Sim
{
    /// <summary>What the pilot has met, for the cheat sheet (<see cref="IMet"/>), from what the save keeps already: the systems seen and the ores picked up (the sets of the achievements), the modules owned, the charges of the fight keys. What
    /// a shop sells counts as seen once the pilot was in its system, and the shop is open to the pilot. Only the composition root knows all these features, so it stands here beside <see cref="Travel"/>.</summary>
    public sealed class Met : IMet
    {
        readonly DataSet data;
        readonly IReadOnlyList<StarNode> stars;
        readonly string here;
        readonly bool all;

        /// <param name="system">The system the game is in.</param>
        /// <param name="all">A pilot who has been everywhere (pictures and tests see every page then).</param>
        public Met(DataSet data, string system, bool all = false) { this.data = data; here = system; this.all = all; stars = data.Get(StarNode.Topic()); }

        public bool Knows(Simulation sim, int player, string topic, string id)
        {
            switch (topic)
            {
                case "resources": return Seen(sim, player, "minerals", Mineral(id)) || Hold.Count(sim.World, player, id) > 0 || Systems(sim, player, topic, id).Count > 0;
                case "modules": return MarkOf(sim, player, id) > 0;
                case "zones":   // one that only planned systems have is never met
                case "systemrules": return Systems(sim, player, topic, id).Count > 0;
                case "keys":
                    foreach (var key in FightKey.All(data))
                        if (key.Id == id) return key.Free || KeysFeature.Count(sim.World, player, key) > 0 || Array.Exists(key.Stations, s => Open(sim, player, s));
                    return false;
                case "marks":   // a level no station sells yet is nothing to speak of
                    foreach (var shop in data.Get(Shop.Topic())) foreach (var i in shop.Items) if (i.Mark.ToString(System.Globalization.CultureInfo.InvariantCulture) == id) return true;
                    return false;
                default: return true;
            }
        }

        public int MarkOf(Simulation sim, int player, string module)
        {
            var best = 0;
            if (sim.World.Lockers.Has(player))
            {
                var items = sim.World.Lockers.Get(player).Items;
                for (var i = 0; i < items.Entries; i++) if (items.At(i).Module == module) best = Math.Max(best, items.At(i).Mark);
            }
            if (best > 0) return best;
            foreach (var shop in data.Get(Shop.Topic()))
                if (shop.MarkOf(module) is var mark && mark > 0 && (best == 0 || mark < best) && Open(sim, player, shop.Station)) best = mark;
            return best == 0 && all ? 1 : best;
        }

        public List<(string Id, string Name)> Systems(Simulation sim, int player, string topic, string id)
        {
            var found = new List<(string, string)>();
            foreach (var star in stars)
                if ((topic == "zones" ? star.Zone == id : topic == "systemrules" ? star.Rule == id : topic == "resources" && Holds(star.Id, id)) && Been(sim, player, star.Id)) found.Add((star.Id, star.Name));
            return found;
        }

        bool Holds(string system, string ore)
        {
            foreach (var field in data.Get(GD.Features.Mining.Sim.OreField.Topic())) if (field.System == system && Array.IndexOf(field.Ores, ore) >= 0) return true;
            return false;
        }

        /// <summary>The pilot was in the station's system, and no technology is missing that opens it.</summary>
        bool Open(Simulation sim, int player, string station)
        {
            foreach (var system in data.Get(StarSystem.Topic()))
                foreach (var s in system.Stations)
                    if (s.Name == station) return all || Been(sim, player, system.Id) && Techs.Has(sim.World, player, s.Opens);
            return false;
        }

        bool Been(Simulation sim, int player, string system) => all || system == here || Charted.PlaceOf(data, system, out var counter) is var place && Seen(sim, player, counter, place);

        int Mineral(string ore)
        {
            var place = 0;
            foreach (var r in data.Get(Resource.Topic()))
            {
                if (r.Src != Resource.Asteroid) continue;
                if (r.Id == ore) return place;
                place++;
            }
            return -1;
        }

        static bool Seen(Simulation sim, int player, string counter, int place)
        {
            if (place < 0 || !(sim.World.Find<Achieved>() is { } store) || !store.Has(player)) return false;
            var mine = store.Get(player);
            var at = Array.IndexOf(mine.Ids, counter);
            return at >= 0 && (mine.Sets[at] & (1 << place)) != 0;
        }
    }
}
