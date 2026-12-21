using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Map.Sim;
using NUnit.Framework;

namespace GD.Features.Map.Tests
{
    /// <summary>The Galaxy map's flags: the steps of orders grouped one flag to a system with a count, narrowed by a kind chip, the tracked order leading its flag; and the way (jumps, fuel cells) to a flagged system.</summary>
    public class MapFlagsTests
    {
        static readonly MapPlan Plan = new MapPlan(AppSimTests.RepoData());

        static OrderFlag Flag(string system, string kind, string order, bool tracked = false) => new OrderFlag(system, kind, order, order, tracked);

        static List<OrderFlag> Three() => new List<OrderFlag>
        {
            Flag("sol", FlagKinds.Collect, "c0"), Flag("fence", FlagKinds.Find, "m"), Flag("sol", FlagKinds.Collect, "c1"),
        };

        [Test]
        public void SeveralOrdersInOneSystemAreOneFlagWithACount()
        {
            var spots = FlagBoard.Spots(Plan, Three());
            Assert.That(spots.Count, Is.EqualTo(2));
            var sol = FlagBoard.At(spots, Plan.SystemIndex("sol"));
            Assert.That((sol.Count, sol.Kind), Is.EqualTo((2, FlagKinds.Collect)));
            Assert.That(FlagBoard.At(spots, Plan.SystemIndex("fence")).Count, Is.EqualTo(1));
            Assert.That(FlagBoard.At(spots, Plan.SystemIndex("narrows")), Is.Null, "no order there, no flag");
        }

        [Test]
        public void AGameWithOrdersOnlyInSolHasOneFlag()
        {
            var spots = FlagBoard.Spots(Plan, new List<OrderFlag> { Flag("sol", FlagKinds.Collect, "m"), Flag("sol", FlagKinds.Collect, "c0"), Flag("sol", FlagKinds.Collect, "c1") });
            Assert.That(spots.Select(s => s.Count), Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void AKindChipKeepsOnlyThatKindAndAllKeepsEverything()
        {
            Assert.That(FlagBoard.Spots(Plan, Three(), FlagBoard.All).Count, Is.EqualTo(2));
            var finds = FlagBoard.Spots(Plan, Three(), FlagKinds.Find);
            Assert.That(finds.Select(s => Plan.Systems[s.System].Id), Is.EqualTo(new[] { "fence" }));
            Assert.That(FlagBoard.Spots(Plan, Three(), FlagKinds.Hunt), Is.Empty);
            Assert.That((FlagBoard.Count(Three(), FlagBoard.All), FlagBoard.Count(Three(), FlagKinds.Collect), FlagBoard.Count(Three(), FlagKinds.Hunt)), Is.EqualTo((3, 2, 0)));
        }

        [Test]
        public void TheTrackedOrderLightsItsFlagAndLeadsItsKind()
        {
            var flags = new List<OrderFlag> { Flag("sol", FlagKinds.Collect, "m"), Flag("sol", FlagKinds.Deliver, "c0", tracked: true), Flag("fence", FlagKinds.Find, "c1") };
            var spots = FlagBoard.Spots(Plan, flags);
            var sol = FlagBoard.At(spots, Plan.SystemIndex("sol"));
            Assert.That((sol.Tracked, sol.Kind, sol.Orders[0].Order, sol.Count), Is.EqualTo((true, FlagKinds.Deliver, "c0", 2)));
            Assert.That(FlagBoard.At(spots, Plan.SystemIndex("fence")).Tracked, Is.False);
        }

        [Test]
        public void AStepInASystemTheMapDoesNotKnowIsLeftOut()
        {
            Assert.That(FlagBoard.Spots(Plan, new List<OrderFlag> { Flag("nowhere", FlagKinds.Hunt, "m") }), Is.Empty);
        }

        [Test]
        public void TheWayIsTheShortestRunOfJumpLinksAndACellAJump()
        {
            int Id(string id) => Plan.SystemIndex(id);
            var toFence = Plan.Route(Id("sol"), Id("fence"));
            Assert.That(toFence.Select(i => Plan.Systems[i].Id), Is.EqualTo(new[] { "sol", "narrows", "fence" }));
            Assert.That(MapPlan.Jumps(toFence), Is.EqualTo(2));
            Assert.That(MapPlan.Jumps(Plan.Route(Id("sol"), Id("narrows"))), Is.EqualTo(1));
            Assert.That(MapPlan.Jumps(Plan.Route(Id("sol"), Id("sieve"))), Is.EqualTo(4), "Sol, Narrows, Fence, the Drain, the Sieve: the 4 cells the Sieve asks");
            Assert.That(MapPlan.Jumps(Plan.Route(Id("sol"), Id("sol"))), Is.EqualTo(0));
            Assert.That(Plan.Route(Id("sol"), Id("swallow")), Is.Null, "another galaxy: a tunnel is not a jump");
            Assert.That(MapPlan.Jumps(null), Is.EqualTo(-1));
        }
    }
}
