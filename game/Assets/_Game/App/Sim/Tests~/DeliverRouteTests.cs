using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using GD.Features.Missions.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The routes of the Deliver contracts (data/contracts.json "deliver" → "routes") are real: each is a built star system with the station and the name it says, and its jumps are the jumps on the galaxy map from the exchange's
    /// system. Missions knows no map, so the two features meet here (like MissionFuelTests).</summary>
    public class DeliverRouteTests
    {
        /// <param name="holes">The black holes between galaxies: one more jump each.</param>
        static int Jumps(MapPlan plan, string from, string to, IReadOnlyList<(int From, int To)> holes = null)
        {
            var seen = new Dictionary<int, int> { [plan.SystemIndex(from)] = 0 };
            var queue = new Queue<int>(seen.Keys);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                foreach (var n in plan.Neighbours(at)) if (n >= 0 && seen.TryAdd(n, seen[at] + 1)) queue.Enqueue(n);
                if (holes != null) foreach (var h in holes) if (h.From == at && seen.TryAdd(h.To, seen[at] + 1)) queue.Enqueue(h.To);
            }
            return seen[plan.SystemIndex(to)];
        }

        [Test]
        public void EveryRouteIsABuiltSystemWithItsStationAndItsJumpsAreTheMapsFromTheExchange()
        {
            var data = AppSimTests.RepoData();
            var plan = new MapPlan(data);
            var t = ContractTuning.Of(data);
            var home = StartKit.Of(data).SystemId;   // the exchange is in the start system
            var exchange = StarSystem.Find(data, home);
            Assert.That(exchange.Stations.Select(s => s.Name), Does.Contain(t.From), "the exchange's station is in its system");
            Assert.That(t.Deliver.Routes, Is.Not.Empty);
            foreach (var r in t.Deliver.Routes)
            {
                var system = StarSystem.Find(data, r.System);
                Assert.That((system.Name, system.Stationless), Is.EqualTo((r.Name, false)), r.System);
                Assert.That(system.Stations.Select(s => s.Name), Does.Contain(r.Station), r.System);
                Assert.That(r.System, Is.Not.EqualTo(home), "a delivery never stays in one system");
                Assert.That(r.Jumps, Is.EqualTo(Jumps(plan, home, r.System)), r.System + ": jumps on the star map");
            }
        }

        [Test]
        public void TheJumpsToEveryHuntAreTheMaps()
        {
            var data = AppSimTests.RepoData();
            var plan = new MapPlan(data);
            var holes = new List<(int, int)>();
            foreach (var s in GD.Data.Json.Parse(AppSimTests.RepoFiles()["systems"]).Items)
            {
                if (!s.Has("hole")) continue;
                holes.Add((plan.SystemIndex(s["id"].AsString()), plan.SystemIndex(s["hole"]["to"].AsString())));
                if (s["hole"].Has("on")) holes.Add((plan.SystemIndex(s["id"].AsString()), plan.SystemIndex(s["hole"]["on"]["to"].AsString())));
            }
            foreach (var p in ContractTuning.Of(data).Hunt.Prey) Assert.That(p.Jumps, Is.EqualTo(Jumps(plan, StartKit.Of(data).SystemId, p.System, holes)), p.System);
        }

        [Test]
        public void TheExchangeAsksForEverySystemsOwnOres()
        {
            var data = AppSimTests.RepoData();
            var fields = data.Get(GD.Features.Mining.Sim.OreField.Topic()).ToDictionary(f => f.System, f => f.Ores);
            var ores = ContractTuning.Of(data).Ores.ToDictionary(o => o.System, o => o.Resources);
            Assert.That(ores.Keys, Is.EquivalentTo(fields.Keys));
            foreach (var s in ores) Assert.That(s.Value, Is.EquivalentTo(fields[s.Key]), s.Key);
            foreach (var o in ContractTuning.Of(data).Ores) Assert.That((o.Name, o.Zone), Is.EqualTo((StarSystem.Find(data, o.System).Name, StarSystem.Find(data, o.System).Zone)), o.System);
        }

        [Test]
        public void TheRateStaysInTheRangeWhereATransportersHourOnDeliverRunsMatchesTheYearsPlan()
        {
            var t = ContractTuning.Of(AppSimTests.RepoData());
            // tools/balance.js --deliver models the hour (jump charge, a system across at the slowest speed, the slots full): 1.36 pays a Transporter of today about what 1.7 paid the slower ones before 2027-01-01; hauling is a side income (user, 2027-01-01), so the range moved down with their speed
            Assert.That(t.Deliver.Rate, Is.InRange(1.1f, 1.8f));
        }
    }
}
