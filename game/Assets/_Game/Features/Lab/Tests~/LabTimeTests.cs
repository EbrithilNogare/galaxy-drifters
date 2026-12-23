using System;
using System.Linq;
using GD.App.Sim;
using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>One call for n ticks is n calls for one tick; the lab in a Sim: its stores, its commands, no allocation, the same hash twice, and a game without it.</summary>
    public class LabTimeTests
    {
        /// <summary>A lab in the middle of everything: a queue of three, an upgrade and a research that finish while time passes (one changes the rates), tanks that fill and tanks that are full, a place and a skill.</summary>
        static LabRoom Rich()
        {
            var room = Room();
            var s = new LabSave { Zone = "frontier" };
            s.Collectors.AddRange(new[] { 3, 2, 2, 0 }); s.Machines.AddRange(new[] { 2, 2, 2, 3 }); s.Gas.AddRange(new[] { 1190, 500, 10, 0 });
            s.Cells = 1; s.Queue.AddRange(new[] { "cell", "parts", "cell" }); s.CraftLeft = 2000;
            s.Upgrade = "hydrogen"; s.UpgradeTo = 4; s.UpgradeLeft = 50000;
            s.Research = "wenna"; s.ResearchLeft = 60000; s.Done.Add("krett");
            room.Load(s);
            room.SkillGas = 15;
            return room;
        }

        [Test]
        public void TheRichLabReallyHasEverythingGoingOn()
        {
            var room = Rich();
            Assert.That((room.QueueCount, room.UpPart, room.ResTopic, room.Place), Is.EqualTo((3, 0, room.Plan.TopicOf("wenna"), room.Plan.PlaceOf("frontier"))));
            Assert.That(room.Gas[1], Is.EqualTo(room.Capacity(1)), "a full tank");
            Assert.That(room.Gas[0], Is.LessThan(room.Capacity(0)), "a tank that fills");
        }

        [Test]
        public void OneCallForNTicksEqualsNCallsForOneTick()
        {
            const int Total = 400_000;
            var once = Rich();
            var ones = Rich();
            var rng = new Rng(7);
            long done = 0;
            while (done < Total)
            {
                var n = Math.Min(Total - done, 1 + (long)(rng.Range(0f, 1f) * (done < 100_000 ? 40_000f : 3000f)));
                once.Advance(n);
                for (long i = 0; i < n; i++) ones.Advance(1);
                done += n;
                Assert.That(once.Hash(0), Is.EqualTo(ones.Hash(0)), "after " + done + " ticks");
            }
            Assert.That(once.DoneCount, Is.GreaterThanOrEqualTo(5), "the three jobs, the upgrade and the research all finished on the way");
            Assert.That(once.Level[0], Is.EqualTo(4), "the upgrade changed the rate on the way");
            Assert.That(once.Gas, Is.EqualTo(ones.Gas));
        }

        [TestCase(1)]
        [TestCase(3599)]
        [TestCase(3600)]
        [TestCase(3601)]
        [TestCase(8 * 108000)]
        public void TheSameHoldsForOneBigStepAtTheEdges(int ticks)
        {
            var a = Rich();
            var b = Rich();
            a.Advance(ticks);
            for (int i = 0; i < ticks; i++) b.Advance(1);
            Assert.That(a.Hash(0), Is.EqualTo(b.Hash(0)));
        }

        [Test]
        public void TheShipGetsItsLabOnTheFirstTickAndCoreHoldsItsCellsAndParts()
        {
            var sim = Game(out var ship);
            var room = RoomOf(sim, ship);
            Assert.That(room, Is.Not.Null);
            Assert.That(sim.World.Find<Cells>().Get(ship), Is.EqualTo(new Cells { Count = 0, Max = 4, Queued = 0 }));
            Assert.That(sim.World.Find<ModuleParts>().Get(ship), Is.EqualTo(new ModuleParts { Count = 0, Max = 99, Queued = 0 }));
            Assert.That(sim.World.Find<Laboratory>().Count, Is.EqualTo(1));
        }

        [Test]
        public void TheStoresAreTheTruthBetweenTicksSoAnotherFeatureMayAddCells()
        {
            var sim = Game(out var ship, lode: 0);
            var room = RoomOf(sim, ship);
            ref var cells = ref sim.World.Find<Cells>().Get(ship);
            cells.Count = 3;   // what a station selling a cell does
            sim.Step();
            Assert.That(room.Cells, Is.EqualTo(3));
            cells.Count = 50;
            sim.Step();
            Assert.That((room.Cells, sim.World.Find<Cells>().Get(ship).Count), Is.EqualTo((4, 4)), "never more than the store holds");
        }

        [Test]
        public void CommandsRunInTheTickAfterTheyAreSentAndQueueTheWorkOfTheShip()
        {
            var sim = Game(out var ship, dry: true);
            sim.Step(30 * 3600 / 2);   // half an hour of hydrogen and helium
            sim.Send(new Command(LabFeature.CraftOf("cell"), ship));
            sim.Step();
            var room = RoomOf(sim, ship);
            Assert.That((room.QueueCount, sim.World.Find<Cells>().Get(ship).Queued), Is.EqualTo((0, 0)), "half an hour gathered 30 hydrogen and 15 helium: not 40");
            Assert.That(room.Message, Is.EqualTo("Not enough hydrogen."));
            sim.Step(30 * 3600 / 2);
            sim.Send(new Command(LabFeature.CraftOf("cell"), ship));
            sim.Step();
            Assert.That((room.QueueCount, sim.World.Find<Cells>().Get(ship).Queued, room.Message), Is.EqualTo((1, 1, (string)null)));
            sim.Step(3600);
            Assert.That(sim.World.Find<Cells>().Get(ship), Is.EqualTo(new Cells { Count = 1, Max = 4, Queued = 0 }), "the cell is Core's, for whoever reads it");
            Assert.That(sim.Events.Count + room.DoneCount, Is.GreaterThan(0));
        }

        [Test]
        public void ACommandForAnotherEntityOrAnotherFeatureIsNotTheLabs()
        {
            var sim = Game(out var ship, dry: true);
            sim.Send(new Command(LabFeature.AwayOf(28800), ship + 100));
            sim.Send(new Command("labs.away:28800", ship));
            sim.Send(new Command("lab.", ship));
            sim.Step();
            Assert.That(RoomOf(sim, ship).Gas[0], Is.LessThan(LabPlan.Unit * 5));
            sim.Send(new Command(LabFeature.AwayOf(28800), ship));
            sim.Step();
            Assert.That(Units(RoomOf(sim, ship), "hydrogen"), Is.EqualTo(480));
        }

        [NonParallelizable] [Test]
        public void ASteadyTickAllocatesNothingEvenWithAQueueAndAnUpgradeRunning()
        {
            var sim = Game(out var ship, rank: 8, lode: 100000);
            var room = RoomOf(sim, ship);
            Fill(room, "hydrogen", 400); Fill(room, "helium", 250);
            sim.Send(new Command(LabFeature.CraftOf("cell"), ship));
            sim.Send(new Command(LabFeature.CraftOf("cell"), ship));
            sim.Send(new Command(LabFeature.UpgradeOf("hydrogen"), ship));
            sim.Send(new Command(LabFeature.BookOf("krett"), ship));
            sim.Send(new Command(LabFeature.StudyOf("krett"), ship));
            sim.Step(60);
            Assert.That((room.QueueCount, room.UpPart, room.ResTopic), Is.EqualTo((2, 0, room.Plan.TopicOf("krett"))));
            var before = GC.GetAllocatedBytesForCurrentThread();
            sim.Step(600);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(2048), "bytes allocated by 600 ticks");
        }

        [Test]
        public void TheSameGameTwiceGivesTheSameHash()
        {
            ulong Run()
            {
                var sim = Game(out var ship, rank: 8, lode: 100000, zone: "badlands");
                Fill(RoomOf(sim, ship), "hydrogen", 100); Fill(RoomOf(sim, ship), "helium", 100);
                foreach (var c in new[] { LabFeature.CraftOf("cell"), LabFeature.CraftOf("cell"), LabFeature.BookOf("krett"), LabFeature.StudyOf("krett"), LabFeature.UpgradeOf("helium"), LabFeature.AwayOf(3 * 3600) })
                    sim.Send(new Command(c, ship));
                sim.Step(5000);
                return sim.Hash();
            }
            Assert.That(Run(), Is.EqualTo(Run()));
        }

        [Test]
        public void TheStateDocumentShowsTheLab()
        {
            var sim = Game(out var ship);
            var entity = GD.Data.Json.Obj();
            sim.World.Describe(ship, entity);
            Assert.That(entity.Need("lab").Need("levels").Need("hydrogen").AsInt(), Is.EqualTo(1));
            Assert.That(entity.Need("cells").Need("max").AsInt(), Is.EqualTo(4));
            Assert.That(entity.Need("zone").AsString(), Is.EqualTo("haven"));
        }

        [Test]
        public void AGameWithoutTheLabStillRunsAndSavesANewLab()
        {
            var data = Repo();
            var features = FeatureList.Systems(data).Where(s => !(s is LabSystem)).ToArray();
            Assert.That(features.Length, Is.GreaterThan(5));
            var sim = new Simulation(1, features);
            var ship = sim.World.Create();
            sim.World.Bodies.Set(ship, Body.At(Vec2.Zero));
            sim.World.Ships.Set(ship, new Ship { Class = "nano" });
            sim.Step(120);
            Assert.That(sim.World.Find<Laboratory>(), Is.Null);
            Assert.That(sim.World.Find<Cells>(), Is.Null, "no lab, no cells: Trade sells none");
            Assert.That(LabFeature.RoomOf(sim.World, ship), Is.Null);
            Assert.That(LabFeature.Export(sim.World, ship, 99).Saved, Is.EqualTo(99));
            Assert.DoesNotThrow(() => LabFeature.Import(Repo(), sim, ship, new LabSave(), 100));
        }

        [Test]
        public void EveryZoneOfTheDataHasAMultiplierAndNoOtherZoneIsInTheLabsData()
        {
            var plan = Plan();
            var zones = GD.App.Sim.Tests.AppSimTests.RepoFiles()["zones"];
            var ids = GD.Data.Json.Parse(zones).Items.Select(z => z.Need("id").AsString()).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.That(plan.PlaceId, Is.EqualTo(ids));
            Assert.That(plan.PlacePercent[plan.Haven], Is.EqualTo(100), "the safe zone is the basic rate");
        }
    }
}
