using System;
using System.Collections.Generic;
using System.Linq;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Rim.Sim;
using NUnit.Framework;

namespace GD.Features.Rim.Tests
{
    public class RimTests
    {
        const string ShipsJson = "[{\"id\":\"nano\",\"name\":\"Nano\",\"size\":\"Small\",\"role\":\"Starter\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3,\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"mass\":4,\"length\":6.6}]";
        const string Look = "\"look\":{\"launch\":42,\"rockSize\":1.3,\"trail\":9,\"burstSeconds\":0.5,\"chips\":5,\"fieldCell\":14,\"fieldPool\":56,\"fieldReach\":62,\"fieldFull\":58,\"fieldMax\":0.5,\"fieldSize\":2.4,\"fieldDrift\":2.0,\"fieldPeriod\":45,\"shield\":\"#6fe8ff\",\"hull\":\"#ff9a4a\",\"rock\":\"#c9b8a2\"}";
        static string RimJson(string numbers = "\"warnCells\":25,\"graceSeconds\":4,\"hitEvery\":0.6,\"flightSeconds\":0.5,\"spreadDegrees\":70,\"maxRocks\":6,\"edge\":0.5,\"farCells\":60,\"pctBase\":1.0,\"pctPerCell\":0.3") =>
            "[{\"id\":\"default\"," + numbers + "," + Look + "}]";

        static DataSet Data(string rim = null) => DataSet.Load(new Dictionary<string, string> { ["ships"] = ShipsJson, ["rim"] = rim ?? RimJson() }, new Topic[] { Ships.Topic(), RimTuning.Topic() });

        /// <summary>A stand-in for whoever takes damage: adds up the hits of ShipEvents.Struck (the rim's tests never name Combat).</summary>
        sealed class Taker : ISystem
        {
            public readonly List<(int Tick, float Damage, Vec2 From)> Hits = new List<(int, float, Vec2)>();
            public void Tick(Simulation sim)
            {
                foreach (var e in sim.Events.Items) if (e.Type == ShipEvents.Struck) Hits.Add((sim.Tick, e.Value, e.Point));
            }
        }

        const float Radius = 100f;

