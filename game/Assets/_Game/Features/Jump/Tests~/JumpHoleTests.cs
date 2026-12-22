using System.Collections.Generic;
using GD.App.Sim;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Data;
using GD.Features.Jump.Sim;
using NUnit.Framework;

namespace GD.Features.Jump.Tests
{
    /// <summary>Crossing a black hole (data/jump.json: crossSeconds, crossEvents, lossEvents): a pilot who was given the crossing and flies into the hole is carried for ten seconds that nothing stops, one cell is spent and <see cref="JumpFeature.Done"/>
    /// names where to; a pilot without it is refused once; nobody but the player's ship crosses. The Sim is the player and a stand-in for what other features write into Core, as JumpTests has it.</summary>
    public class JumpHoleTests
    {
        static readonly DataSet Data = AppSimTests.RepoData();
        static readonly JumpTuning T = JumpTuning.Of(Data);
        static readonly Vec2 Middle = new Vec2(10f, -5f);
        static readonly JumpHole Hole = new JumpHole(Middle, 15f, "kilns", "The Kilns");
        static readonly JumpGate[] Gates = { new JumpGate("fence", "The Fence", 120) };

        sealed class Stage : ISystem, IHasStores
        {
            public string Say;
            public int Entity;
            public void AddStores(World world) { world.AddStore<Place>(Place.Hash, Place.State); world.AddStore<Cells>(Cells.Hash, Cells.State); }
            public void Tick(Simulation sim) { if (Say != null) { sim.Emit(new Event(Say, Entity)); Say = null; } }
        }

        static Simulation Game(out int player, out Stage stage, int cells = 3, bool crossing = true)
        {
            stage = new Stage();
            var systems = new List<ISystem> { stage };
            systems.AddRange(JumpFeature.Systems(Data, Gates, null, Hole, new JumpFar("drain", "sol", id => id)));
            systems.AddRange(JumpFeature.Gift(Data));
            var sim = new Simulation(1, systems.ToArray());
            player = NewGame.Start(sim, Data, null, 0, false);
            sim.World.Find<Place>().Set(player, new Place { Middle = Middle, Radius = 100f });
            sim.World.Find<Cells>().Set(player, new Cells { Count = cells, Max = 100 });
            Put(sim, player, 60f);
            if (crossing) { stage.Say = T.CrossEvents[0]; stage.Entity = player; }
            sim.Step(3);
            return sim;
        }

        static void Put(Simulation sim, int player, float dx) => sim.World.Bodies.Set(player, Body.At(Middle + new Vec2(dx, 0f)));
        static void Confirm(Simulation sim, int player) => sim.Send(new Command(JumpFeature.Confirm, player));
        static JumpDrive Drive(Simulation sim, int player) => JumpFeature.StateOf(sim.World, player).Value;
        static int CellsOf(Simulation sim, int player) => sim.World.Find<Cells>().Get(player).Count;

        /// <summary>Steps until a jump.done, at most <paramref name="most"/> ticks; the ticks it took (-1: none) and the event.</summary>
        static int UntilDone(Simulation sim, int most, out Event done)
        {
            done = default;
            for (int i = 1; i <= most; i++)
            {
                sim.Step();
                foreach (var e in sim.Events.Items) if (e.Type == JumpFeature.Done) { done = e; return i; }
            }
            return -1;
        }

        [Test]
        public void ADataEventGivesTheCrossingAndNotTheDriveAndTheOtherWayRound()
        {
            var sim = Game(out var p, out var stage);
            Assert.That(T.CrossEvents, Is.Not.Empty, "data/jump.json names who gives the crossing");
            Assert.That((Drive(sim, p).Crosses, Drive(sim, p).Owned), Is.EqualTo((true, false)), "the crossing is no drive");
            stage.Say = T.GiveEvents[0]; stage.Entity = p;
            sim.Step(1);
            Assert.That((Drive(sim, p).Crosses, Drive(sim, p).Owned), Is.EqualTo((true, true)), "the drive comes on its own event");
            Assert.That(GameSave.Capture(sim, p, null, 0).JumpDrive, Is.True);
        }

        [Test]
        public void FlyingIntoTheHoleCrossesInTenSecondsAndSpendsOneCell()
        {
            var sim = Game(out var p, out _);
            Assert.That(CellsOf(sim, p), Is.EqualTo(3));
            Put(sim, p, 14f);   // inside the radius of 15
            Confirm(sim, p);
            var ticks = UntilDone(sim, 400, out var done);
            Assert.That(ticks, Is.EqualTo(T.CrossTicks), "ten seconds, tick for tick");
            Assert.That(T.CrossTicks, Is.EqualTo(10 * Simulation.TickRate));
            Assert.That((done.Entity, (int)done.Value), Is.EqualTo((p, JumpFeature.Hole)));
            Assert.That(JumpFeature.TargetOf(sim, done), Is.EqualTo("kilns"));
            Assert.That(CellsOf(sim, p), Is.EqualTo(2), "one cell, as a jump");
            Assert.That((Drive(sim, p).Charging, Drive(sim, p).Holing, Drive(sim, p).Jumps), Is.EqualTo((false, false, 1)));
        }

