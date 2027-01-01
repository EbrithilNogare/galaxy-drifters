using System.Collections.Generic;
using GD.Core.Sim;
using GD.Features.Garage.Sim;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Garage.View.Tests
{
    /// <summary>The Garage screen of a lost ship: its keys, the robots, the slow repair, and the line when it is whole again.</summary>
    public partial class GarageViewTests
    {
        [Test]
        public void ALostShipReadsRepairAndTheRobotsRepairItWithoutHoldingAnythingUp()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            sim.Send(new Command(GarageFeature.BuyOf("micro"), 1));
            root.Driver.Step(2);
            ref var g = ref sim.World.Find<Hangar>().Get(1);
            g.Owned.Remove("micro");
            (g.Lost ??= new List<string>()).Add("micro");
            (g.Back ??= new Dictionary<string, long>())["micro"] = WallClock.Second(sim) + 54 * 60;
            g.Version++;
            var screen = Open(hud, "micro");
            CollectionAssert.Contains(Words(screen.Action.transform), "REPAIR NOW", "a lost ship is repaired at once for a tenth");
            CollectionAssert.Contains(Words(screen.SlowAction.transform), "IN 5 MIN", "or for half of that, later");
            CollectionAssert.Contains(Words(screen.transform), "IN 54 MIN", "or for nothing");
            Assert.IsNotNull(screen.Docked, "the lost ship stands in the dock, dark");
            Assert.IsFalse(screen.RobotsWorking);
            Do(root, hud, screen.Action);
            Assert.IsTrue(sim.World.Find<Hangar>().Get(1).Owns("micro"), "the Sim repaired at once");
            Assert.GreaterOrEqual(GarageView.RepairStart("micro"), 0f, "the repair began");
            screen.Pose(2.5f, "micro");
            Assert.IsTrue(screen.RobotsWorking, "half way: the robots at work");
            Assert.AreEqual("BOARD", screen.Action.Label, "nothing waits for them");
            CollectionAssert.Contains(Words(Node(Room(), "Monitor right")), "ROBOTS AT WORK");
            screen.Pose(6f, "micro");
            Assert.IsFalse(screen.RobotsWorking, "after five seconds they rest");
            Assert.AreEqual(-1f, GarageView.RepairStart("micro"));
            hud.Close();
        }

        [Test]
        public void TheSlowRepairTakesItsKeyAwayAndTheShipComesBackWithALine()
        {
            var hud = Game(out var root);
            Dock(hud, root);
            var sim = root.Driver.Sim;
            ref var g = ref sim.World.Find<Hangar>().Get(1);
            g.Lost.Add("micro"); g.Back["micro"] = WallClock.Second(sim) + 54 * 60;
            g.Version++;
            sim.Send(new Command("debug.lode", 1, new Vec2(10000, 0)));
            root.Driver.Step(2);
            var screen = Open(hud, "micro");
            Do(root, hud, screen.SlowAction);
            Assert.IsNull(screen.SlowAction, "paid: nothing left that is faster but the full price");
            CollectionAssert.Contains(Words(screen.transform), "IN 5 MIN");
            g = ref sim.World.Find<Hangar>().Get(1);
            g.Back["micro"] = WallClock.Second(sim);
            hud.Close();
            root.Driver.Step(2);
            Assert.AreEqual(MendedLine.Say("Micro"), Object.FindAnyObjectByType<MendedLine>().Words);
        }
    }
}
