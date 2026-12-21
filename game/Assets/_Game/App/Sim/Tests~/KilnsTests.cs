using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Kilns' two stations (task #323; docs/design/03-universe-zones.md → The Kilns): Flint Station (Krett look) and Loom Station (Wenna look) side by side in data/systems.json, a shop at each, the first one the system's home.</summary>
    public class KilnsTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static StarSystem Kilns => StarSystem.Find(Data, "kilns");

        static Simulation Game(Vec2? at, string home, out int player)
        {
            var at2 = at ?? Kilns.Start;
            var sim = NewGame.Create(1, Data, out player, new SaveData { System = "kilns", Home = home, X = at2.X, Y = at2.Y }, 0);
            sim.Step(3);
            return sim;
        }

        [Test]
        public void TheKilnsListsTwoStationsOfTheKrettAndTheWennaSideBySideNearTheArrival()
        {
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = Kilns;
            Assert.That(s.Stationless, Is.False);
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Flint Station", "astation_krett", "Cinder"), ("Loom Station", "astation_wenna", "Flue") }));
            Assert.That((s.Stations[0].At - s.Stations[1].At).Length, Is.InRange(140f, 170f), "side by side");
            foreach (var t in s.Stations)
                Assert.That((t.At - s.Start).Length - t.Cells / 2f, Is.InRange(0f, 40f), t.Name + ": a few seconds of flight from the arrival");
            Assert.That(Kilns.Cast, Is.Empty, "no aliens yet");
        }

        [Test]
        public void EachStationHasAShopOfMarkOneAndTwoLikeEarths()
        {
            var earth = TradeFeature.ShopsAt(Data, "Earth Station");
            foreach (var name in new[] { "Flint Station", "Loom Station" })
            {
                var here = TradeFeature.ShopsAt(Data, name);
                Assert.That(here.Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }), name);
                Assert.That(here.Select(h => h.Modules), Is.EqualTo(earth.Take(2).Select(h => h.Modules)), name);
            }
        }

        [Test]
        public void AGameInTheKilnsBuildsBothStationsWithADockEach()
        {
            var sim = Game(null, "", out _);
            var stations = sim.World.Find<Station>();
            var ids = Enumerable.Range(1, sim.World.NextId - 1).Where(stations.Has).ToList();
            Assert.That(ids.Select(i => stations.Get(i).Name), Is.EqualTo(new[] { "Flint Station", "Loom Station" }));
            Assert.That(ids.Select(i => sim.World.Docks.Has(i) ? sim.World.Docks.Get(i).Name : ""), Is.EqualTo(new[] { "Flint Station", "Loom Station" }));
            Assert.That(Dock.At(sim.World, Kilns.Start, out _), Is.False, "the arrival is beside the stations, not docked");
            var rocks = sim.World.Find<Rock>();
            foreach (var r in Enumerable.Range(1, sim.World.NextId - 1).Where(rocks.Has))
                foreach (var i in ids) Assert.That((sim.World.Bodies.Get(r).Pos - sim.World.Bodies.Get(i).Pos).Length, Is.GreaterThan(stations.Get(i).Cells / 2f), "no rock under a station");
        }

        [TestCase(0)]
        [TestCase(1)]
        public void DockingAtEitherStationMakesTheKilnsTheHomeAndTheStationTradesCellsAndOre(int which)
        {
            var station = Kilns.Stations[which];
            var sim = Game(station.At, "", out var player);
            Assert.That(Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out var dock) ? dock.Name : "", Is.EqualTo(station.Name));
            Assert.That(GameSave.Capture(sim, player, null, 0).Home, Is.EqualTo("kilns"));
            sim.World.Find<Purse>().Get(player).Lode = 200;
            sim.World.Find<Cells>().Get(player).Count = 0;
            sim.World.Find<Hold>().Get(player).Items.Add("aurelite", 10);
            sim.Send(new Command(TradeFeature.Cell, player));
            sim.Step(2);
            Assert.That(sim.World.Find<Cells>().Get(player).Count, Is.EqualTo(1), "a fuel cell is sold here");
            sim.Send(new Command(TradeFeature.Sell, player));
            sim.Step(2);
            Assert.That(sim.World.Find<Purse>().Get(player).Lode, Is.GreaterThan(150), "50 for the cell, then the ore sold");
            Assert.That(sim.World.Find<Hold>().Get(player).Items.Of("aurelite"), Is.EqualTo(0));
        }

        [Test]
        public void ALossInTheKilnsWakesAtItsFirstStationAndNoTripIsNeeded()
        {
            var sim = Game(new Vec2(-500f, 0f), "kilns", out var player);
            sim.Emit(new Event(ShipEvents.Lost, player, point: sim.World.Bodies.Get(player).Pos));
            foreach (var s in sim.Systems) if (s is Pilots p) p.Tick(sim);
            Assert.That(SolFeature.FarWake(sim), Is.Null);
            Assert.That((sim.World.Bodies.Get(player).Pos - Kilns.Stations[0].At).Length, Is.LessThan(1f));
            Assert.That(Dock.At(sim.World, sim.World.Bodies.Get(player).Pos, out var dock) ? dock.Name : "", Is.EqualTo("Flint Station"));
        }

        [Test]
        public void ALossInTheDrainWithTheKilnsAsHomeWakesAtFlintStation()
        {
            var save = new SaveData { System = "drain", Home = "kilns" };
            var sim = NewGame.Create(1, Data, out var player, save, 0);
            sim.Step(3);
            sim.Emit(new Event(ShipEvents.Lost, player, point: sim.World.Bodies.Get(player).Pos));
            foreach (var s in sim.Systems) if (s is Pilots p) p.Tick(sim);
            Assert.That(SolFeature.FarWake(sim), Is.EqualTo("kilns"));
            var next = Travel.Respawn(Data, sim, player, null, 0);
            Assert.That((next.System, next.Home), Is.EqualTo(("kilns", "kilns")));
            Assert.That((new Vec2(next.X, next.Y) - Kilns.Stations[0].At).Length, Is.LessThan(1f));
        }
    }
}
