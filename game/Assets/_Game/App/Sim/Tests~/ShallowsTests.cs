using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Shallows (data/systems.json, orefield.json, rocks.json, shops.json, starmap.json; task system-shallows): Sol's second neighbour, a Haven of old quiet mines, built from data alone. It loads and builds from the real data,
    /// holds Iron and Cobalt, an orange dwarf, Adit Station and only peaceful pilots; Sol and the Shallows have an arc to each other. Its clue is the card line on the star map.</summary>
    public class ShallowsTests
    {
        const string Id = "shallows";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheShallowsIsAHavenOfAnOrangeDwarfTwoRockyPlanetsARingedGiantAditWithItsStationAndTheWorkings()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless), Is.EqualTo(("The Shallows", "orange dwarf", "haven", false)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Seam"), ("rocky", "Spoil"), ("gas", "Adit"), ("belt", "The Workings") }));
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Adit Station", "station_disc", "Adit") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("orange-dwarf"));
            Assert.That(s.Backdrop.Single(b => b.Body == "Adit").Model, Is.EqualTo("ringed_gas"));
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(s.Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsIronAndCobaltAndItsShopSellsMarkOneAndTwoLikeEarths()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "iron", "cobalt" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "iron" }));
            var here = TradeFeature.ShopsAt(data, "Adit Station");
            var earth = TradeFeature.ShopsAt(data, "Earth Station");
            Assert.That(here.Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }), "Mark 1 and 2, no Mark 3");
            Assert.That(here.Select(h => h.Modules), Is.EqualTo(earth.Take(2).Select(h => h.Modules)), "Earth's lists at those marks");
        }

        [Test]
        public void ItHoldsNoWakefulAndNoMiningCrewOnlyPeacefulPilotsAndTraffic()
        {
            var s = StarSystem.Find(Repo(), Id);
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Crew), Is.EqualTo(0));
            Assert.That(s.LoneCount, Is.EqualTo(0), "no lone enemy");
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Pilot), Is.InRange(2, 4));
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Traffic), Is.InRange(2, 6));
        }

        [Test]
        public void AGameInTheShallowsBuildsItsStationRocksAndCastWithTheWeaponsLockedAndNothingOfSolOrTheNarrows()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile, place.Locked), Is.EqualTo((system.Middle, "haven", false, true)), "Haven: weapons locked, nobody hostile");
            var stations = sim.World.Find<Station>();
            Assert.That(Having(sim, stations).Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Adit Station" }));
            var rocks = sim.World.Find<Rock>();
            var ids = Having(sim, rocks);
            Assert.That(ids, Has.Count.EqualTo(70));
            Assert.That(ids.Select(r => rocks.Get(r).Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "iron" }));
            var roster = sim.World.Find<Roster>();
            Assert.That(roster.Get(Having(sim, roster).Single()).Ship, Has.Length.EqualTo(system.Cast.Length));
            var npcs = sim.World.Npcs;
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(id => npcs.Has(id) && !npcs.Get(id).Friendly), Is.EqualTo(0), "no enemy flies here");
            foreach (var p in Having(sim, sim.World.Find<Pilot>()).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }

        [Test]
        public void ItsWorldStaysQuietForTwoMinutesAndASaveInItKeepsTheSystem()
        {
            var data = Repo();
            var sim = Run(data, out var player, 120 * Simulation.TickRate);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var npcs = sim.World.Npcs;
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(id => npcs.Has(id) && !npcs.Get(id).Friendly), Is.EqualTo(0));
            var saved = GameSave.Capture(sim, player, null, 0);
            Assert.That(Save.Read(Save.Write(saved, GameSave.Rules(data)), GameSave.Rules(data)).System, Is.EqualTo(Id));
        }

        [Test]
        public void SolAndTheShallowsHaveAnArcToEachOtherThatFaceOppositeWays()
        {
            var data = Repo();
            var toShallows = Travel.Gates(data, "sol").Single(g => g.Target == Id);
            var toSol = Travel.Gates(data, Id).Single(g => g.Target == "sol");
            Assert.That(JumpFeature.Between(toShallows.Degrees, toSol.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(toShallows.Degrees, Is.EqualTo(164.0).Within(1.0), "to Sol's left on the map");
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EqualTo(new[] { "sol" }), "the end of the arm: Sol is its one neighbour");
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
            Assert.That(Travel.Uncharted(data, "sol"), Is.Empty, "both of Sol's neighbours are built");
        }

        [Test]
        public void ItsClueIsTheCardLineOnTheStarMapAndPointsAtTheFence()
        {
            var node = Repo().Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id);
            Assert.That(node.Only, Does.Contain("Sunlighter").And.Contain("Fence"));
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutTheShallowsInTheData()
        {
            var with = AppSimTests.RepoData();
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Substring(0, files["systems"].LastIndexOf(",\n  {\n    \"id\": \"shallows\"")) + "\n]\n";
            foreach (var topic in new[] { "orefield", "rocks", "shops" })
                files[topic] = string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("shallows") && !l.Contains("Adit"))).Replace(",\n]", "\n]");
            files["starmap"] = string.Join("\n", files["starmap"].Split('\n').Where(l => !l.Contains("\"shallows\"")));
            Assert.That(files["systems"], Does.Not.Contain("shallows"));
            var a = NewGame.Create(1, with, out _, null, 0); a.Step(600);
            var b = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _, null, 0); b.Step(600);
            Assert.That(a.Hash(), Is.Not.Zero);
            Assert.That(a.Hash(), Is.EqualTo(b.Hash()));
        }
    }
}
