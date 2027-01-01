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

        static ModuleStock Stock(params string[] ids) { var s = new ModuleStock(); foreach (var id in ids) s.Add(id, id == "prism" ? 3 : 1, 9); return s; }
        int[] Covered(Placed p) => Enumerable.Range(0, 9).Where(c => rules.At(Mili, new List<Placed> { p }, c) == 0).ToArray();

        [Test]
        public void ItCoversThreeCellsAndTurnedTheOtherThree()
        {
            Assert.That((Mili.W, Mili.H), Is.EqualTo((3, 3)));
            Assert.That(Covered(new Placed("prism", 3, 0)), Is.EqualTo(new[] { 0, 3, 4 }), "the cell at the front right is free");
            Assert.That(Covered(new Placed("prism", 3, 0, true)), Is.EqualTo(new[] { 0, 1, 4 }), "turned: the one at the back left");
        }

        [Test]
        public void ASmallModuleFitsInItsCornerAndAnotherShapeInterlocks()
        {
            var fitting = new List<Placed>();
            var stock = Stock("prism", "shield", "budding");
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 3, 0)), Is.Null);
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("shield", 1, 1)), Is.Null);
            Assert.That(fitting, Has.Count.EqualTo(2), "nothing was pushed out");
            fitting.Clear();
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 3, 1)), Is.Null);
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("budding", 1, 0)), Is.Null);
            Assert.That(fitting, Has.Count.EqualTo(2), "1 4 5 and 0 3 6 7");
        }

        [Test]
        public void AShipCarriesOnlyOnePlateAtItsOneLevel()
        {
            const string only = "A ship carries only one Prism Plate.";
            var fitting = new List<Placed>();
            var stock = Stock("prism");
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 3, 1, true)), Is.Null, "the cells 1 2 5");
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 3, 3)), Is.EqualTo(only), "3 6 7 are free, a second plate is not");
            Assert.That(rules.PutAround(Mili, stock, fitting, new Placed("prism", 3, 8)), Is.EqualTo(only), "a tap says why, not that there is no space");
            Assert.That(rules.Put(Mili, stock, fitting, new Placed("prism", 3, 1)), Is.Null, "on the fitted one: a swap");
            Assert.That(rules.Move(Mili, fitting, 1, 0), Is.Null, "moving it is no second one");
            Assert.That(rules.Keep(Mili, stock, fitting, new Placed("prism", 3, 1, true)), Is.False, "a stored second one stays out");
            Assert.That(fitting.Single().Module, Is.EqualTo("prism"));
            var mark4 = new ModuleStock(); mark4.Add("prism", 4, 1);
            Assert.That(rules.Put(Mili, mark4, new List<Placed>(), new Placed("prism", 4, 0)), Is.EqualTo("There is no such level."));
            Assert.That(rules.Keep(Mili, mark4, new List<Placed>(), new Placed("prism", 4, 0)), Is.False);
            var none = new List<Placed>();
            Assert.That(rules.Put(Mili, new ModuleStock(), none, new Placed("prism", 3, 0)), Is.EqualTo("You do not own a Prism Plate yet."), "no level in its name");
        }

        [Test]
        public void ItStaysInsideTheGridAndATapFindsAWayRound()
        {
            var fitting = new List<Placed>();
            Assert.That(rules.Put(Mili, Stock("prism"), fitting, new Placed("prism", 3, 2)), Is.EqualTo("Not enough space there."));
            Assert.That(rules.PutAround(Mili, Stock("prism"), fitting, new Placed("prism", 3, 8)), Is.Null, "the last cell: it goes where it covers it");
            Assert.That(rules.At(Mili, fitting, 8), Is.EqualTo(0));
            Assert.That(rules.Put(Mili, Stock("prism", "shield"), fitting, new Placed("shield", 1, 8)), Is.Null);
            Assert.That(fitting.Single().Module, Is.EqualTo("shield"), "one under it is a swap");
        }

        [Test]
        public void ItCountsThreeCellsAndItsPowerOnceAndSendsAFifthBack()
        {
            var one = rules.Report("mili", new List<Placed> { new Placed("prism", 3, 0) });
            var none = rules.Report("mili", new List<Placed>());
            Assert.That((one.Used, one.Use - none.Use), Is.EqualTo((3, 3f)));
            Assert.That(one.Stats.Prism, Is.EqualTo(.2f).Within(1e-5), "a fifth");
        }
    }
}
