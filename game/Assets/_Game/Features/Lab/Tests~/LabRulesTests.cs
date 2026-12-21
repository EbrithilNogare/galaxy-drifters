using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>The lab's rules on a lab on its own: what the collectors gather, the places and research that change it, the crafter and its queue, the refusals. Numbers are those of data/lab*.json.</summary>
    public class LabRulesTests
    {
        [Test]
        public void ANewLabHasHydrogenAndHeliumAtLevelOneAndTheMachinesAtOne()
        {
            var room = Room();
            Assert.That(room.Plan.GasId, Is.EqualTo(new[] { "hydrogen", "helium", "neon", "xenon" }));
            Assert.That(room.Level, Is.EqualTo(new[] { 1, 1, 0, 0, 1, 1, 1, 1 }), "neon and xenon wait for the player's level");
            Assert.That((room.Slots, room.CellCapacity, room.Cells, room.Parts, room.QueueCount), Is.EqualTo((3, 4, 0, 0, 0)));
        }

        [Test]
        public void ANewLabHoldsTheStartGasOfEachOpenCollectorAndAShutOneNothingAndCanQueueAFuelCellAtOnce()
        {
            var room = Room();
            var plan = room.Plan;
            Assert.That(plan.StartGas[plan.PartOf("hydrogen")], Is.GreaterThan(0), "the data gives the first job its gas");
            foreach (var gas in new[] { "hydrogen", "helium" }) Assert.That(Units(room, gas), Is.EqualTo(plan.StartGas[plan.PartOf(gas)]), gas);
            Assert.That(room.Gas[plan.PartOf("neon")], Is.EqualTo(0L), "a shut collector holds nothing");
            Assert.That(room.Gas[plan.PartOf("xenon")], Is.EqualTo(0L));
            Assert.That(Run(room, "lab.craft:cell"), Is.Null, "a fuel cell can be queued at once");
            Assert.That(room.QueueCount, Is.EqualTo(1));
        }

        [Test]
        public void AnHourOfCollectingIsExactlyTheRateAndATankStopsAtItsSize()
        {
            var room = Dry();
            room.Advance(Hour);
            Assert.That((room.Gas[0], room.Gas[1], room.Gas[2]), Is.EqualTo((60 * LabPlan.Unit, 30 * LabPlan.Unit, 0L)), "hydrogen 60 an hour, helium 30, a closed collector nothing");
            room.Advance(Hour * 20);
            Assert.That((Units(room, "hydrogen"), Units(room, "helium")), Is.EqualTo((500, 300)), "the tanks of level 1");
            Assert.That(room.Gas[0], Is.EqualTo(500 * LabPlan.Unit), "full is exactly full");
            room.Advance(1);
            Assert.That(room.Gas[0], Is.EqualTo(500 * LabPlan.Unit));
        }

        [TestCase(1, 60, 500)]
        [TestCase(2, 90, 800)]
        [TestCase(3, 130, 1200)]
        [TestCase(4, 180, 1800)]
        [TestCase(5, 240, 2500)]
        public void EveryLevelOfAHydrogenCollectorGathersItsRateAndHoldsItsTank(int level, int rate, int tank)
        {
            var room = Dry();
            room.Level[0] = level;
            room.Advance(Hour);
            Assert.That(Units(room, "hydrogen"), Is.EqualTo(rate));
            room.Advance(Hour * 30);
            Assert.That(Units(room, "hydrogen"), Is.EqualTo(tank));
        }

        [Test]
        public void TheZoneMultipliesTheRateAndTheResearchBonusAddsToIt()
        {
            var room = Dry();
            room.Place = room.Plan.PlaceOf("frontier");
            room.Advance(Hour);
            Assert.That(room.Gas[0], Is.EqualTo(72 * LabPlan.Unit), "Frontier x1.2");
            room = Dry();
            room.Place = room.Plan.PlaceOf("badlands"); room.GatherPercent = 15;
            room.Advance(Hour);
            Assert.That(room.Gas[0], Is.EqualTo(111_780_000_000L), "60 x 1.5 x 1.15 = 103.5 units, exactly");
            Assert.That(room.Plan.PlaceOf("void"), Is.Not.EqualTo(room.Plan.Haven));
            Assert.That(room.Plan.PlaceOf("somewhere else"), Is.EqualTo(room.Plan.Haven), "an unknown place counts as the safe one");
            Assert.That(room.Plan.PlaceOf(null), Is.EqualTo(room.Plan.Haven));
        }

        [Test]
        public void TheCrafterAndTheDeskTakeTheirLevelsTimeFactor()
        {
            Assert.That(LabPlan.Ticks(2, 85, 1), Is.EqualTo(3600), "a cell: 2 minutes");
            Assert.That(LabPlan.Ticks(2, 85, 2), Is.EqualTo(3060));
            Assert.That(LabPlan.Ticks(2, 85, 3), Is.EqualTo(2601));
            Assert.That(LabPlan.Ticks(20, 85, 5), Is.EqualTo(18792), "36000 x 0.85^4 = 18792.2");
            Assert.That(LabPlan.Ticks(120, 80, 3), Is.EqualTo(138240), "faster1 at desk level 3: 216000 x 0.64");
            Assert.That(LabPlan.Ticks(1, 1, 9), Is.EqualTo(1), "never under one tick");
            var room = Room();
            room.Level[room.Plan.PartOf("crafter")] = 2;
            Fill(room, "hydrogen", 100); Fill(room, "helium", 100);
            Run(room, "lab.craft:cell");
            Assert.That(room.CraftLeft, Is.EqualTo(3060));
            room.Level[room.Plan.PartOf("desk")] = 2;
            room.Owned[room.Plan.TopicOf("faster1")] = false;
            Run(room, "lab.study:faster1");
            Assert.That(room.ResLeft, Is.EqualTo(172800), "faster1 is 120 minutes, x0.8 at desk level 2");
        }

        [Test]
        public void AJobCostsItsGasWhenQueuedAndGivesItBackWhenTakenOut()
        {
            var room = Room();
            Fill(room, "hydrogen", 100); Fill(room, "helium", 30);
            Assert.That(Run(room, "lab.craft:cell"), Is.Null);
            Assert.That((Units(room, "hydrogen"), Units(room, "helium"), room.QueueCount, room.CraftLeft), Is.EqualTo((60, 20, 1, 3600)), "40 hydrogen and 10 helium, and it starts at once");
            Run(room, "lab.craft:cell");
            Assert.That((Units(room, "hydrogen"), Units(room, "helium"), room.QueueCount), Is.EqualTo((20, 10, 2)));
            Assert.That(Run(room, "lab.unqueue:1"), Is.Null);
            Assert.That((room.Gas[0], room.Gas[1], room.QueueCount), Is.EqualTo((60 * LabPlan.Unit, 20 * LabPlan.Unit, 1)), "all of it back");
            Run(room, "lab.unqueue:0");
            Assert.That((room.Gas[0], room.Gas[1], room.QueueCount, room.CraftLeft), Is.EqualTo((100 * LabPlan.Unit, 30 * LabPlan.Unit, 0, 0)));
        }

        [Test]
        public void TakingOutTheCraftingJobStartsTheNextOne()
        {
            var room = Room();
            Fill(room, "hydrogen", 200); Fill(room, "helium", 200);
            Run(room, "lab.craft:cell"); Run(room, "lab.craft:cell");
            room.Advance(1000);
            Assert.That(room.CraftLeft, Is.EqualTo(2600));
            Run(room, "lab.unqueue:0");
            Assert.That((room.QueueCount, room.CraftLeft), Is.EqualTo((1, 3600)), "the next job starts from the beginning");
            room.Advance(3600);
            Assert.That((room.Cells, room.QueueCount, room.Done, room.DoneCount), Is.EqualTo((1, 0, "Fuel cell crafted.", 1)));
        }

        [Test]
        public void TheQueueHoldsThreeJobsAndOneMorePerRackLevelAndTheStoreOnlyWhatItHolds()
        {
            var room = Room();
            Fill(room, "hydrogen", 500); Fill(room, "helium", 300);
            Run(room, "lab.craft:cell"); Run(room, "lab.craft:cell"); Run(room, "lab.craft:cell");
            Assert.That(Run(room, "lab.craft:cell"), Is.EqualTo("The queue is full."), "3 slots, the crafting one counts");
            room.Level[room.Plan.PartOf("rack")] = 2;
            Assert.That(Run(room, "lab.craft:cell"), Is.Null, "rack level 2: 4 slots");
            room.Level[room.Plan.PartOf("rack")] = 5;
            Assert.That(room.Slots, Is.EqualTo(7));
            Assert.That(Run(room, "lab.craft:cell"), Is.EqualTo("The cell store is full."), "4 cells in the queue fill a store of 4");
            room.Level[room.Plan.PartOf("store")] = 2;
            Assert.That(Run(room, "lab.craft:cell"), Is.Null, "a store of 10 has room");
            room.Cells = 5;
            Assert.That(Run(room, "lab.craft:cell"), Is.EqualTo("The cell store is full."), "5 in the store and 5 queued make 10");
        }

        [Test]
        public void ACellThatFindsTheStoreFullIsNotMadeTwiceOverAndPartsStopAtTheRacks()
        {
            var room = Room();
            room.Level[2] = 1; Fill(room, "helium", 300); Fill(room, "neon", 100);
            Assert.That(Run(room, "lab.craft:parts", rank: 7), Is.EqualTo("Needs level 8."));
            room.Parts = 99;
            Assert.That(Run(room, "lab.craft:parts", rank: 8), Is.EqualTo("The racks are full."));
            room.Parts = 98;
            Assert.That(Run(room, "lab.craft:parts", rank: 8), Is.Null);
            Assert.That(Run(room, "lab.craft:parts", rank: 8), Is.EqualTo("The racks are full."), "98 and one queued");
            room.Advance(LabPlan.Ticks(20, 85, 1));
            Assert.That(room.Parts, Is.EqualTo(99));
        }

        [Test]
        public void EveryRefusalSaysWhyChangesNothingAndCounts()
        {
            var room = Dry();
            var hash = room.Hash(0);
            var version = room.Version;
            string[][] cases =
            {
                new[] { "lab.craft:rocket", "The crafter cannot make that." }, new[] { "lab.craft:cell", "Not enough hydrogen." }, new[] { "lab.unqueue:0", "There is no such job." },
                new[] { "lab.unqueue:-1", "There is no such job." }, new[] { "lab.unqueue:x", "There is no such job." }, new[] { "lab.study:nothing", "The lab knows no such topic." },
                new[] { "lab.study:krett", "You need its book first." }, new[] { "lab.study:teeth", "You need one of its drops first." }, new[] { "lab.study:faster2", "Needs level 8." },
                new[] { "lab.upgrade:warp", "The lab has nothing called that." }, new[] { "lab.upgrade:neon", "Neon collector is not open yet." },
                new[] { "lab.upgrade:hydrogen", "Not enough hydrogen." }, new[] { "lab.book:faster1", "That is not a book of ours." }, new[] { "lab.drop:krett", "That is not a drop we study." },
                new[] { "lab.away:soon", "That is not a time." }, new[] { "lab.away:-5", "That is not a time." },
            };
            var refused = 0;
            foreach (var c in cases)
            {
                Assert.That(Run(room, c[0]), Is.EqualTo(c[1]), c[0]);
                Assert.That(room.Refused, Is.EqualTo(++refused));
            }
            Assert.That(room.QueueCount + room.Cells + room.Parts, Is.EqualTo(0));
            Assert.That(room.Gas[0] + room.Gas[1], Is.EqualTo(0L));
            room.Refused = 0; room.Version = version; room.Message = null;
            Assert.That(room.Hash(0), Is.EqualTo(hash), "nothing but the count and the message changed");
        }

        [Test]
        public void ACommandThatWorksClearsTheMessageAndCountsAVersion()
        {
            var room = Dry();
            Run(room, "lab.craft:cell");
            Assert.That(room.Message, Is.Not.Null);
            var version = room.Version;
            Fill(room, "hydrogen", 100); Fill(room, "helium", 100);
            Assert.That(Run(room, "lab.craft:cell"), Is.Null);
            Assert.That(room.Version, Is.EqualTo(version + 1));
            Assert.That(room.Refused, Is.EqualTo(1));
        }

        [Test]
        public void TheTimeToFullIsWhatTheTankStillNeedsOverWhatItGathersEveryTick()
        {
            var room = Room();
            var h = room.Plan.PartOf("hydrogen"); var xe = room.Plan.PartOf("xenon");
            Assert.That(room.TicksToFull(xe), Is.EqualTo(0), "a shut collector has no tank to fill");
            Fill(room, "hydrogen", Units(room, "hydrogen"));
            var need = room.Capacity(h) - room.Gas[h];
            Assert.That(room.TicksToFull(h), Is.EqualTo((need + room.Gain(h) - 1) / room.Gain(h)));
            room.Gas[h] = room.Capacity(h);
            Assert.That(room.TicksToFull(h), Is.EqualTo(0), "full");
            room.Gas[h] = 0;
            room.Advance(room.TicksToFull(h) - 1);
            Assert.That(room.Gas[h], Is.LessThan(room.Capacity(h)), "one tick short");
            room.Advance(1);
            Assert.That(room.Gas[h], Is.EqualTo(room.Capacity(h)), "and then it is full");
        }
    }
}
