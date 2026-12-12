using System;
using System.Collections.Generic;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Flight.Sim;
using NUnit.Framework;

namespace GD.Features.Flight.Tests
{
    public class FlightTests
    {
        // Two ship classes (speed in Full HD pixels per second: 100 px = 5 cells) and the tuning of data/flight.json.
        const string ShipsJson = "[" +
            "{\"id\":\"nano\",\"name\":\"Nano\",\"size\":\"Small\",\"role\":\"Starter\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3,\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"speed\":100,\"mass\":4,\"length\":6.6}," +
            "{\"id\":\"fast\",\"name\":\"Fast\",\"size\":\"Max\",\"role\":\"Speed\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3,\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"speed\":200,\"mass\":4,\"length\":6.6}]";
        const string FlightJson = "[{\"id\":\"default\",\"steer\":2.2,\"approach\":0.55,\"drag\":1.6,\"arrive\":6,\"turn\":5,\"turnFrom\":8}]";

        static DataSet Data(string flight = FlightJson) => DataSet.Load(new Dictionary<string, string> { ["ships"] = ShipsJson, ["flight"] = flight },
            new Topic[] { Ships.Topic(), FlightTuning.Topic() });

        static Simulation Sim(out int ship, string shipClass = "nano")
        {
            var sim = new Simulation(1, GD.Features.Flight.Sim.Flight.Systems(Data())[0], new Motion());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = shipClass });
            return sim;
        }

        static void MoveTo(Simulation sim, int ship, float x, float y) => sim.Send(new Command(Commands.MoveTo, ship, new Vec2(x, y)));

        static int Arrivals(Simulation sim, int ship, int ticks, ref int arrivedAt)
        {
            int n = 0;
            for (int t = 0; t < ticks; t++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items)
                    if (e.Type == GD.Features.Flight.Sim.Flight.Arrived && e.Entity == ship) { n++; arrivedAt = sim.Tick; }
            }
            return n;
        }

        [Test]
        public void ATapFliesToTheSpotAndStopsThere()
        {
            var sim = Sim(out var ship);
            MoveTo(sim, ship, 10, 0);
            int at = 0;
            Assert.That(Arrivals(sim, ship, 300, ref at), Is.EqualTo(1), "ship.arrived once");
            ref var b = ref sim.World.Bodies.Get(ship);
            Assert.That((b.Pos - new Vec2(10, 0)).Length, Is.LessThan(0.5f), $"stopped at {b.Pos}");
            Assert.That(b.Vel.Length, Is.LessThan(0.01f), "and stays");
            Assert.That(at, Is.InRange(60, 200), "a 10-cell hop at 5 cells a second takes a few seconds");
        }

        [Test]
        public void TopSpeedIsTheClassSpeed()
        {
            foreach (var (cls, cells) in new[] { ("nano", 5f), ("fast", 10f) })
            {
                var sim = Sim(out var ship, cls);
                MoveTo(sim, ship, 1000, 0);
                float top = 0;
                for (int t = 0; t < 300; t++) { sim.Step(); top = MathF.Max(top, sim.World.Bodies.Get(ship).Vel.Length); }
                Assert.That(top, Is.EqualTo(cells).Within(cells * 0.01f), cls);
            }
        }

        [Test]
        public void TheNoseStartsNorthAndTurnsWhereItFlies()
        {
            var sim = Sim(out var ship);
            sim.Step();
            var flying = Flying(sim, ship);
            Assert.That(flying.Heading, Is.EqualTo(GD.Features.Flight.Sim.Flight.North).Within(1e-6f));
            MoveTo(sim, ship, -20, 0);
            sim.Step(60);
            Assert.That(MathF.Abs(Flying(sim, ship).Heading), Is.EqualTo(MathF.PI).Within(0.05f), "west");
            var south = Sim(out var other);
            MoveTo(south, other, 0, -20);
            south.Step(60);
            Assert.That(Flying(south, other).Heading, Is.EqualTo(-MathF.PI / 2).Within(0.05f), "south");
        }

        [Test]
        public void AHoldSteersTheLastPointWins()
        {
            var sim = Sim(out var ship);
            int at = 0, arrivals = 0;
            for (int t = 0; t < 90; t++)
            {
                MoveTo(sim, ship, 0, 5 + t * 0.2f);   // the pointer keeps ahead of the ship
                arrivals += Arrivals(sim, ship, 1, ref at);
            }
            Assert.That(arrivals, Is.Zero, "no arrival while the point runs ahead");
            Assert.That(Flying(sim, ship).Dest.Y, Is.EqualTo(5 + 89 * 0.2f).Within(1e-4f));
            Assert.That(sim.World.Bodies.Get(ship).Pos.Y, Is.GreaterThan(5f));
        }

        [Test]
        public void OnlyShipsFlyAndOtherCommandsAreIgnored()
        {
            var sim = Sim(out var ship);
            int rock = sim.World.Create();
            sim.World.Bodies.Set(rock, Body.At(new Vec2(3, 3)));
            MoveTo(sim, rock, 10, 10);
            MoveTo(sim, 999, 10, 10);
            sim.Send(new Command("other.verb", ship, new Vec2(10, 10)));
            sim.Step(30);
            Assert.That(sim.World.Bodies.Get(rock).Pos, Is.EqualTo(new Vec2(3, 3)));
            Assert.That(sim.World.Bodies.Get(ship).Pos, Is.EqualTo(Vec2.Zero));
        }

        [Test]
        public void TheDestinationIsInTheHashAndTheState()
        {
            Simulation Go(float x) { var s = Sim(out var id); MoveTo(s, id, x, 0); s.Step(); return s; }
            Assert.That(Go(10).Hash(), Is.Not.EqualTo(Go(11).Hash()));
            var e = Json.Obj();
            Go(10).World.Describe(1, e);
            Assert.That(e["dest"].Items[0].AsFloat(), Is.EqualTo(10f));
            Assert.That(e["heading"].AsFloat(), Is.Not.NaN);
        }

        [Test]
        public void AnUnknownShipClassOrMissingTuningIsAnError()
        {
            var sim = Sim(out _, "zeppelin");
            Assert.Throws<InvalidOperationException>(() => sim.Step());
            Assert.Throws<DataException>(() => GD.Features.Flight.Sim.Flight.Systems(Data(FlightJson.Replace("default", "other"))));
        }

        [TestCase("\"steer\":2.2", "\"steer\":0", "steer: is 0")]
        [TestCase("\"approach\":0.55", "\"approach\":30", "approach: is 30")]
        [TestCase("\"drag\":1.6", "\"drag\":-1", "drag: is -1")]
        [TestCase("\"turn\":5", "\"turn\":31", "turn: is 31")]
        [TestCase("\"arrive\":6", "\"arrive\":-1", "arrive: is -1")]
        [TestCase("\"turnFrom\":8", "\"turnFrom\":-0.5", "turnFrom: is -0.5")]
        public void TuningOutOfRangeIsRefusedNamingTheField(string good, string bad, string message)
        {
            Assert.That(FlightJson, Does.Contain(good));
            var problems = DataSet.Check(new Dictionary<string, string> { ["ships"] = ShipsJson, ["flight"] = FlightJson.Replace(good, bad) },
                new Topic[] { Ships.Topic(), FlightTuning.Topic() });
            Assert.That(problems, Has.Exactly(1).Contains("flight.json").And.Contains(message));
        }

        [Test]
        public void ASteeringBelongsToOneSimulation()
        {
            var steering = GD.Features.Flight.Sim.Flight.Systems(Data())[0];
            _ = new Simulation(1, steering);
            Assert.Throws<InvalidOperationException>(() => _ = new Simulation(2, steering));
        }

        [Test]
        public void FlyingAllocatesNothing()
        {
            var sim = Sim(out var ship);
            MoveTo(sim, ship, 50, 30);
            sim.Step(10);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int t = 0; t < 500; t++) { if (t % 50 == 0) MoveTo(sim, ship, t, -t); sim.Step(); }
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void WrapKeepsAnglesBetweenMinusPiAndPi()
        {
            foreach (var a in new[] { 0f, 3f, -3f, 4f, -4f, 7f, -7f, 100f })
            {
                var w = Steering.Wrap(a);
                Assert.That(w, Is.InRange(-MathF.PI, MathF.PI), a.ToString());
                Assert.That(MathF.Cos(w), Is.EqualTo(MathF.Cos(a)).Within(1e-4f));
            }
        }

        /// <summary>The Flying component, read through the state document's writer (tests see only what is public).</summary>
        static Flying Flying(Simulation sim, int ship)
        {
            var e = Json.Obj();
            sim.World.Describe(ship, e);
            var f = new Flying { Heading = e["heading"].AsFloat() };
            if (e["dest"].Kind == JsonKind.Array) { f.Dest = new Vec2(e["dest"].Items[0].AsFloat(), e["dest"].Items[1].AsFloat()); f.Going = true; }
            return f;
        }
    }
}
