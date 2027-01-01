using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Combat.Sim;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Breakers (data/systems.json, orefield.json, rocks.json, starmap.json; task system-breakers): the Wakeful's own Badlands system, built from data alone. It loads and builds from the real data, has no station, no pilot and no traffic,
    /// holds Cobalt and Copper, a dim red sun and a broken ring round a dead grey world, and more and tougher Wakeful than the Sieve (the same classes) that attack on sight; Greyfield and the Breakers have an arc to each other. Its clue is the card line on the star map.</summary>
    public class BreakersTests
    {
        const string Id = "breakers";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 0, Y = 0 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheBreakersIsAStationlessBadlandsSystemOfADimRedSunTwoDeadWorldsABrokenRingAndABelt()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless, s.Stations.Length), Is.EqualTo(("The Breakers", "red dwarf", "badlands", true, 0)));
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Husk"), ("rocky", "Cleave"), ("belt", "The Breakers") }));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("red-dwarf"));
            Assert.That(s.Backdrop.Where(b => b.Model != null).Select(b => b.Model).Distinct().OrderBy(m => m), Is.EqualTo(new[] { "planet_moon", "planet_rocky" }), "a dead grey world and the pieces of its ring, no giant");
            Assert.That(s.Backdrop.Count(b => b.Model == "planet_moon"), Is.InRange(14, 18), "the ring is broken into many pieces on an arc");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(s.Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsCobaltAndCopperAndNoShopSellsAnything()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "cobalt", "copper" }));
            Assert.That((field.RichMin, field.RichMax), Is.EqualTo((1.25f, 1.75f)), "richness 1.5 on the map");
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "copper" }));
        }

        [Test]
        public void ItsWakefulAreMoreAndToughestThanTheSievesOfTheSameClassesAndNoOneFliesHereButThem()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var sieve = StarSystem.Find(data, "sieve");
            var wakeful = s.Cast.Count(c => c.Kind == CastKind.Crew) + s.LoneCount;
            Assert.That(wakeful, Is.GreaterThan(sieve.Cast.Count(c => c.Kind == CastKind.Crew) + sieve.LoneCount), "more than the Sieve");
            Assert.That(s.AllCast().Count(c => c.FoeId == "bigs"), Is.GreaterThan(sieve.AllCast().Count(c => c.FoeId == "bigs")), "more hunters than the Sieve");
            var foes = s.AllCast().Select(c => c.FoeId).Distinct().OrderBy(f => f).ToList();
            Assert.That(foes, Is.EqualTo(new[] { "bigs", "kiter", "mili" }), "the Sieve's kinds, no leader, no new foe");
            Assert.That(s.Cast.All(c => c.Kind == CastKind.Crew), Is.True, "no pilot, no traffic: only Wakeful");
            Assert.That(s.Cast.Select(c => c.Class).Distinct().OrderBy(c => c), Is.EqualTo(new[] { "bigs", "mili" }), "Wakeful, no Mining crew");
        }

        [Test]
        public void AGameInTheBreakersBuildsRocksAndWakefulBadlandsRulesNoStationAndNobodyOutsideTheCircle()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 80);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile, place.Locked), Is.EqualTo((system.Middle, "badlands", true, false)), "Badlands: weapons on, they attack on sight");
            Assert.That(Having(sim, sim.World.Find<Station>()), Is.Empty, "no station, no safe zone");
            var rocks = sim.World.Find<Rock>();
            var ids = Having(sim, rocks);
            Assert.That(ids, Has.Count.EqualTo(60));
            Assert.That(ids.Select(r => rocks.Get(r).Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "copper" }));
            var roster = sim.World.Find<Roster>();
            Assert.That(roster.Get(Having(sim, roster).Single()).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            var npcs = sim.World.Npcs;
            var all = Enumerable.Range(1, sim.World.NextId - 1).Where(id => npcs.Has(id)).ToList();
            Assert.That(all.Count(id => npcs.Get(id).Friendly), Is.EqualTo(0), "nobody friendly");
            var present = all.Count(id => !npcs.Get(id).Friendly);
            Assert.That(present, Is.EqualTo(roster.Get(Having(sim, roster).Single()).Ship.Count(s => s != 0)), "every Wakeful of the roster is out");
            Assert.That(present, Is.InRange(system.Cast.Length, system.Cast.Length + system.LoneCount), "the den crews are all there; a lone one inside the start's sight waits for the respawn roll");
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
            for (int i = 0; i < Simulation.Ticks(t.AlertSeconds); i++)   // it flies its rounds meanwhile: the player stays as far from it
            {
                sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(den).Pos + new Vec2(t.SensorRange / Ships.PixelsPerCell - 3f, 0f));
                sim.Step();
            }
            Assert.That((fighters.Get(den).Angry, fighters.Get(den).Target), Is.EqualTo((true, player)), "Attack");
        }

        [Test]
        public void GreyfieldAndTheBreakersHaveAnArcToEachOtherThatFaceOppositeWaysAndNeitherHasAnUnchartedWay()
        {
            var data = Repo();
            var toBreakers = Travel.Gates(data, "greyfield").Single(g => g.Target == Id);
            var toGrey = Travel.Gates(data, Id).Single(g => g.Target == "greyfield");
            Assert.That(JumpFeature.Between(toBreakers.Degrees, toGrey.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "greyfield", "lastlight" }), "both neighbours are built");
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
            Assert.That(Travel.Gates(data, "greyfield").Select(g => g.Target), Is.EquivalentTo(new[] { "sieve", Id }));
            Assert.That(Travel.Uncharted(data, "greyfield"), Is.Empty);
        }

        [Test]
        public void NoDenSitsWithinSightOfWhereAJumpFromGreyfieldArrives()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var arc = Travel.Gates(data, "greyfield").Single(g => g.Target == Id).Degrees;
            var arrival = JumpFeature.Arrival(JumpTuning.Of(data), s.Middle, Chart.Radius(data, s), arc);
            var sight = CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell;
            foreach (var h in s.Homes)
                Assert.That((h.At - arrival).Length, Is.GreaterThan(sight + h.Radius + 40f), $"{h.Id} is clear of the arrival");
        }

        [Test]
        public void ItsClueIsTheCardLineOnTheStarMapAndPointsAtLastLight()
        {
            var node = Repo().Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id);
            Assert.That(node.Only, Does.Contain("Last Light").And.Contain("Wakeful").And.Contain("no station"));
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutTheBreakersInTheData()
        {
            var with = AppSimTests.RepoData();
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Substring(0, files["systems"].LastIndexOf(",\n  {\n    \"id\": \"breakers\"")) + "\n]\n";
            foreach (var topic in new[] { "orefield", "rocks" })
                files[topic] = string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("\"breakers\"") && !l.Contains("\"lastlight\""))).Replace(",\n]", "\n]");
            Assert.That(files["systems"], Does.Not.Contain("breakers"));
            var a = NewGame.Create(1, with, out _, null, 0); a.Step(600);
            var b = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _, null, 0); b.Step(600);
            Assert.That(a.Hash(), Is.Not.Zero);
            Assert.That(a.Hash(), Is.EqualTo(b.Hash()));
        }
    }
}
