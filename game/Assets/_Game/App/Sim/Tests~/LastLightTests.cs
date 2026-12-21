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
    /// <summary>Last Light (data/systems.json, orefield.json, rocks.json, starmap.json; task system-lastlight): the Wakeful sleep here, in their ships. No new rule: a sleeper is a Wakeful of a den with a tiny home (16 cells), so it hardly moves, and the dens lie far
    /// apart in a ring round an empty middle, clear of where a jump arrives, so nothing sees you until you fly up to a berth (Badlands: then it attacks like any Wakeful). The Breakers and Last Light have an arc to each other. Its clue is the card line on the star map.</summary>
    public class LastLightTests
    {
        const string Id = "lastlight";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, Vec2 at, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = at.X, Y = at.Y }, 0);
            sim.Step(ticks);
            return sim;
        }

        static Vec2 Arrival(DataSet data)
        {
            var s = StarSystem.Find(data, Id);
            var arc = Travel.Gates(data, "breakers").Single(g => g.Target == Id).Degrees;
            return JumpFeature.Arrival(JumpTuning.Of(data), s.Middle, Chart.Radius(data, s), arc);
        }

        static List<int> Wakeful(Simulation sim) =>
            Enumerable.Range(1, sim.World.NextId - 1).Where(id => sim.World.Npcs.Has(id) && !sim.World.Npcs.Get(id).Friendly && sim.World.Bodies.Has(id)).ToList();

        [Test]
        public void LastLightIsAStationlessBadlandsSystemOfADimRedSunADeadMoonAndADriftOfWreckage()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless, s.Stations.Length), Is.EqualTo(("Last Light", "red dwarf", "badlands", true, 0)));
            Assert.That(s.Backdrop.Single(b => b.Sun != null).Sun, Is.EqualTo("red-dwarf"));
            Assert.That(s.Backdrop.Single(b => b.Body == "Lull").Model, Is.EqualTo("planet_moon"), "the cold dead moon");
            Assert.That(s.Backdrop.Count(b => b.Id.StartsWith("wreck-")), Is.GreaterThanOrEqualTo(8), "the drift of wreckage");
            Assert.That(s.Backdrop.Where(b => b.Model != null).Select(b => b.Model).Distinct().OrderBy(m => m), Is.EqualTo(new[] { "planet_moon", "planet_rocky" }), "existing models only");
            Assert.That(s.CrossSeconds, Is.InRange(400f, 500f), "loop times stay near Sol's");
            Assert.That(s.Zone, Is.EqualTo(data.Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id).Zone), "the star map says the same zone");
        }

        [Test]
        public void ItsOreIsIronAndCobaltAsPoorAsTheShallows()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That(field.Ores, Is.EqualTo(new[] { "iron", "cobalt" }));
            Assert.That((field.RichMin, field.RichMax), Is.EqualTo((1.0f, 1.25f)), "richness 1 on the map");
            Assert.That(data.Get(RockSpot.Topic()).Where(r => r.System == Id).Select(r => r.Ore).Distinct().OrderBy(o => o), Is.EqualTo(new[] { "cobalt", "iron" }));
        }

        [Test]
        public void TheSleepersAreTwelveWakefulInFiveTinyBerthsWithAnEmptyMiddleAndNoOneElse()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            Assert.That(s.Cast.Length, Is.EqualTo(12));
            Assert.That(s.Cast.All(c => c.Kind == CastKind.Crew), Is.True, "no pilot, no traffic: only Wakeful");
            Assert.That(s.LoneCount, Is.EqualTo(0), "none wanders alone: they all sleep in a berth");
            Assert.That(s.AllCast().Select(c => c.FoeId).Distinct().OrderBy(f => f), Is.EqualTo(new[] { "bigs", "kiter", "mili" }), "existing foes only");
            Assert.That(s.Homes.Length, Is.EqualTo(5));
            Assert.That(s.Homes.All(h => h.Radius <= 16f), Is.True, "a berth is tiny: a sleeper hardly moves");
            Assert.That(s.Cast.Select(c => c.HomeId).Distinct().Count(), Is.EqualTo(5));
            foreach (var h in s.Homes)
                Assert.That((h.At - s.Middle).Length, Is.InRange(380f, 480f), $"{h.Id} lies on the ring round the middle");
            Assert.That(s.Homes.Min(h => (h.At - s.Middle).Length), Is.GreaterThan(CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell * 10f), "the middle is empty");
        }

        [Test]
        public void ASleepingBerthIsApartFromTheOthersAndClearOfWhereAJumpArrives()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var sight = CombatTuning.Of(data).SensorRange / Ships.PixelsPerCell;
            var arrival = Arrival(data);
            foreach (var h in s.Homes)
            {
                Assert.That((h.At - arrival).Length, Is.GreaterThan(sight + h.Radius + 40f), $"{h.Id} is clear of the arrival");
                foreach (var o in s.Homes.Where(o => o.Id != h.Id))
                    Assert.That((h.At - o.At).Length, Is.GreaterThan(2f * sight), $"{h.Id} and {o.Id} cannot see each other's sleepers: waking one wakes only its own berth");
            }
        }

        [Test]
        public void ArrivingByJumpWakesNobodyAndEveryoneStaysInItsBerth()
        {
            var data = Repo();
            var s = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, Arrival(data), 20);
            var fighters = sim.World.Find<Fighter>();
            var sleepers = Wakeful(sim);
            Assert.That(sleepers.Count, Is.EqualTo(12), "all twelve are out");
            sim.Step(20 * 40);
            foreach (var id in sleepers)
            {
                Assert.That((fighters.Get(id).Angry, fighters.Get(id).Alert), Is.EqualTo((false, 0)), "asleep: no alert, no attack");
                var pos = sim.World.Bodies.Get(id).Pos;
                Assert.That(s.Homes.Any(h => (pos - h.At).Length <= h.Radius + 4f), Is.True, "still in its berth");
            }
        }

        [Test]
        public void FlyingUpToABerthWakesItThenItAttacksWithoutAShot()
        {
            var data = Repo();
            var t = CombatTuning.Of(data);
            var sim = Run(data, out var player, Arrival(data), 60);
            var fighters = sim.World.Find<Fighter>();
            var sleeper = Wakeful(sim).First();
            sim.World.Bodies.Get(player) = Body.At(sim.World.Bodies.Get(sleeper).Pos + new Vec2(t.SensorRange / Ships.PixelsPerCell - 3f, 0f));
            sim.Step(1);
            Assert.That(fighters.Get(sleeper).Alert, Is.EqualTo(1), "Alert: it sees the player");
            sim.Step((int)(t.AlertSeconds * Simulation.TickRate + 0.5f));
            Assert.That((fighters.Get(sleeper).Angry, fighters.Get(sleeper).Target), Is.EqualTo((true, player)), "Attack");
        }

        [Test]
        public void TheBreakersAndLastLightHaveAnArcToEachOtherThatFaceOppositeWays()
        {
            var data = Repo();
            var toLast = Travel.Gates(data, "breakers").Single(g => g.Target == Id);
            var toBreakers = Travel.Gates(data, Id).Single(g => g.Target == "breakers");
            Assert.That(JumpFeature.Between(toLast.Degrees, toBreakers.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EqualTo(new[] { "breakers" }), "the Breakers is its one neighbour on the map: the end of the arm");
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
            Assert.That(Travel.Uncharted(data, "breakers"), Is.Empty);
            Assert.That(Travel.Gates(data, "breakers").Select(g => g.Target), Is.EquivalentTo(new[] { "greyfield", Id }));
        }

        [Test]
        public void ItsClueIsTheCardLineOnTheStarMapAndHintsAtSomethingOlderThanEarth()
        {
            var node = Repo().Get(GD.Features.Map.Sim.StarNode.Topic()).Single(n => n.Id == Id);
            Assert.That(node.Only, Does.Contain("Wakeful").And.Contain("sleep").And.Contain("No station").And.Contain("older than Earth"));
        }

        [Test]
        public void SolIsBitForBitTheSameWithAndWithoutLastLightInTheData()
        {
            var with = AppSimTests.RepoData();
            var files = AppSimTests.RepoFiles();
            files["systems"] = files["systems"].Substring(0, files["systems"].LastIndexOf(",\n  {\n    \"id\": \"lastlight\"")) + "\n]\n";
            foreach (var topic in new[] { "orefield", "rocks" })
                files[topic] = string.Join("\n", files[topic].Split('\n').Where(l => !l.Contains("\"lastlight\""))).Replace(",\n]", "\n]");
            Assert.That(files["systems"], Does.Not.Contain("lastlight"));
            var a = NewGame.Create(1, with, out _, null, 0); a.Step(600);
            var b = NewGame.Create(1, DataSet.Load(files, FeatureList.Topics()), out _, null, 0); b.Step(600);
            Assert.That(a.Hash(), Is.Not.Zero);
            Assert.That(a.Hash(), Is.EqualTo(b.Hash()));
        }
    }
}
