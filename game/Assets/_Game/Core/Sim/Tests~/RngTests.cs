using GD.Core.Sim;
using NUnit.Framework;

namespace GD.Core.Sim.Tests
{
    public class RngTests
    {
        [Test]
        public void SameNumbersAsTheReferencePcg32()
        {
            // Computed outside C# (BigInt in node) with PCG32's reference seeding; the same code gives the published
            // demo numbers for seed 42, sequence 54. Integer math only, so IL2CPP on wasm and ARM must give these too.
            var rng = new Rng(42);
            Assert.That(new[] { rng.NextUInt(), rng.NextUInt(), rng.NextUInt(), rng.NextUInt(), rng.NextUInt() },
                Is.EqualTo(new uint[] { 3270867926, 1795671209, 1924641435, 1143034755, 4121910957 }));
            for (int i = 0; i < 995; i++) rng.NextUInt();
            Assert.That(rng.State, Is.EqualTo(0x851c35c0ebb4f51cUL));
        }

        [Test]
        public void ContinuesFromItsState()
        {
            var a = new Rng(7);
            a.Next(100);
            var b = Rng.FromState(a.State);
            for (int i = 0; i < 100; i++) Assert.That(b.NextUInt(), Is.EqualTo(a.NextUInt()));
        }

        [Test]
        public void StaysInItsRanges()
        {
            var rng = new Rng(1);
            var seen = new bool[6];
            for (int i = 0; i < 10000; i++)
            {
                int n = rng.Next(6);
                Assert.That(n, Is.InRange(0, 5));
                seen[n] = true;
                Assert.That(rng.NextFloat(), Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
                Assert.That(rng.Range(-2f, 3f), Is.GreaterThanOrEqualTo(-2f).And.LessThan(3f));
            }
            Assert.That(seen, Has.All.True);
            Assert.That(rng.Next(1), Is.Zero);
        }
    }
}
