using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using NUnit.Framework;

namespace GD.Features.Jump.Tests
{
    /// <summary>The jump drive (data/jump.json): arcs of the outer ring toward the neighbours, the charge, its refusals and cancels, the cell spent once, the save. The Sim here is the player, a stand-in for what other features
    /// write into Core (the system's circle, <see cref="Place"/>; the lab's cell store, <see cref="Cells"/>; a hit, an event) and the jump system with two made-up neighbours: the feature knows no other feature.</summary>
    public class JumpTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly JumpTuning T = JumpTuning.Of(Data);
        const float R = 100f;
        static readonly JumpGate[] Two = { new JumpGate("narrows", "The Narrows", 120, 500), new JumpGate("shallows", "The Shallows", 240) };

        /// <summary>Makes Core's stores the other features would (Sol's circle, the lab's cells) and, when told, an event that hits a ship.</summary>
        sealed class Stage : ISystem, IHasStores
        {
            public string Say;
            public int Entity, Other;
            public void AddStores(World world) { world.AddStore<Place>(Place.Hash, Place.State); world.AddStore<Cells>(Cells.Hash, Cells.State); world.AddStore<Wallet>(Wallet.Hash); }
            public void Tick(Simulation sim) { if (Say != null) { sim.Emit(new Event(Say, Entity, Other)); Say = null; } }
        }

        static Simulation Game(out int player, out Stage stage, int cells = 4, SaveData save = null, JumpGate[] gates = null)
        {
            stage = new Stage();
            var systems = new List<ISystem> { stage };
            systems.AddRange(JumpFeature.Systems(Data, gates ?? Two));
            systems.AddRange(JumpFeature.Gift(Data));   // the game puts it after the feature that says the event; here the stage is first, so it is after too
            var sim = new Simulation(1, systems.ToArray());
            player = NewGame.Start(sim, Data, save, 0, false);
            sim.World.Find<Place>().Set(player, new Place { Middle = new Vec2(10f, -5f), Radius = R });
            sim.World.Find<Cells>().Set(player, new Cells { Count = cells, Max = 100 });
            sim.World.Find<Wallet>().Set(player, new Wallet { Lode = 2000 });
            sim.Step(1);
            return sim;
        }

        /// <summary>Puts the ship <paramref name="fraction"/> of the radius from the star, at <paramref name="degrees"/> from east toward north.</summary>
        static void Put(Simulation sim, int player, float degrees, float fraction = 0.9f)
        {
            var a = degrees * System.Math.PI / 180.0;
            sim.World.Bodies.Set(player, Body.At(new Vec2(10f, -5f) + new Vec2((float)System.Math.Cos(a), (float)System.Math.Sin(a)) * (fraction * R)));
        }

        static JumpDrive Drive(Simulation sim, int player) => JumpFeature.StateOf(sim.World, player).Value;

        static void Press(Simulation sim, int player, string type = JumpFeature.Charge) { sim.Send(new Command(type, player)); sim.Step(1); }

        static Simulation Owned(out int player, out Stage stage, int cells = 4)
        {
            var sim = Game(out player, out stage, cells);
            Press(sim, player, JumpFeature.DebugGrant);
            return sim;
        }

        static int Count(List<Event> seen, string type) { var n = 0; foreach (var e in seen) if (e.Type == type) n++; return n; }

        static List<Event> Run(Simulation sim, int ticks)
        {
            var seen = new List<Event>();
            for (int i = 0; i < ticks; i++) { sim.Step(); foreach (var e in sim.Events.Items) seen.Add(e); }
            return seen;
        }

        [Test]
        public void TheDataIsATenSecondChargeInTheOuterFifthArrivingAtNineTenthsWithSixtyDegreeArcs()
        {
            Assert.That((T.ChargeSeconds, T.ChargeTicks, T.RingStart, T.Arrive, T.ArcDegrees), Is.EqualTo((10f, 300, 0.8f, 0.9f, 60f)));
            Assert.That(T.HitEvents, Is.EqualTo(new[] { ShipEvents.Struck, "laser.thrown" }), "Core's hit that is no gun (rim rocks, mines, a shout) and a beam thrown back by a plate");
            Assert.That(T.ShotEvents, Has.Length.EqualTo(1), "the event of a beam that starts on a ship");
            Assert.That(T.Reason(JumpFeature.NoDrive), Is.EqualTo("No jump drive yet. Earth sends none."), "the Map's words for a pilot with no drive");
        }

