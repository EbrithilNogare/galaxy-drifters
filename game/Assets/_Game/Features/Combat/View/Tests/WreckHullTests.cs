using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Combat.View.Tests
{
    /// <summary>The user, 2027-01-01: a wreck has two states. It glows as long as there is something to take, however long that is; looted, it goes out at once and then it is ash.</summary>
    public class WreckHullTests
    {
        [Test]
        public void AWreckGlowsUntilItIsLootedThenGoesOutAndIsAsh()
        {
            var ship = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var holder = new GameObject("Wreck").transform;
            var hull = new WreckHull(ship.transform, holder, 3);
            try
            {
                foreach (var age in new[] { 0f, 3f, 9f, 20f, 300f })
                {
                    hull.Pose(age);
                    Assert.That(hull.Heat, Is.GreaterThan(.85f), "glows after " + age + " s");
                    Assert.That(hull.Ash, Is.Zero, "no ash before it is looted");
                }
                hull.Pose(301f, WreckHull.Cold);
                Assert.That(hull.Heat, Is.Zero, "out in less than a second");
                Assert.That(hull.Ash, Is.LessThan(.15f), "the ash only begins");
                hull.Pose(303f, 3f);
                Assert.That(hull.Ash, Is.InRange(.3f, .9f), "crumbling");
                hull.Pose(305f, WreckHull.Gone);
                Assert.That(hull.Root.gameObject.activeSelf, Is.False, "nothing is left");
            }
            finally { hull.Destroy(); Object.DestroyImmediate(holder.gameObject); Object.DestroyImmediate(ship); }
        }
    }
}
