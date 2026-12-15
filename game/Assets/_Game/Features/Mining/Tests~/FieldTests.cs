using System.Collections.Generic;
using System.Linq;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Mining.Sim;
using NUnit.Framework;

namespace GD.Features.Mining.Tests
{
    /// <summary>The ore field (data/orefield.json, docs/design/02-resources.md): rocks over the whole system, the same number after any amount of taking, never in the station or on the player.</summary>
    public class FieldTests
    {
        static Simulation Game(out int player, ulong seed = 1)
        {
            var sim = NewGame.Create(seed, AppSimTests.RepoData(), out player);
            sim.Step();
            return sim;
        }

        /// <summary>The rocks that are not taken, as (id, position).</summary>
        static List<(int Id, Vec2 At)> Rocks(Simulation sim)
        {
            var rocks = sim.World.Find<Rock>();
            var list = new List<(int, Vec2)>();
            for (int id = 1; id < sim.World.NextId; id++)
                if (rocks.Has(id) && sim.World.Pickups.Get(id).Taken == 0) list.Add((id, sim.World.Bodies.Get(id).Pos));
            return list;
        }

        /// <summary>Core's circle of the system the player is in (decisions 2026-12-15): the feature that lays the system out writes it; a game without one fails here, not with a null.</summary>
        static Place Circle(Simulation sim, int player)
        {
            var places = sim.World.Find<Place>();
            Assert.That(places != null && places.Has(player), Is.True, "the player has Core's Place (Sol writes it in a new game)");
            return places.Get(player);
        }

        [Test]
        public void WithoutASystemCircleThereIsNoFieldOnlyTheFixedRocks()
        {
            var data = AppSimTests.RepoData();
            var sim = new Simulation(1, GD.Features.Mining.Sim.Mining.Systems(data, "sol"));
            var player = sim.World.Create();
            sim.World.Bodies.Set(player, Body.At(Vec2.Zero));
            sim.World.Ships.Set(player, new Ship { Class = "nano" });
            sim.Step(3);
            Assert.That(Rocks(sim).Count, Is.EqualTo(8), "the 8 rocks of data/rocks.json; nothing is laid where no circle says the system is");
        }

        static OreField Field() => AppSimTests.RepoData().Get(OreField.Topic()).Single();

        /// <summary>What picking up a rock does to the world: it is marked taken (Mining does it when the ship reaches the rock); the rest is the rules' own.</summary>
        static void Take(Simulation sim, int rock) => sim.World.Pickups.Get(rock).Taken = sim.Tick;

        [Test]
        public void RocksLieOverTheWholeSystemNotOnlyAroundTheBase()
        {
            var sim = Game(out var player);
            var field = Field();
            var rocks = Rocks(sim);
            var disc = field.DiscIn(Circle(sim, player));
            Assert.That(disc.Radius, Is.EqualTo(185f), "the system's 195 cells less the rim gap");
            Assert.That(rocks.Count, Is.InRange(48, 56), "about 52: one a sector of 47 cells (decisions 2026-12-15: the density the user picked)");
            float From(Vec2 p, float dx, float dy) => (p.X - disc.Middle.X) * dx + (p.Y - disc.Middle.Y) * dy;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                Assert.That(rocks.Max(r => From(r.At, dx, dy)), Is.GreaterThan(disc.Radius * 0.75f), $"rocks out to the rim toward ({dx}, {dy})");
            Assert.That(rocks.Max(r => (r.At - disc.Middle).Length), Is.LessThanOrEqualTo(disc.Radius), "every rock in the disc round the star");
            Assert.That(rocks.Count(r => System.Math.Abs(r.At.X) < 65 && System.Math.Abs(r.At.Y) < 38), Is.GreaterThanOrEqualTo(2), "the start is pleasant: some rocks are on the first screen (about 130 x 75 cells)");
            var counts = rocks.GroupBy(r => disc.SectorOf(r.At));
            Assert.That(counts.Max(g => g.Count()), Is.LessThanOrEqualTo(field.MaxPerSector));
        }

        [Test]
        public void TheWholeFieldLiesInsideTheSystemsCircleWhateverIsTaken()
        {
            var sim = Game(out var player);
            var place = Circle(sim, player);
            Assert.That(place.Radius, Is.GreaterThan(100f));
            for (int round = 0; round < 3; round++)
            {
                foreach (var (id, at) in Rocks(sim)) Assert.That((at - place.Middle).Length, Is.LessThanOrEqualTo(place.Radius - 5f), $"rock {id} at {at}");
                foreach (var (id, _) in Rocks(sim)) Take(sim, id);
                sim.Step(25 * 30);
            }
        }