        [Test]
        public void TwoNeighboursGiveTwoSixtyDegreeArcsCentredOnTheirDirections()
        {
            Assert.That(JumpFeature.Direction(0).X, Is.EqualTo(1f).Within(1e-6f), "0° is east (right on the map)");
            Assert.That(JumpFeature.Direction(60).Y, Is.EqualTo(0.866f).Within(1e-3f), "60° is north of east: the Sim's y is north, as the map's up");
            Assert.That(JumpFeature.Direction(120).X, Is.LessThan(0f));
            Assert.That(new JumpGate("x", "X", -90).Degrees, Is.EqualTo(270f), "kept as 0 to 360");
            Assert.That(JumpFeature.Between(350, 10), Is.EqualTo(-20).Within(1e-9));
            var place = new Place { Middle = new Vec2(10f, -5f), Radius = R };
            Vec2 At(double deg, float f) => place.Middle + new Vec2((float)System.Math.Cos(deg * System.Math.PI / 180), (float)System.Math.Sin(deg * System.Math.PI / 180)) * (f * R);
            Assert.That(JumpFeature.GateAt(T, Two, place, At(120, .9f)), Is.EqualTo(0), "the Narrows' arc is centred on 120°");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(91, .9f)), Is.EqualTo(0), "30° either side");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(149, .99f)), Is.EqualTo(0));
            Assert.That(JumpFeature.GateAt(T, Two, place, At(151, .9f)), Is.EqualTo(-1), "120° of nothing between the arcs");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(240, .85f)), Is.EqualTo(1), "the Shallows' arc on 240°");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(0, .9f)), Is.EqualTo(-1), "no neighbour east: no arc");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(120, .79f)), Is.EqualTo(-1), "the ring starts at 0.8 of the radius");
            Assert.That(JumpFeature.GateAt(T, Two, place, At(120, 1.01f)), Is.EqualTo(-1), "and ends at the rim");
            Assert.That(JumpFeature.GateAt(T, Two, new Place { Middle = place.Middle }, At(120, .9f)), Is.EqualTo(-1), "a system with no circle has no ring");
            var six = new JumpGate[6];
            for (int s = 0; s < 6; s++) six[s] = new JumpGate("n" + s, "N" + s, s * 60);
            for (int deg = 0; deg < 360; deg += 7) if (deg % 60 != 30) Assert.That(JumpFeature.GateAt(T, six, place, At(deg, .9f)), Is.EqualTo((deg + 30) / 60 % 6), "six neighbours fill the ring");
        }

        [Test]
        public void AJumpArrivesInTheArcThatFacesBackAtNineTenthsOfTheRadius()
        {
            var at = JumpFeature.Arrival(T, new Vec2(100f, 50f), 200f, 25);   // left toward 25°: arrives on the same line seen from the other end, 205°
            var back = JumpFeature.Direction(205) * 180f;
            Assert.That((at.X, at.Y), Is.EqualTo((100f + back.X, 50f + back.Y)).Within(1e-3f));
        }

        [Test]
        public void APressIsRefusedWithoutADriveOutsideAnArcAndWithoutACell()
        {
            var sim = Game(out var player, out _);
            Put(sim, player, 120);
            Press(sim, player);
            Assert.That((Drive(sim, player).Notice, Drive(sim, player).Notices, Drive(sim, player).Charging), Is.EqualTo((JumpFeature.NoDrive, 1, false)), "no drive: in the arc, with cells");
            Press(sim, player, JumpFeature.DebugGrant);
            Put(sim, player, 180);
            Press(sim, player);
            Assert.That((Drive(sim, player).Notice, Drive(sim, player).Charging), Is.EqualTo((JumpFeature.NoArc, false)));
            var dry = Owned(out var p2, out _, cells: 0);
            Put(dry, p2, 120);
            Press(dry, p2);
            Assert.That((Drive(dry, p2).Notice, Drive(dry, p2).Charging), Is.EqualTo((JumpFeature.NoCell, false)));
        }

        [Test]
        public void AFullChargeSpendsOneCellOnceAndSaysWhereTo()
        {
            var sim = Owned(out var player, out _);
            Put(sim, player, 240);
            sim.Send(new Command(JumpFeature.Charge, player));
            var seen = Run(sim, T.ChargeTicks - 1);
            Assert.That((Count(seen, JumpFeature.Charging), Count(seen, JumpFeature.Done)), Is.EqualTo((1, 0)), "one tick short of the charge");
            Assert.That(Drive(sim, player).Charge, Is.EqualTo(T.ChargeTicks - 1));
            Assert.That(sim.World.Find<Cells>().Get(player).Count, Is.EqualTo(4), "nothing spent before the end");
            seen = Run(sim, 1);
            var done = seen.Find(e => e.Type == JumpFeature.Done);
            Assert.That(done.Type, Is.EqualTo(JumpFeature.Done), "ten seconds: the jump");
            Assert.That((JumpFeature.TargetOf(sim, done), done.Entity), Is.EqualTo(("shallows", player)));
            Assert.That(sim.World.Find<Cells>().Get(player).Count, Is.EqualTo(3), "one cell");
            seen = Run(sim, T.ChargeTicks * 2);
            Assert.That(Count(seen, JumpFeature.Done), Is.EqualTo(0), "a jump happens once a press");
            Assert.That((sim.World.Find<Cells>().Get(player).Count, Drive(sim, player).Charging, Drive(sim, player).Jumps), Is.EqualTo((3, false, 1)));
            Assert.That(sim.World.Find<Wallet>().Get(player).Free, Is.EqualTo(2000), "this arc asks no toll");
        }

        [TestCase(2000, 500)]
        [TestCase(120, 120)]
        [TestCase(0, 0)]
        public void AnArcWithATollTakesItOnceOrWhatThereIsAndAlwaysJumps(int lode, int paid)
        {
            var sim = Owned(out var player, out _);
            sim.World.Find<Wallet>().Get(player).Lode = lode;
            Put(sim, player, 120);
            Press(sim, player);
            Run(sim, T.ChargeTicks * 2);
            Assert.That((Drive(sim, player).Jumps, Drive(sim, player).Toll, Drive(sim, player).Paid, sim.World.Find<Wallet>().Get(player).Free), Is.EqualTo((1, 500, paid, lode - paid)));
        }

        [TestCase("hit"), TestCase("shot"), TestCase("left"), TestCase("again")]
        public void AChargeIsCancelledByAHitByLeavingTheArcAndByASecondPress(string how)
        {
            var sim = Owned(out var player, out var stage);
            Put(sim, player, 120);
            Press(sim, player);
            Run(sim, 60);
            Assert.That(Drive(sim, player).Charging, Is.True);
            Assert.That(sim.World.Helms.Has(player), Is.True, "the drive holds the helm");
            if (how == "hit") { stage.Say = ShipEvents.Struck; stage.Entity = player; }
            if (how == "shot") { stage.Say = T.ShotEvents[0]; stage.Entity = 99; stage.Other = player; }
            if (how == "left") Put(sim, player, 120, 0.7f);
            if (how == "again") sim.Send(new Command(JumpFeature.Charge, player));
            Run(sim, 1);
            var why = how == "left" ? JumpFeature.LeftArc : how == "again" ? JumpFeature.Stopped : JumpFeature.WasHit;
            Assert.That((Drive(sim, player).Charging, Drive(sim, player).Notice, sim.World.Helms.Has(player)), Is.EqualTo((false, why, false)), "and gives it back at once");
            Run(sim, T.ChargeTicks);
            Assert.That((Drive(sim, player).Jumps, sim.World.Find<Cells>().Get(player).Count), Is.EqualTo((0, 4)), "no jump, no cell spent");
            Assert.That((sim.World.Find<Wallet>().Get(player).Free, Drive(sim, player).Toll), Is.EqualTo((2000, 0)), "and no toll, though this arc asks one");
        }

        [Test]
        public void AHitOnAnotherShipCancelsNothing()
        {
            var sim = Owned(out var player, out var stage);
            Put(sim, player, 120);
            Press(sim, player);
            stage.Say = ShipEvents.Struck; stage.Entity = player + 7;
            Run(sim, 2);
            Assert.That(Drive(sim, player).Charging, Is.True);
        }

        [Test]
        public void AnEventOfTheDataGivesThePilotTheDriveOnceAndOnlyThoseEventsDo()
        {
            var sim = Game(out var player, out var stage);
            Assert.That(T.GiveEvents, Is.Not.Empty, "data/jump.json names who gives the drive");
            stage.Say = "mission.gave:something-else"; stage.Entity = player;
            sim.Step(2);
            Assert.That(JumpFeature.StateOf(sim.World, player), Is.Null, "an event the data does not name gives nothing");
            stage.Say = T.GiveEvents[0]; stage.Entity = player;
            sim.Step(1);
            Assert.That(Drive(sim, player).Owned, Is.True, "owned in the tick of the event");
            Assert.That(GameSave.Capture(sim, player, null, 0).JumpDrive, Is.True);
            stage.Say = T.GiveEvents[0]; stage.Entity = player;
            sim.Step(2);
            Assert.That(Drive(sim, player).Owned, Is.True, "again: still owned");
            stage.Say = T.GiveEvents[0]; stage.Entity = 999;
            Assert.DoesNotThrow(() => sim.Step(1), "an event for nobody");
        }

        [Test]
        public void TheDriveIsSavedWithThePilotAndAGameThatNeverTouchedItKeepsTheSavesField()
        {
            var sim = Owned(out var player, out _);
            Assert.That(GameSave.Capture(sim, player, null, 0).JumpDrive, Is.True);
            var back = Game(out var p2, out _, save: new SaveData { JumpDrive = true });
            Assert.That(Drive(back, p2).Owned, Is.True, "a loaded drive works at once");
            var none = Game(out var p3, out _);
            Assert.That(JumpFeature.StateOf(none.World, p3), Is.Null, "nothing touched: no component");
            Assert.That(GameSave.Capture(none, p3, new SaveData { JumpDrive = true }, 0).JumpDrive, Is.True, "a field this game holds no truth of is carried");
            Assert.That(GameSave.Capture(none, p3, null, 0).JumpDrive, Is.False);
        }

        [Test]
        public void AGameThatNeverTouchesTheDriveHashesAsOneWithoutIt()
        {
            var with = Game(out _, out _);
            var stage = new Stage();
            var bare = new Simulation(1, new ISystem[] { stage });
            var p = NewGame.Start(bare, Data, null, 0, false);
            bare.World.Find<Place>().Set(p, new Place { Middle = new Vec2(10f, -5f), Radius = R });
            bare.World.Find<Cells>().Set(p, new Cells { Count = 4, Max = 100 });
            bare.World.Find<Wallet>().Set(p, new Wallet { Lode = 2000 });
            bare.Step(1);
            with.Step(100); bare.Step(100);
            Assert.That(with.Hash(), Is.EqualTo(bare.Hash()), "old replays and scenarios keep their hashes");
        }

        [Test]
        public void ACourseEndsInTheArcAndKeepsOffTheStar()
        {
            var place = new Place { Middle = new Vec2(10f, -5f), Radius = R };
            foreach (var gate in Two)
                for (var a = 0; a < 360; a += 15)
                    foreach (var r in new[] { .1f, .5f, .9f })
                    {
                        var pos = place.Middle + JumpFeature.Direction(a) * (r * R);
                        var to = JumpFeature.CourseTo(T, gate, place, pos);
                        Assert.That(JumpFeature.GateAt(T, new[] { gate }, place, to), Is.EqualTo(0), $"from {a} degrees, {r}: in the arc");
                        if (r < .3f) continue;   // already beside the star
                        var nearest = float.MaxValue;
                        for (var i = 0; i <= 200; i++) nearest = System.Math.Min(nearest, (pos + (to - pos) * (i / 200f) - place.Middle).Length);
                        Assert.That(nearest, Is.GreaterThan(.1f * R), $"from {a} degrees, {r}: not through the star");
                    }
        }

        [Test]
        public void TheMapSaysWhyAJumpCannotBeMade()
        {
            var sim = Game(out var player, out _);
            string Why(Simulation g, int p, string to = "narrows") => JumpFeature.Of(g).WhyNot(g.World, p, to);
            Assert.That(Why(sim, player), Is.EqualTo(T.NoDrive));
            Assert.That(Why(Owned(out var p1, out _), p1), Is.Null);
            Assert.That(Why(Owned(out var p2, out _), p2, "fence"), Is.EqualTo(T.Uncharted));
            Assert.That(Why(Owned(out var p3, out _, 0), p3), Is.EqualTo(T.NoCell), "said before the long flight to the arc");
        }
    }
}