        [Test]
        public void ThePilotWhoseJumpsAreFreeCrossesWithNoCell()
        {
            var sim = Game(out var p, out _, cells: 0);
            sim.World.Perks.Set(p, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.FreeJumps });
            Put(sim, p, 14f);
            sim.Step(1);
            Assert.That(Drive(sim, p).Asking, Is.True, "the hole asks");
            Confirm(sim, p);
            Assert.That((UntilDone(sim, 400, out _), CellsOf(sim, p)), Is.EqualTo((T.CrossTicks, 0)));
        }

        [Test]
        public void ALostShipDoesNotGoOnWithItsJumpToEarth()
        {
            var sim = Game(out var p, out var stage);
            sim.World.Find<JumpDrive>().Get(p).Owned = true;
            sim.World.Perks.Set(p, new Perks { Percent = new int[Perks.Ids().Length], Big = 1 << (int)BigPerk.EarthJump });
            sim.Send(new Command(JumpFeature.Earth, p));
            sim.Step(20);
            Assert.That(Drive(sim, p).Far, Is.True);
            stage.Say = T.LossEvents[0]; stage.Entity = p;
            Assert.That(UntilDone(sim, 400, out _), Is.EqualTo(-1));
            Assert.That((Drive(sim, p).Charging, Drive(sim, p).Far, CellsOf(sim, p)), Is.EqualTo((false, false, 3)));
        }

        [Test]
        public void JustOutsideTheHoleNothingHappensAndTheEdgeCounts()
        {
            var sim = Game(out var p, out _);
            Put(sim, p, 15.5f);
            sim.Step(30);
            Assert.That(JumpFeature.StateOf(sim.World, p).Value.Charging, Is.False);
            Put(sim, p, 15f);
            Confirm(sim, p);
            sim.Step(1);
            Assert.That(Drive(sim, p).Charging, Is.True, "inside at exactly the radius");
        }

        [Test]
        public void NothingStopsACrossingNoHitNoPressNoFlyingOutButTheLossOfTheShip()
        {
            var sim = Game(out var p, out var stage);
            Put(sim, p, 0f);
            Confirm(sim, p);
            sim.Step(20);
            Assert.That(Drive(sim, p).Charging, Is.True);
            sim.Send(new Command(JumpFeature.Charge, p));
            stage.Say = T.HitEvents[0]; stage.Entity = p;
            sim.Step(1);
            Put(sim, p, 80f);   // out of the hole and out of every arc
            sim.Step(20);
            Assert.That((Drive(sim, p).Charging, Drive(sim, p).Notices), Is.EqualTo((true, 0)), "a hit, a second press and leaving cancel nothing and say nothing");
            var ticks = UntilDone(sim, 400, out _);
            Assert.That(ticks, Is.EqualTo(T.CrossTicks - 41), "it ran on to its end");
            Assert.That(CellsOf(sim, p), Is.EqualTo(2));

            var lost = Game(out var q, out var s2);
            Put(lost, q, 0f);
            Confirm(lost, q);
            lost.Step(20);
            s2.Say = T.LossEvents[0]; s2.Entity = q;
            Assert.That(UntilDone(lost, 400, out _), Is.EqualTo(-1), "a ship lost in the tunnel does not arrive");
            Assert.That((Drive(lost, q).Charging, Drive(lost, q).Holing, CellsOf(lost, q)), Is.EqualTo((false, false, 3)), "and spends no cell");
        }

        [Test]
        public void TheHoleAsksOncePerApproachInItsWarningRingAndNotNowArmsNothing()
        {
            var sim = Game(out var p, out _);
            Put(sim, p, T.WarnFactor * 15f + 1f);
            sim.Step(3);
            Assert.That(Drive(sim, p).Asking, Is.False, "outside the ring: no question");
            Put(sim, p, 30f);
            sim.Step(1);
            Assert.That((Drive(sim, p).Asking, Drive(sim, p).Armed), Is.EqualTo((true, false)), "in the ring: asked");
            sim.Send(new Command(JumpFeature.NotNow, p));
            sim.Step(5);
            Assert.That((Drive(sim, p).Asking, Drive(sim, p).Armed), Is.EqualTo((false, false)), "Not now closes it and it does not come back");
            Put(sim, p, 14f);
            Assert.That(UntilDone(sim, 300, out _), Is.EqualTo(-1), "not armed: the hole never crosses");
            var d = Drive(sim, p);
            Assert.That((d.Charging, d.Asking, d.Armed, d.Notices, d.Notice), Is.EqualTo((false, true, false, 1, JumpFeature.NoConfirm)), "one notice and, in the hole, one more question");
            sim.Send(new Command(JumpFeature.NotNow, p));
            Assert.That(UntilDone(sim, 300, out _), Is.EqualTo(-1), "Not now again arms nothing");
            Assert.That((Drive(sim, p).Asking, Drive(sim, p).Armed, Drive(sim, p).Notices), Is.EqualTo((false, false, 1)));
            Assert.That(CellsOf(sim, p), Is.EqualTo(3));
            Put(sim, p, 60f); sim.Step(2);
            Put(sim, p, 30f); sim.Step(1);
            Assert.That(Drive(sim, p).Asking, Is.True, "a new approach asks again");
        }

