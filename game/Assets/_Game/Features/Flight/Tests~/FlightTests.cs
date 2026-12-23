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
        // Two ship classes with one engine slot each, the standard engine (a thrust of 400 at M1) and the tuning of data/flight.json. A class has no speed of its own: the speed is thrust over mass,
        // 400 ÷ 4 = 100 px a second (5 cells) for the Nano and 400 ÷ 2 = 200 px (10 cells) for the Fast.
        const string ShipsJson = "[" +
            "{\"id\":\"nano\",\"name\":\"Nano\",\"size\":\"Small\",\"role\":\"Starter\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3,\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"mass\":4,\"length\":6.6}," +
            "{\"id\":\"fast\",\"name\":\"Fast\",\"size\":\"Max\",\"role\":\"Speed\",\"level\":1,\"price\":0,\"floors\":1,\"w\":1,\"h\":3,\"engines\":1,\"outer\":1,\"hull\":100,\"cargo\":200,\"mass\":2,\"length\":6.6}]";
        const string FlightJson = "[{\"id\":\"default\",\"steer\":2.2,\"approach\":0.55,\"drag\":1.6,\"arrive\":6,\"turn\":5,\"turnFrom\":8,\"keysReach\":300,\"noticeSeconds\":3}]";

        const string ModulesJson = "[{\"id\":\"thruster\",\"name\":\"Thruster\",\"model\":\"thruster\",\"cat\":\"engine\",\"slot\":\"engine\",\"price\":300,\"use\":2,\"out\":{\"thrust\":400},\"needs\":{},\"note\":\"Speed.\"}]";
        const string MarksJson = "[{\"id\":1,\"name\":\"M1\",\"level\":1,\"size\":[1,1],\"grow\":1,\"mult\":1,\"price\":1,\"color\":\"#a9b3c4\"}]";

        static Dictionary<string, string> Files(string flight) => new Dictionary<string, string> { ["ships"] = ShipsJson, ["flight"] = flight, ["modules"] = ModulesJson, ["marks"] = MarksJson };
        static readonly Topic[] Known = { Ships.Topic(), FlightTuning.Topic(), ModuleKind.Topic(), Mark.Topic() };

        static DataSet Data(string flight = FlightJson) => DataSet.Load(Files(flight), Known);

        internal static Simulation Sim(out int ship, string shipClass = "nano")
        {
            var sim = new Simulation(1, GD.Features.Flight.Sim.Flight.Systems(Data())[0], new Motion());
            ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = shipClass });
            return sim;
        }

        internal static void MoveTo(Simulation sim, int ship, float x, float y) => sim.Send(new Command(Commands.MoveTo, ship, new Vec2(x, y)));

        internal static int Arrivals(Simulation sim, int ship, int ticks, ref int arrivedAt)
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
        public void ATargetOutsideTheSystemsCircleIsFlownToNotClamped()
        {
            var sim = Sim(out var ship);
            sim.World.AddStore<Place>(Place.Hash, Place.State).Set(ship, new Place { Middle = new Vec2(10, 0), Radius = 50 });   // Core's Place: the feature that lays out the system writes it (Sol); the rim is a soft border (Features/Rim), flight has no wall
            var flying = sim.World.Find<Flying>();
            MoveTo(sim, ship, 20, 5);
            sim.Step();
            Assert.That(flying.Get(ship).Dest, Is.EqualTo(new Vec2(20, 5)), "inside: the spot itself");
            MoveTo(sim, ship, 210, 0);
            sim.Step();
            Assert.That(flying.Get(ship).Dest, Is.EqualTo(new Vec2(210, 0)), "outside: the spot itself too");
            sim.Step(60 * 30);
            Assert.That((sim.World.Bodies.Get(ship).Pos - new Vec2(10, 0)).Length, Is.GreaterThan(150f), "the ship flew past the rim");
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
            Assert.That(flying.Heading, Is.EqualTo(Heading.North).Within(1e-6f));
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
            var problems = DataSet.Check(Files(FlightJson.Replace(good, bad)), Known);
            Assert.That(problems, Has.Exactly(1).Contains("flight.json").And.Contains(message));
        }

        [Test]
        public void ASteeringBelongsToOneSimulation()
        {
            var steering = GD.Features.Flight.Sim.Flight.Systems(Data())[0];
            _ = new Simulation(1, steering);
            Assert.Throws<InvalidOperationException>(() => _ = new Simulation(2, steering));
        }

        [NonParallelizable] [Test]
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
                var w = Heading.Wrap(a);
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

        // ---- the keyboard (WASD): KeySteer turns keys into the same move command a tap sends

        static FlightTuning Tuning() { foreach (var t in Data().Get(FlightTuning.Topic())) return t; return null; }

        [Test]
        public void KeysMakeScreenDirectionsAndDiagonalsAreNotFaster()
        {
            Assert.That(KeySteer.Direction(0, 1), Is.EqualTo(new Vec2(0, 1)), "W: up the screen");
            Assert.That(KeySteer.Direction(-1, 0), Is.EqualTo(new Vec2(-1, 0)), "A: left");
            Assert.That(KeySteer.Direction(0, -1), Is.EqualTo(new Vec2(0, -1)), "S: down");
            Assert.That(KeySteer.Direction(1, 0), Is.EqualTo(new Vec2(1, 0)), "D: right");
            var d = KeySteer.Direction(1, 1);
            Assert.That(d.Length, Is.EqualTo(1f).Within(1e-5f), "W and D together: as fast as one key");
            Assert.That(d.X, Is.EqualTo(d.Y).Within(1e-6f));
            Assert.That(KeySteer.Direction(1, -1).Y, Is.LessThan(0f));
            Assert.That(KeySteer.Direction(0, 0), Is.EqualTo(Vec2.Zero));
            Assert.That(KeySteer.Direction(0, 0).Length, Is.Zero);
            Assert.That(KeySteer.Direction(1, 0) + KeySteer.Direction(-1, 0), Is.EqualTo(Vec2.Zero), "sanity");
        }

        [Test]
        public void KeysSendAMoveOnlyWhenSomethingChangesAndOnceOnRelease()
        {
            var keys = new KeySteer(Tuning());
            Assert.That(keys.Step(0, 0, Vec2.Zero, Vec2.Zero, out _), Is.False, "no key, nothing sent");
            Assert.That(keys.Step(0, 1, Vec2.Zero, Vec2.Zero, out var p), Is.True, "W goes");
            Assert.That(p, Is.EqualTo(new Vec2(0, 300)), "300 cells up the screen");
            Assert.That(keys.Step(0, 1, new Vec2(0, 5), new Vec2(0, 5), out _), Is.False, "held: nothing new");
            Assert.That(keys.Step(1, 1, new Vec2(0, 5), new Vec2(0, 5), out p), Is.True, "a second key changes the direction");
            Assert.That((p - new Vec2(0, 5)).Length, Is.EqualTo(300f).Within(1e-3f));
            Assert.That(keys.Step(1, 1, new Vec2(100, 105), new Vec2(5, 5), out p), Is.True, "the point is renewed when the ship has come a third of the way");
            Assert.That(keys.Step(0, 0, new Vec2(100, 105), new Vec2(5, 5), out p), Is.True, "all keys up: one brake command");
            Assert.That(keys.Active, Is.False);
            Assert.That(keys.Step(0, 0, new Vec2(100, 105), new Vec2(5, 5), out _), Is.False, "and nothing more");
        }

        [Test]
        public void KeysFlyTheShipNorthAtFullSpeedThenItBrakesWhereThePointToMoveWould()
        {
            var sim = Sim(out var ship);
            var keys = new KeySteer(Tuning());
            float top = 0;
            for (int t = 0; t < 120; t++)
            {
                ref var b = ref sim.World.Bodies.Get(ship);
                if (keys.Step(0, 1, b.Pos, b.Vel, out var p)) sim.Send(new Command(Commands.MoveTo, ship, p));
                sim.Step();
                top = MathF.Max(top, sim.World.Bodies.Get(ship).Vel.Length);
            }
            Assert.That(top, Is.EqualTo(5f).Within(.05f), "the nano's top speed, 5 cells a second");
            Assert.That(sim.World.Bodies.Get(ship).Pos.Y, Is.GreaterThan(10f));
            Assert.That(MathF.Abs(sim.World.Bodies.Get(ship).Pos.X), Is.LessThan(1e-3f), "straight up the screen");
            Assert.That(Flying(sim, ship).Heading, Is.EqualTo(Heading.North).Within(.05f), "the nose up");

            var before = sim.World.Bodies.Get(ship).Pos;
            var speed = sim.World.Bodies.Get(ship).Vel.Length;
            ref var now = ref sim.World.Bodies.Get(ship);
            Assert.That(keys.Step(0, 0, now.Pos, now.Vel, out var brake), Is.True);
            sim.Send(new Command(Commands.MoveTo, ship, brake));
            sim.Step(300);
            var after = sim.World.Bodies.Get(ship);
            Assert.That(after.Vel.Length, Is.LessThan(.01f), "stopped");
            Assert.That(after.Pos.Y - before.Y, Is.InRange(0f, speed / .55f * 1.3f), "it coasted on a little and never turned back");
            Assert.That(after.Pos.Y, Is.GreaterThan(before.Y - .01f));
        }

        [Test]
        public void AKeyCancelsATapsTarget()
        {
            var sim = Sim(out var ship);
            var keys = new KeySteer(Tuning());
            MoveTo(sim, ship, 200, 0);   // a tap far to the east
            sim.Step(30);
            ref var b = ref sim.World.Bodies.Get(ship);
            Assert.That(keys.Step(-1, 0, b.Pos, b.Vel, out var p), Is.True, "A pressed");
            sim.Send(new Command(Commands.MoveTo, ship, p));
            sim.Step(120);
            Assert.That(sim.World.Bodies.Get(ship).Vel.X, Is.LessThan(0f), "now flying west, the tap's target is gone");
            Assert.That(Flying(sim, ship).Dest.X, Is.LessThan(0f));
        }
    }
}
