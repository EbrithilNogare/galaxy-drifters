using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using GD.Features.Trade.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Sieve (data/systems.json, orefield.json, rocks.json, shops.json, sun.json; task system-sieve): the Badlands border system, built from data alone. It loads and builds from the real data, holds Rose Quartz and Titanium,
    /// an orange dwarf, Riddle Station (piers) and enough Wakeful for the Sieve mission (5), and a Wakeful ambush goes Alert and Attacks on sight. No jump arc leads here until its neighbours (the Drain, Greyfield) are laid out.</summary>
    public class SieveTests
    {
        const string Id = "sieve";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheSieveIsABadlandsSystemOfAnOrangeDwarfTwoRockyPlanetsAGasGiantWithRiddleStationAndABelt()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless), Is.EqualTo(("The Sieve", "orange dwarf", "badlands", false)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Chaff"), ("rocky", "Grist"), ("gas", "Riddle"), ("belt", "The Sieve") }));
            Assert.That(s.Stations.Select(t => (t.Name, t.Model, t.Body)), Is.EqualTo(new[] { ("Riddle Station", "station_piers", "Riddle") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("orange-dwarf"));
            var orange = data.Get(SunLook.Topic()).Single(l => l.Id == "orange-dwarf");
            Assert.That(orange.Exposure, Is.InRange(data.Get(SunLook.Topic()).Single(l => l.Id == "red-dwarf").Exposure, data.Get(SunLook.Topic()).Single(l => l.Id == "white-hot").Exposure), "between the red dwarf and the Sun");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(StarSystem.Find(data, Id).Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsQuartzAndTitaniumRichAndItsShopSellsMarkOneAndTwoLikeEarths()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "quartz", "titanium" }));
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "quartz", "titanium" }));
            var here = TradeFeature.ShopsAt(data, "Riddle Station");
            var earth = TradeFeature.ShopsAt(data, "Earth Station");
            Assert.That(here.Select(h => h.Mark), Is.EqualTo(new[] { 1, 2 }), "Mark 1 and 2, no Mark 3");
            Assert.That(here.Select(h => h.Modules), Is.EqualTo(earth.Take(2).Select(h => h.Modules)), "Earth's lists at those marks");
        }

        [Test]
        public void TheWakefulAreEnoughForTheMissionAndNoMiningCrewFliesHere()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var hostile = s.Cast.Count(c => c.Kind == CastKind.Crew) + s.LoneCount;
            Assert.That(hostile, Is.GreaterThanOrEqualTo(5 + 3), "the Sieve mission wants five kills and ships get away");
            Assert.That(s.Cast.Where(c => c.Kind == CastKind.Crew).Select(c => c.Class).Distinct(), Is.EqualTo(new[] { "mili" }), "Wakeful, no Mining crew");
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Pilot), Is.LessThanOrEqualTo(2), "Badlands: one or two pilots");
            Assert.That(s.Encounters.Select(e => e.FoeId), Does.Contain("bigs"), "a hunter lurks alone");
        }

        [Test]
        public void AGameInTheSieveBuildsItsStationRocksCastAndNothingOfSolOrTheNarrows()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile), Is.EqualTo((system.Middle, "badlands", true)));
            var stations = sim.World.Find<Station>();
            Assert.That(Having(sim, stations).Select(d => stations.Get(d).Name), Is.EqualTo(new[] { "Riddle Station" }));
            var rocks = sim.World.Find<Rock>();
            var ids = Having(sim, rocks);
            Assert.That(ids, Has.Count.EqualTo(60));
            Assert.That(ids.Select(r => rocks.Get(r).Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "quartz", "titanium" }));
            var roster = sim.World.Find<Roster>();
            var rosterId = Having(sim, roster).Single();
            Assert.That(roster.Get(rosterId).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            var npcs = sim.World.Npcs;
            var wakeful = Enumerable.Range(1, sim.World.NextId - 1).Count(id => npcs.Has(id) && !npcs.Get(id).Friendly);
            Assert.That(wakeful, Is.EqualTo(system.Cast.Count(c => c.Kind == CastKind.Crew) + system.LoneCount));
            foreach (var p in Having(sim, sim.World.Find<Pilot>()).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }

        [Test]
        public void ADenWakefulSeesYouGoesAlertThenAttacksWithoutAShot()
        {
            var data = Repo();
            var t = CombatTuning.Of(data);
            var sim = Run(data, out var player, 60);
            var npcs = sim.World.Npcs;
            var den = Enumerable.Range(1, sim.World.NextId - 1).First(id => npcs.Has(id) && !npcs.Get(id).Friendly && sim.World.Bodies.Has(id));
            var fighters = sim.World.Find<Fighter>();
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(den).Pos + new Vec2(t.SensorRange / Ships.PixelsPerCell - 3f, 0f));
            sim.Step(1);
            Assert.That(fighters.Get(den).Alert, Is.EqualTo(1), "Alert: it sees the player");
            sim.Step((int)(t.AlertSeconds * Simulation.TickRate + 0.5f));
            Assert.That((fighters.Get(den).Angry, fighters.Get(den).Target), Is.EqualTo((true, player)), "Attack");
        }
    }
}
