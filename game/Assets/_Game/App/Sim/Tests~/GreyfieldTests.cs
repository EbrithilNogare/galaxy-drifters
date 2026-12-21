using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>Greyfield (data/systems.json, orefield.json, rocks.json, shops.json, starmap.json; task system-greyfield): a Frontier system of old fields where Earth pilots mine, built from data alone. It loads and builds from the real data,
    /// holds Iron and Rose Quartz, a pale sun, Harrow Station, four Mining crews and one lone Wakeful that all stay passive until shot; the Sieve and Greyfield have an arc to each other. Its clue is the card line on the star map.</summary>
    public class GreyfieldTests
    {
        const string Id = "greyfield";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void GreyfieldIsAPaleSunThreeRockyWorldsHarrowWithItsStationAndTheOldFields()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless), Is.EqualTo(("Greyfield", "white dwarf", "frontier", false)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Slag"), ("rocky", "Harrow"), ("rocky", "Cairn"), ("belt", "The Old Fields") }));
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Harrow Station", "station_piers", "Harrow") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("white-hot"));
            Assert.That(s.Backdrop.Where(b => b.Model != null).Select(b => b.Model).Distinct().OrderBy(m => m), Is.EqualTo(new[] { "planet_moon", "planet_rocky" }), "only grey worlds, no giant");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(s.Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsIronAndQuartzAndItsShopSellsMarkOneAndTwoLikeEarths()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "iron", "quartz" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "iron", "quartz" }));
            var here = TradeFeature.ShopsAt(data, "Harrow Station");
            var earth = TradeFeature.ShopsAt(data, "Earth Station");
            Assert.That(here.Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }), "Mark 1 and 2, no Mark 3");
            Assert.That(here.Select(h => h.Modules), Is.EqualTo(earth.Take(2).Select(h => h.Modules)), "Earth's lists at those marks");
        }

        [Test]
        public void ItsCastIsFourMiningCrewsTwoPilotsThreeShipsOfTrafficAndOneLoneWakeful()
        {
            var s = StarSystem.Find(Repo(), Id);
            Assert.That(s.Cast.Where(c => c.Kind == CastKind.Crew).Select(c => c.Class), Is.EqualTo(new[] { "midt", "midt", "midt", "midt" }));
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Pilot), Is.EqualTo(2));
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Traffic), Is.InRange(2, 6));
            Assert.That(s.LoneCount, Is.EqualTo(1), "one lone Wakeful, two at most");
        }

        [Test]
        public void AGameInGreyfieldBuildsItsStationRocksAndCastFrontierRulesAndNobodyStartsAFight()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile, place.Locked), Is.EqualTo((system.Middle, "frontier", false, false)), "Frontier: weapons on, nobody attacks on sight");
            var stations = sim.World.Find<Station>();
            Assert.That(Having(sim, stations).Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Harrow Station" }));
            var rocks = sim.World.Find<Rock>();
            var ids = Having(sim, rocks);
            Assert.That(ids, Has.Count.EqualTo(80));
            Assert.That(ids.Select(r => rocks.Get(r).Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "iron", "quartz" }));
            var roster = sim.World.Find<Roster>();
            Assert.That(roster.Get(Having(sim, roster).Single()).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            var npcs = sim.World.Npcs;
            Assert.That(Enumerable.Range(1, sim.World.NextId - 1).Count(id => npcs.Has(id) && !npcs.Get(id).Friendly), Is.EqualTo(5), "four crews and a lone Wakeful, none friendly");
            foreach (var p in Having(sim, sim.World.Find<Pilot>()).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }

        [Test]
        public void ItsWorldStaysQuietForTwoMinutesNobodyFightsAndASaveInItKeepsTheSystem()
        {
            var data = Repo();
            var sim = Run(data, out var player, 120 * Simulation.TickRate);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var npcs = sim.World.Npcs;
            var fighters = sim.World.Find<Fighter>();
            var enemies = Enumerable.Range(1, sim.World.NextId - 1).Where(id => npcs.Has(id) && !npcs.Get(id).Friendly).ToList();
            Assert.That(enemies, Has.Count.EqualTo(5));
            Assert.That(enemies.Count(id => fighters.Has(id) && fighters.Get(id).Angry), Is.EqualTo(0), "Frontier: they fight only when shot");
            var saved = GameSave.Capture(sim, player, null, 0);
            Assert.That(Save.Read(Save.Write(saved, GameSave.Rules(data)), GameSave.Rules(data)).System, Is.EqualTo(Id));
        }

        [Test]
        public void TheSieveAndGreyfieldHaveAnArcToEachOtherThatFaceOppositeWaysAndTheBreakersHasOneToo()
        {
            var data = Repo();
            var toGrey = Travel.Gates(data, "sieve").Single(g => g.Target == Id);
            var toSieve = Travel.Gates(data, Id).Single(g => g.Target == "sieve");
            Assert.That(JumpFeature.Between(toGrey.Degrees, toSieve.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(Travel.Gates(data, "sieve").Select(g => g.Target), Is.EquivalentTo(new[] { "drain", Id }));
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "sieve", "breakers" }), "both neighbours are built");
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
        }

        [Test]
        public void ItsClueIsTheCardLineOnTheStarMapAndPointsAtTheBreakers()
        {
            var node = Repo().Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id);
            Assert.That(node.Only, Does.Contain("Breakers").And.Contain("Wakeful"));
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutGreyfieldInTheData()
        {
            var with = AppSimTests.RepoData();
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Substring(0, files["systems"].LastIndexOf(",\n  {\n    \"id\": \"greyfield\"")) + "\n]\n";
            foreach (var topic in new[] { "orefield", "rocks", "shops" })
                files[topic] = string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("greyfield") && !l.Contains("\"breakers\"") && !l.Contains("\"lastlight\"") && !l.Contains("Harrow"))).Replace(",\n]", "\n]");
            Assert.That(files["systems"], Does.Not.Contain("greyfield"));
            var a = NewGame.Create(1, with, out _, null, 0); a.Step(600);
            var b = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _, null, 0); b.Step(600);
            Assert.That(a.Hash(), Is.Not.Zero);
            Assert.That(a.Hash(), Is.EqualTo(b.Hash()));
        }
    }
}
