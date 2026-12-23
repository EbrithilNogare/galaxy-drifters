using System.Collections.Generic;
using System.Linq;
using GD.App.Sim.Tests;
using GD.Core.Sim;
using GD.Features.Fit.Sim;
using NUnit.Framework;

namespace GD.Features.Fit.Tests
{
    /// <summary>A module that is no rectangle (the Prism Plate, an L of three cells): what it covers, both ways round, what fits in its corner, the numbers. On a grid 3 wide (Mili: 3 x 3), cells counted row by row.</summary>
    public class FitShapeTests
    {
        readonly FitRules rules = new FitRules(AppSimTests.RepoData());
        ShipShape Mili => rules.Ship("mili").Shape;

        static ModuleStock Stock(params string[] ids) { var s = new ModuleStock(); foreach (var id in ids) s.Add(id, 1, 9); return s; }
        int[] Covered(Placed p) => Enumerable.Range(0, 9).Where(c => rules.At(Mili, new List<Placed> { p }, c) == 0).ToArray();

        [Test]
        public void ItCoversThreeCellsAndTurnedTheOtherThree()
        {
            Assert.That((Mili.W, Mili.H), Is.EqualTo((3, 3)));
            Assert.That(Covered(new Placed("prism", 1, 0)), Is.EqualTo(new[] { 0, 3, 4 }), "the cell at the front right is free");
            Assert.That(Covered(new Placed("prism", 1, 0, true)), Is.EqualTo(new[] { 0, 1, 4 }), "turned: the one at the back left");
        }

        [Test]
        public void ASmallModuleFitsInItsCornerAndTwoPlatesInterlock()
        {
            var fitting = new List<Placed>();
            var stock = Stock("prism", "shield");
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 1, 0)), Is.Null);
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("shield", 1, 1)), Is.Null);
            Assert.That(fitting, Has.Count.EqualTo(2), "nothing was pushed out");
            fitting.Clear();
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 1, 0, true)), Is.Null);
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 1, 3)), Is.Null);
            Assert.That(fitting, Has.Count.EqualTo(2), "0 1 4 and 3 6 7");
        }

        [Test]
        public void ItStaysInsideTheGridAndATapFindsAWayRound()
        {
            var fitting = new List<Placed>();
            Assert.That(rules.Put(Mili, Stock("prism"), fitting, new Placed("prism", 1, 2)), Is.EqualTo("Not enough space there."));
            Assert.That(rules.PutAround(Mili, Stock("prism"), fitting, new Placed("prism", 1, 8)), Is.Null, "the last cell: it goes where it covers it");
            Assert.That(rules.At(Mili, fitting, 8), Is.EqualTo(0));
            Assert.That(rules.Put(Mili, Stock("prism", "shield"), fitting, new Placed("shield", 1, 8)), Is.Null);
            Assert.That(fitting.Single().Module, Is.EqualTo("shield"), "one under it is a swap");
        }

        [Test]
        public void ItCountsThreeCellsItsPowerOnceAndTwoSendNoMoreBackThanOne()
        {
            var one = rules.Report("mili", new List<Placed> { new Placed("prism", 3, 0) });
            var none = rules.Report("mili", new List<Placed>());
            Assert.That((one.Used, one.Use - none.Use), Is.EqualTo((3, 3f)));
            Assert.That(one.Stats.Prism, Is.EqualTo(.2f).Within(1e-5), "a fifth at M3");
            Assert.That(rules.Report("mili", new List<Placed> { new Placed("prism", 3, 0, true), new Placed("prism", 3, 3) }).Stats.Prism, Is.EqualTo(one.Stats.Prism));
        }
    }
}
