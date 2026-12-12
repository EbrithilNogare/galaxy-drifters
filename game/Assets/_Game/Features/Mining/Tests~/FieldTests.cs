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

        static OreField Field() => AppSimTests.RepoData().Get(OreField.Topic()).Single();

        /// <summary>What picking up a rock does to the world: it is marked taken (Mining does it when the ship reaches the rock); the rest is the rules' own.</summary>
        static void Take(Simulation sim, int rock) => sim.World.Pickups.Get(rock).Taken = sim.Tick;

        [Test]
        public void RocksLieOverTheWholeSystemNotOnlyAroundTheBase()
        {
            var sim = Game(out _);
            var field = Field();
            var rocks = Rocks(sim);
            Assert.That(rocks.Count, Is.GreaterThanOrEqualTo(field.PerSector * field.Across * field.Across / 2), "the field's own rocks and the 8 fixed ones");
            Assert.That(rocks.Min(r => r.At.X), Is.LessThan(-field.Half * 0.8f));
            Assert.That(rocks.Max(r => r.At.X), Is.GreaterThan(field.Half * 0.8f));
            Assert.That(rocks.Min(r => r.At.Y), Is.LessThan(-field.Half * 0.8f));
            Assert.That(rocks.Max(r => r.At.Y), Is.GreaterThan(field.Half * 0.8f));
            Assert.That(rocks.Count(r => System.Math.Abs(r.At.X) < 65 && System.Math.Abs(r.At.Y) < 38), Is.GreaterThanOrEqualTo(2), "the start is pleasant: some rocks are on the first screen (about 130 x 75 cells)");
            var counts = rocks.GroupBy(r => (int)System.Math.Floor((r.At.X + field.Half) / field.Sector) * 100 + (int)System.Math.Floor((r.At.Y + field.Half) / field.Sector));
            Assert.That(counts.Max(g => g.Count()), Is.LessThanOrEqualTo(field.MaxPerSector));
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
            var perSector = Rocks(sim).GroupBy(r => (int)System.Math.Floor((r.At.X + field.Half) / field.Sector) * 100 + (int)System.Math.Floor((r.At.Y + field.Half) / field.Sector));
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

        [TestCase("\"maxPerSector\": 3", "\"maxPerSector\": 2", "maxPerSector")]
        [TestCase("\"half\": 300", "\"half\": 5", "half")]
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
