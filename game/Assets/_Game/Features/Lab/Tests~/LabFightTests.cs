using GD.Core.Sim;
using GD.Features.Lab.Sim;
using NUnit.Framework;
using static GD.Features.Lab.Tests.LabKit;

namespace GD.Features.Lab.Tests
{
    /// <summary>The lab works anywhere except in a fight (decisions 2026-12-13): in every zone the orders go through; while the ship is in combat (Core's
    /// <see cref="Ship.CombatUntil"/>: hit in the last seconds, or its own guns firing) they are refused, and what already runs goes on.</summary>
    public class LabFightTests
    {
        [TestCase("haven")]
        [TestCase("frontier")]
        [TestCase("badlands")]
        [TestCase("void")]
        public void TheLabTakesOrdersInEveryZone(string zone)
        {
            var sim = Game(out var ship, zone: zone);
            var room = RoomOf(sim, ship);
            Fill(room, "hydrogen", 100); Fill(room, "helium", 100);
            sim.Send(new Command("lab.craft:cell", ship));
            sim.Step();
            Assert.That((room.QueueCount, room.Refused), Is.EqualTo((1, 0)), zone);
        }

        [TestCase("lab.upgrade:helium")]
        [TestCase("lab.craft:cell")]
        [TestCase("lab.unqueue:0")]
        [TestCase("lab.study:krett")]
        public void EveryOrderIsRefusedInAFightAndGoesThroughAfter(string order)
        {
            var sim = Game(out var ship, rank: 20, lode: 100000);
            var room = RoomOf(sim, ship);
            Fill(room, "hydrogen", 300); Fill(room, "helium", 300);
            room.Owned[room.Plan.TopicOf("krett")] = true;
            if (order == "lab.unqueue:0") { sim.Send(new Command("lab.craft:cell", ship)); sim.Step(); }
            sim.World.Ships.Get(ship).CombatUntil = sim.Tick + 100;   // Combat sets it when the ship is hit or while its guns fire
            var version = room.Version;
            sim.Send(new Command(order, ship));
            sim.Step();
            Assert.That((room.Message, room.Version), Is.EqualTo((LabRoom.InFight, version)), order + ": refused, nothing changed");
            sim.World.Ships.Get(ship).CombatUntil = 0;
            sim.Send(new Command(order, ship));
            sim.Step();
            Assert.That((room.Message, room.Version), Is.EqualTo(((string)null, version + 1)), order + ": done after the fight");
        }

        [Test]
        public void InAFightOrdersAreRefusedAndTheJobGoesOn()
        {
            var sim = Game(out var ship);
            var room = RoomOf(sim, ship);
            Fill(room, "hydrogen", 100); Fill(room, "helium", 100);
            sim.Send(new Command("lab.craft:cell", ship));
            sim.Step();
            var left = room.CraftLeft;
            sim.World.Ships.Get(ship).CombatUntil = sim.Tick + 100;
            sim.Send(new Command("lab.craft:cell", ship));
            sim.Send(new Command("lab.unqueue:0", ship));
            sim.Step();
            Assert.That((room.QueueCount, room.Refused, room.Message), Is.EqualTo((1, 2, LabRoom.InFight)), "both refused, nothing changed");
            Assert.That(room.CraftLeft, Is.LessThan(left), "the job in the crafter goes on");
            sim.World.Ships.Get(ship).CombatUntil = 0;
            sim.Send(new Command("lab.craft:cell", ship));
            sim.Step();
            Assert.That(room.QueueCount, Is.EqualTo(2), "after the fight the lab takes orders again");
        }
    }
}
