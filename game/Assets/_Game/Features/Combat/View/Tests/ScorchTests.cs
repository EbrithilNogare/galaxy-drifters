using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>The damage on a ship that still flies: two steps, grown and healed over a moment, nothing added to the model.</summary>
    public class ScorchTests
    {
        [Test]
        public void TheHullBurnsInTwoStepsAndHeals()
        {
            Assert.That((Scorch.Of(1f), Scorch.Of(.5f), Scorch.Of(.49f), Scorch.Of(.24f)), Is.EqualTo((0f, 0f, Scorch.Some, Scorch.Most)));
            var ship = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var scorch = new Scorch(ship.transform, null, 3);
                scorch.Draw(.4f, 1f);
                Assert.That(scorch.Burn, Is.EqualTo(Scorch.Some), "met so: drawn so at once");
                scorch.Draw(.1f, 1.05f);
                Assert.That(scorch.Burn, Is.GreaterThan(Scorch.Some).And.LessThan(Scorch.Most), "it spreads");
                scorch.Draw(1f, 9f);
                Assert.That(scorch.Burn, Is.Zero, "mended");
                Assert.That(ship.transform.childCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(GameObject.Find("Scorch")); Object.DestroyImmediate(ship); }
        }
    }
}