        [Test]
        public void TheSameNumberOfRocksAfterTwoHundredAreTakenAsInAFreshGame()
        {
            var sim = Game(out _);
            var fresh = Rocks(sim).Count;
            int taken = 0;
            for (int round = 0; round < 4 && taken < 200; round++)
            {
                foreach (var (id, _) in Rocks(sim)) { Take(sim, id); taken++; }
                sim.Step(25 * 30);   // data/orefield.json respawnSeconds 20, and the taken rocks break up
                Assert.That(Rocks(sim).Count, Is.EqualTo(fresh), $"round {round}: every rock taken is replaced");
            }
            Assert.That(taken, Is.GreaterThanOrEqualTo(200));
            var field = Field();
            var disc = field.DiscIn(Circle(sim, 1));
            var perSector = Rocks(sim).GroupBy(r => disc.SectorOf(r.At));
            Assert.That(perSector.Max(g => g.Count()), Is.LessThanOrEqualTo(field.MaxPerSector), "no sector is over its cap, however much was taken");
        }

        [Test]
        public void ARockTakenIsReplacedOnlyAfterTheDelayAndElsewhere()
        {
            var sim = Game(out _);
            var before = Rocks(sim);
            var gone = before[before.Count / 2];
            Take(sim, gone.Id);
            sim.Step(15 * 30);
            Assert.That(Rocks(sim).Count, Is.EqualTo(before.Count - 1), "15 s: the delay (20 s) has not run out");
            sim.Step(10 * 30);
            var now = Rocks(sim);
            Assert.That(now.Count, Is.EqualTo(before.Count));
            var fresh = now.Where(r => before.All(b => b.Id != r.Id)).ToList();
            Assert.That(fresh, Has.Count.EqualTo(1));
            Assert.That((fresh[0].At - gone.At).Length, Is.GreaterThan(0.01f), "at a spot of its own");
        }

        [Test]
        public void NothingAppearsInsideTheStationOrOnAShip()
        {
            var sim = Game(out var player);
            var station = sim.World.Bodies.Get(2).Pos;
            var radius = sim.World.Docks.Get(2).Radius;
            var field = Field();
            int seen = sim.World.NextId, made = 0;
            for (int round = 0; round < 40; round++)
            {
                foreach (var (id, _) in Rocks(sim)) Take(sim, id);
                // the player sits where rocks would like to be: over the station's edge and over the field's middle in turn
                sim.World.Bodies.Get(player) = Body.At(round % 2 == 0 ? station + new Vec2(radius + 10, 0) : new Vec2(0, 0));
                for (int t = 0; t < 25 * 30; t++)
                {
                    sim.Step();
                    var rocks = sim.World.Find<Rock>();
                    for (; seen < sim.World.NextId; seen++)
                    {
                        if (!rocks.Has(seen)) continue;
                        var at = sim.World.Bodies.Get(seen).Pos;
                        made++;
                        Assert.That((at - station).Length, Is.GreaterThanOrEqualTo(radius + field.ClearStation - 0.01f), "not in the station");
                        Assert.That((at - sim.World.Bodies.Get(player).Pos).Length, Is.GreaterThanOrEqualTo(field.ClearShip - 0.5f), "not on the player (the ship flies at most 2 cells a tick)");
                    }
                }
            }
            Assert.That(made, Is.GreaterThan(1000), "the rocks were made again and again");
        }

        [Test]
        public void TheFieldIsTheSameForTheSameSeedAndNotForAnother()
        {
            var a = Rocks(Game(out _, 5)).Select(r => r.At).ToList();
            var b = Rocks(Game(out _, 5)).Select(r => r.At).ToList();
            var c = Rocks(Game(out _, 6)).Select(r => r.At).ToList();
            Assert.That(a, Is.EqualTo(b));
            Assert.That(a, Is.Not.EqualTo(c));
        }

        [TestCase("\"maxPerSector\": 2", "\"maxPerSector\": 1", "maxPerSector")]
        [TestCase("\"rimGap\": 10", "\"rimGap\": -5", "rimGap")]
        [TestCase("\"weights\": [1]", "\"weights\": [1, 1]", "weights")]
        [TestCase("\"richMax\": 1.5", "\"richMax\": 0.9", "richMax")]
        [TestCase("\"ores\": [\"iron\"]", "\"ores\": [\"unobtainium\"]", "unobtainium")]
        public void TheOreFieldDataRefusesWhatIsWrong(string from, string to, string saysSo)
        {
            var files = AppSimTests.RepoFiles();
            Assert.That(files["orefield"], Does.Contain(from));
            files["orefield"] = files["orefield"].Replace(from, to);
            Assert.That(DataSet.Check(files, FeatureList.Topics()), Has.Some.Contains(saysSo));
        }
    }
}