        [Test]
        public void CrossArmsTheCrossingForThisApproachAndLeavingTheRingTakesItBack()
        {
            var sim = Game(out var p, out _);
            Put(sim, p, 30f);
            sim.Step(1);
            Confirm(sim, p);
            sim.Step(1);
            Assert.That((Drive(sim, p).Asking, Drive(sim, p).Armed, Drive(sim, p).Charging), Is.EqualTo((false, true, false)), "armed, not yet in the hole");
            Put(sim, p, 14f);
            var ticks = UntilDone(sim, 400, out _);
            Assert.That((ticks, CellsOf(sim, p), Drive(sim, p).Armed), Is.EqualTo((T.CrossTicks, 2, false)), "the crossing as before, one cell, the arm used up");

            var back = Game(out var q, out _);
            Put(back, q, 30f); back.Step(1);
            Confirm(back, q); back.Step(1);
            Put(back, q, 60f); back.Step(1);
            Assert.That((Drive(back, q).Armed, Drive(back, q).Asked), Is.EqualTo((false, false)), "out of the ring: no arm left");
            Put(back, q, 14f);
            Assert.That(UntilDone(back, 300, out _), Is.EqualTo(-1), "a new approach needs a new answer");
            Assert.That(Drive(back, q).Notice, Is.EqualTo(JumpFeature.NoConfirm));
        }

        [Test]
        public void NoQuestionWithoutTheCrossingOrACellAndAnAnswerOutsideTheRingArmsNothing()
        {
            var sim = Game(out var p, out _, crossing: false);
            Put(sim, p, 30f);
            sim.Step(5);
            Confirm(sim, p);
            sim.Step(1);
            Assert.That(Drive(sim, p).Asking || Drive(sim, p).Armed, Is.False, "no crossing: no question, no arm");
            var empty = Game(out var q, out _, cells: 0);
            Put(empty, q, 30f);
            empty.Step(5);
            Confirm(empty, q);
            empty.Step(1);
            Assert.That(Drive(empty, q).Asking || Drive(empty, q).Armed, Is.False, "no cell: no question, no arm");
            var far = Game(out var r, out _);
            Put(far, r, 80f);
            Confirm(far, r);
            far.Step(2);
            Assert.That(Drive(far, r).Armed, Is.False, "far from the hole an answer arms nothing");
        }

        [Test]
        public void WithoutTheCrossingTheHoleRefusesOnceAWayInAndNeverCrosses()
        {
            var sim = Game(out var p, out _, crossing: false);
            Put(sim, p, 3f);
            Assert.That(UntilDone(sim, 400, out _), Is.EqualTo(-1), "never");
            var d = Drive(sim, p);
            Assert.That((d.Charging, d.Notices, d.Notice), Is.EqualTo((false, 1, JumpFeature.NoCrossing)), "one notice, not one a tick");
            Assert.That(T.Reason(JumpFeature.NoCrossing), Is.Not.Empty);
            Assert.That(CellsOf(sim, p), Is.EqualTo(3));
            Put(sim, p, 60f); sim.Step(2); Put(sim, p, 3f); sim.Step(2);
            Assert.That(Drive(sim, p).Notices, Is.EqualTo(2), "a new way in is a new notice");
            Assert.That(GameSave.Capture(sim, p, null, 0).JumpDrive, Is.False, "the drive is another thing");
        }

        [Test]
        public void WithTheCrossingButNoCellItRefusesLikeAJumpAndNeverBegins()
        {
            var sim = Game(out var p, out _, cells: 0);
            Put(sim, p, 1f);
            Assert.That(UntilDone(sim, 300, out _), Is.EqualTo(-1));
            var d = Drive(sim, p);
            Assert.That((d.Charging, d.Notices, d.Notice), Is.EqualTo((false, 1, JumpFeature.NoCell)));
            Assert.That(T.Reason(JumpFeature.NoCell), Is.EqualTo(T.NoCell), "the words of a jump with no cell");
        }

        [Test]
        public void ASystemWithoutAHoleHasNoCrossingAndAShipThereIsLeftAlone()
        {
            var stage = new Stage();
            var systems = new List<ISystem> { stage };
            systems.AddRange(JumpFeature.Systems(Data, Gates));
            var sim = new Simulation(1, systems.ToArray());
            var p = NewGame.Start(sim, Data, null, 0, false);
            sim.World.Find<Place>().Set(p, new Place { Middle = Middle, Radius = 100f });
            sim.World.Bodies.Set(p, Body.At(Middle));
            sim.Step(10);
            Assert.That(JumpFeature.StateOf(sim.World, p), Is.Null, "nothing touched the drive");
        }
    }
}
