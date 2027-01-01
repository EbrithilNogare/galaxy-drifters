using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using GD.Features.Mining.Sim;
using GD.Features.Sol.Sim;
using NUnit.Framework;

namespace GD.App.Sim.Tests
{
    /// <summary>The Drain (data/systems.json, orefield.json, rocks.json; task system-drain): the black hole between the Fence and the Sieve, built from data alone: a normal system with the hole in the middle, no station and no traffic, few rocks,
    /// two dead rocky planets, Wakeful about, and jump arcs to the Fence and the Sieve. Crossing the hole is CrossingTests'.</summary>
    public class DrainTests
    {
        const string Id = "drain";

        static DataSet Repo() => AppSimTests.RepoData();

        static Simulation Run(DataSet data, out int player, int ticks = 60)
        {
            var sim = NewGame.Create(1, data, out player, new SaveData { System = Id, X = 260, Y = 40 }, 0);
            sim.Step(ticks);
            return sim;
        }

        static List<int> Having<T>(Simulation sim, Store<T> store) where T : struct => Enumerable.Range(1, sim.World.NextId - 1).Where(store.Has).ToList();

        [Test]
        public void TheDrainHasTheHoleInTheMiddleNoStationTwoDeadPlanetsAndABelt()
        {
            var data = Repo();
            Assert.That(DataSet.Check(AppSimTests.RepoFiles(), FeatureList.Topics()), Is.Empty);
            var s = StarSystem.Find(data, Id);
            Assert.That((s.Name, s.Star, s.Zone, s.Stationless, s.Stations.Length), Is.EqualTo(("The Drain", "black hole", "frontier", true, 0)));
            Assert.That(s.Middle, Is.EqualTo(Vec2.Zero), "the hole is the middle of the circle");
            Assert.That(s.Bodies.Select(b => (b.Type, b.Name)), Is.EqualTo(new[] { ("rocky", "Dregs"), ("rocky", "Slag"), ("belt", "The Spill") }));
            var hole = s.Backdrop.Single(b => b.Model == "hole_black");
            Assert.That((hole.At, hole.Size), Is.EqualTo((Vec2.Zero, 105f)), "the hole's picture sits on the middle, as wide as a station");
            Assert.That(s.Backdrop.Any(b => b.Sun != null), Is.False, "no sun: the hole is the star");
            Assert.That(s.TrafficCount, Is.EqualTo(0));
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Pilot), Is.EqualTo(1), "one Earth pilot");
            Assert.That(s.Cast.Count(c => c.Kind == CastKind.Crew) + s.LoneCount, Is.EqualTo(15), "Wakeful about: a den of three, two groups of five and four, two alone and a hunter");
            Assert.That(s.Encounters.Select(e => e.FoeId), Does.Contain("bigs"));
            Assert.That((s.Start - s.Middle).Length, Is.GreaterThan(150f), "a new game starts well away from the hole");
        }

        [Test]
        public void NoRockLiesInTheHoleAShipWouldCrossFor()
        {
            var data = Repo();
            var radius = StarSystem.Find(data, Id).Hole.Radius;
            for (var seed = 1; seed <= 20; seed++)
            {
                var sim = NewGame.Create((ulong)seed, data, out _, new SaveData { System = Id, X = 260, Y = 40 }, 0);
                sim.Step(2);
                foreach (var id in Having(sim, sim.World.Find<Rock>()))
                    Assert.That(sim.World.Bodies.Get(id).Pos.Length, Is.GreaterThan(radius), $"seed {seed}");
            }
        }

        [Test]
        public void ItHasFewRocksOfTitaniumAndQuartzAndJumpArcsToTheFenceAndTheSieve()
        {
            var data = Repo();
            var field = data.Get(OreField.Topic()).Single(o => o.System == Id);
            Assert.That((field.Ores, field.Count), Is.EqualTo((new[] { "titanium", "quartz" }, 25)), "fewer rocks than any other system");
            Assert.That(data.Get(OreField.Topic()).Where(o => o.System != Id).All(o => o.Count > field.Count));
            Assert.That(Travel.Gates(data, Id).Select(g => g.Target), Is.EquivalentTo(new[] { "fence", "sieve" }));
            Assert.That(Travel.Uncharted(data, Id), Is.Empty);
            Assert.That(Travel.Gates(data, "fence").Select(g => g.Target), Does.Contain(Id));
            Assert.That(Travel.Gates(data, "sieve").Select(g => g.Target), Is.EquivalentTo(new[] { Id, "greyfield" }), "the Sieve leads to the Drain and to Greyfield");
            var toDrain = Travel.Gates(data, "fence").Single(g => g.Target == Id);
            var back = Travel.Gates(data, Id).Single(g => g.Target == "fence");
            Assert.That(JumpFeature.Between(toDrain.Degrees, back.Degrees + 180.0), Is.EqualTo(0).Within(1e-3));
        }

        [Test]
        public void AGameInTheDrainBuildsWithoutAStationAndItsCastStaysInsideTheCircle()
        {
            var data = Repo();
            var system = StarSystem.Find(data, Id);
            var sim = Run(data, out var player, 600);
            Assert.That(SolFeature.Of(sim).Id, Is.EqualTo(Id));
            var place = sim.World.Find<Place>().Get(player);
            Assert.That((place.Middle, place.Zone, place.Hostile), Is.EqualTo((Vec2.Zero, "frontier", false)));
            Assert.That(Having(sim, sim.World.Find<Station>()), Is.Empty, "a black hole has no station");
            Assert.That(Having(sim, sim.World.Find<Rock>()), Has.Count.EqualTo(25));
            var roster = sim.World.Find<Roster>();
            Assert.That(roster.Get(Having(sim, roster).Single()).Ship, Has.Length.EqualTo(system.Cast.Length + system.LoneCount));
            foreach (var p in Having(sim, sim.World.Find<Pilot>()).Where(sim.World.Bodies.Has))
                Assert.That((sim.World.Bodies.Get(p).Pos - system.Middle).Length, Is.LessThanOrEqualTo(place.Radius), "nobody is outside the circle");
        }
    }
}
