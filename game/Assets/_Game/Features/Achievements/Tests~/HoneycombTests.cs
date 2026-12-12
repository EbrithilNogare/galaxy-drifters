using System.Linq;
using GD.Features.Achievements.Sim;
using NUnit.Framework;

namespace GD.Features.Achievements.Tests
{
    public class HoneycombTests
    {
        [TestCase(1, 1)] [TestCase(3, 2)] [TestCase(5, 3)] [TestCase(6, 3)] [TestCase(7, 4)]
        public void TheGridIsTheSmallestWhoseTrianglesHoldTheLargestKind(int most, int rings) => Assert.That(Honeycomb.Rings(most), Is.EqualTo(rings));

        [Test]
        public void SixSidesShareEveryCellButTheMiddleAndFillFromTheMiddleOut()
        {
            var sides = Honeycomb.Sides(5);
            Assert.That(sides.Length, Is.EqualTo(6));
            Assert.That(sides.All(s => s.Count == 6), Is.True, "three rings: 36 cells, six on each side");
            var all = sides.SelectMany(s => s).Select(c => (c.Q, c.R)).ToList();
            Assert.That(all.Distinct().Count(), Is.EqualTo(36), "no cell twice");
            Assert.That(all, Does.Not.Contain((0, 0)), "the middle is the total");
            foreach (var s in sides) Assert.That(s.Select(c => c.Ring), Is.Ordered, "ring 1 first");
            Assert.That(sides.All(s => s[0].Ring == 1), Is.True);
        }
    }
}