        static Simulation Game(out int ship, out Taker taker, float x = 0f, string rim = null, bool place = true)
        {
            taker = new Taker();
            var sim = new Simulation(1, new RimSystem(Data(rim)), taker, new Motion());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(new Vec2(x, 0)));
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            if (place) sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Zone = "frontier", Middle = Vec2.Zero, Radius = Radius });
            return sim;
        }

        static void Put(Simulation sim, int ship, float x) => sim.World.Bodies.Set(ship, Body.At(new Vec2(x, 0)));

        [Test]
        public void InsideTheRimNothingFalls()
        {
            var sim = Game(out var ship, out var taker, 99f);
            sim.Step(60 * 30);
            Assert.That(taker.Hits, Is.Empty);
            Assert.That(sim.World.Find<Storm>().Get(ship).Beyond, Is.EqualTo(0f));
            sim = Game(out _, out taker, 99f, place: false);   // no circle at all: no storm either
            sim.Step(30 * 30);
            Assert.That(taker.Hits, Is.Empty);
        }

        [Test]
        public void BeyondTheRimRocksLandAtTheDataRateAndComeFromOutside()
        {
            var sim = Game(out var ship, out var taker, 120f);   // 20 % beyond
            sim.Step(30 * 30);
            Assert.That(taker.Hits.Count, Is.InRange(45, 50), "a rock every 0.6 s for 30 s, the first one a moment after crossing");
            Assert.That(taker.Hits[0].Tick, Is.InRange(18 + 15 - 1, 18 + 15 + 1), "0.6 s wait + 0.5 s of flight");
            foreach (var h in taker.Hits)
            {
                Assert.That(h.From.Length, Is.EqualTo(1f).Within(1e-4f), "a unit vector");
                Assert.That(h.From.X, Is.GreaterThan(0f), "from outside: the ship is east of the star, the rock comes from the east side (within 70 degrees of straight out)");
            }
            Assert.That(sim.World.Find<Storm>().Get(ship).Beyond, Is.EqualTo(0.2f).Within(1e-4f));
        }

        [Test]
        public void TheStormGrowsWithDistanceAndNotWithTime()
        {
            var sim = Game(out _, out var taker, 110f);
            sim.Step(40 * 30);
            var early = taker.Hits.Take(3).Average(h => h.Damage);
            var late = taker.Hits.Skip(taker.Hits.Count - 3).Average(h => h.Damage);
            Assert.That(late, Is.EqualTo(early).Within(early * 0.01f), $"the same spot: {early} then {late} a rock: time out there adds nothing");

            var near = Game(out _, out var tn, 110f); near.Step(10 * 30);
            var far = Game(out _, out var tf, 150f); far.Step(10 * 30);
            Assert.That(tf.Hits.Sum(h => h.Damage), Is.GreaterThan(tn.Hits.Sum(h => h.Damage) * 2f), "5 times as far out (50 cells, not 10), the same ten seconds: more than twice the damage");
            var t = RimTuning.Of(Data());
            Assert.That(t.Dps(100f, 0f), Is.EqualTo(1f), "1 % of the 100 points a second at the start");
            Assert.That(t.Dps(3500f, 0f), Is.EqualTo(35f), "a ship of 3500 points: the same share");
            Assert.That(tn.Hits[0].Damage, Is.EqualTo(t.Dps(100f, 10f) * t.HitEvery).Within(0.2f), "a rock does a rock's share of the damage a second at the moment it was thrown");
        }

        /// <summary>For the achievement "Past the edge": far out, back by its own engines and alive; a ship that is put back (lost, called home) did not come back.</summary>
        [Test]
        public void ComingBackFromFarOutIsSaidOnceAndBeingPutBackIsNot()
        {
            int Said(float far, bool flies, float until = 50f)   // until: flies back this far, then is put at the middle
            {
                var sim = Game(out var ship, out _, 50f);
                var said = 0;
                void Go(float x) { Put(sim, ship, x); sim.Step(); foreach (var e in sim.Events.Items) if (e.Type == RimFeature.Survived) said++; }
                for (var x = 50f; x < 100f + far; x += 2f) Go(x);
                if (flies) for (var x = 100f + far; x > until; x -= 2f) Go(x);
                for (var i = 0; i < 6 * 30; i++) Go(until < 100f && until > 50f && i < 30 ? until : until == 50f ? 50f : 0f);
                return said;
            }
            Assert.That(Said(70f, true), Is.EqualTo(1));
            Assert.That(Said(40f, true), Is.EqualTo(0), "not far enough");
            Assert.That(Said(70f, false), Is.EqualTo(0), "it was put back");
            Assert.That(Said(70f, true, 102f), Is.EqualTo(0), "lost just outside the rim");
            Assert.That(Said(70f, true, 98f), Is.EqualTo(0), "lost a second after it was back, before it was safe");
        }

        [Test]
        public void TheCountOfSecondsOutsideRunsBackOnlyAfterTheGrace()
        {
            var sim = Game(out var ship, out var taker, 120f);
            sim.Step(10 * 30);
            var storm = sim.World.Find<Storm>();
            Assert.That(storm.Get(ship).Outside, Is.EqualTo(300));
            Put(sim, ship, 50f);
            sim.Step(3 * 30);
            Assert.That(storm.Get(ship).Outside, Is.GreaterThan(0), "3 s inside of the 4: the clock still stands");
            Put(sim, ship, 120f);
            sim.Step(30);
            Assert.That(storm.Get(ship).Outside, Is.GreaterThan(300), "out again within the grace: it went on");
            Put(sim, ship, 50f);
            sim.Step(4 * 30 + 2);
            Assert.That(storm.Get(ship).Outside, Is.EqualTo(0), "4 s inside: back to 0");
            var before = taker.Hits.Last().Damage;
            taker.Hits.Clear();
            Put(sim, ship, 120f);
            sim.Step(2 * 30);
            Assert.That(taker.Hits.Count, Is.InRange(1, 2));
            Assert.That(taker.Hits.Max(h => h.Damage), Is.EqualTo(before).Within(before * 0.01f), $"the same spot, the same hit ({before} before): damage never depended on the count");
        }

        [Test]
        public void ANewCrossingWaitsForItsFirstRockButAHopInsideTheGraceDoesNot()
        {
            var sim = Game(out var ship, out var taker, 120f);
            var storm = sim.World.Find<Storm>();
            sim.Step(3 * 30);
            while (storm.Get(ship).Wait != 3) sim.Step();   // a rock is about to be thrown
            var landed = storm.Get(ship).Landed;
            Put(sim, ship, 50f); sim.Step(1);
            Put(sim, ship, 120f);
            sim.Step(20);
            Assert.That(storm.Get(ship).Landed, Is.GreaterThan(landed), "a hop in and out within the grace: the throw that was about to happen is not delayed again (a fresh crossing waits 0.6 s + 0.5 s of flight = 33 ticks)");
        }

        [Test]
        public void ThePointCoreGivesForASpotOutsideIsNeverCountedAsOutside()
        {
            var sim = Game(out var ship, out var taker, 0f);
            var storm = sim.World.Find<Storm>();
            var circle = new Place { Middle = new Vec2(27f, 9f), Radius = 195f };
            sim.World.Find<Place>().Set(ship, circle);
            int n = 0;
            for (int i = 0; i < 3000; i++)
            {
                var angle = i * 0.754877f;   // all round the circle, never the same twice
                var far = circle.Middle + new Vec2(MathF.Cos(angle), MathF.Sin(angle)) * (196f + (i % 97) * 31.7f);
                var rim = circle.Inside(far);
                sim.World.Bodies.Set(ship, Body.At(rim));
                sim.Step();
                if (!storm.Has(ship)) continue;
                n++;
                Assert.That(storm.Get(ship).Beyond, Is.EqualTo(0f), $"point {i} {rim} is {(rim - circle.Middle).Length - circle.Radius} past the rim");
            }
            Assert.That(n, Is.EqualTo(3000));
            Assert.That(taker.Hits, Is.Empty);
            Assert.That(storm.Get(ship).Outside, Is.EqualTo(0));
            sim.World.Bodies.Set(ship, Body.At(new Vec2(27f + 195f + 0.4f, 9f)));   // inside the 0.5 dead zone: still not out
            sim.Step();
            Assert.That(storm.Get(ship).Beyond, Is.EqualTo(0f));
            sim.World.Bodies.Set(ship, Body.At(new Vec2(27f + 195f + 0.7f, 9f)));
            sim.Step();
            Assert.That(storm.Get(ship).Beyond, Is.GreaterThan(0f), "past the dead zone it is out");
        }

        [Test]
        public void ARockInTheAirIsGoneWhenTheShipIsBackInside()
        {
            var sim = Game(out var ship, out var taker, 120f);
            sim.Step(18 + 3);   // the first rock is thrown at tick 18
            Assert.That(sim.World.Find<Storm>().Get(ship).Rocks.Count(r => r.Left > 0), Is.EqualTo(1));
            Put(sim, ship, 50f);
            sim.Step(60);
            Assert.That(taker.Hits, Is.Empty, "no hit lands on a ship that is inside");
            Assert.That(sim.World.Find<Storm>().Get(ship).Rocks.Count(r => r.Left > 0), Is.EqualTo(0));
        }

        [Test]
        public void NeverMoreRocksThanTheCapAndTheRunIsRepeatable()
        {
            ulong Run(out int most, out ulong rng)
            {
                var sim = Game(out var ship, out _, 130f);
                most = 0;
                for (int i = 0; i < 40 * 30; i++)
                {
                    sim.Step();
                    most = Math.Max(most, sim.World.Find<Storm>().Get(ship).Rocks.Count(r => r.Left > 0));
                }
                rng = sim.Rng.State;
                return sim.Hash();
            }
            var a = Run(out var most, out var rngA);
            var b = Run(out _, out _);
            Assert.That(a, Is.EqualTo(b), "same start, same hash");
            Assert.That(most, Is.InRange(1, 6));
            Assert.That(rngA, Is.EqualTo(new Rng(1).State), "the storm never draws from the Sim's random");
        }

        [Test]
        public void ADirectionIsTheSameOnEveryRun()
        {
            var sim = Game(out _, out var taker, 120f); sim.Step(60);
            var again = Game(out _, out var second, 120f); again.Step(60);
            Assert.That(taker.Hits.Select(h => h.From), Is.EqualTo(second.Hits.Select(h => h.From)));
            Assert.That(taker.Hits.Count, Is.GreaterThan(0));
        }

        [TestCase("\"maxRocks\":6", "\"maxRocks\":0", "maxRocks")]
        [TestCase("\"maxRocks\":6", "\"maxRocks\":17", "maxRocks")]
        [TestCase("\"hitEvery\":0.6", "\"hitEvery\":0", "hitEvery")]
        [TestCase("\"warnCells\":25", "\"warnCells\":0", "warnCells")]
        [TestCase("\"pctPerCell\":0.3", "\"pctPerCell\":-1", "pctPerCell")]
        [TestCase("\"edge\":0.5", "\"edge\":-1", "edge")]
        [TestCase("\"maxRocks\":6", "\"maxRocks\":1", "maxRocks")]   // 1 rock × 0.6 s cannot hold a rock that flies 0.5 s... it can; with flight 5 s it cannot (below)
        public void BadNumbersAreRefusedByName(string was, string now, string name)
        {
            var text = RimJson().Replace(was, now);
            if (was == "\"maxRocks\":6" && now == "\"maxRocks\":1") text = text.Replace("\"flightSeconds\":0.5", "\"flightSeconds\":5");
            var e = Assert.Throws<DataException>(() => Data(text));
            Assert.That(string.Join("\n", e.Problems), Does.Contain(name));
        }
    }
}
