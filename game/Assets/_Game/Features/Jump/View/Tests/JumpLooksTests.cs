using GD.Features.Jump.View.Looks;
using NUnit.Framework;
using UnityEngine;

namespace GD.Features.Jump.View.Tests
{
    /// <summary>Every look of the jump (Features/Jump/View/Looks): nothing at p = 0, something at p = 0.5, the whole screen covered at p = 1, clear again when the arrival is done, for a jump (strength 0) and a crossing (1), on a wide and a narrow screen.</summary>
    public class JumpLooksTests
    {
        [Test]
        public void EveryLookDrawsNothingThenSomethingThenCoversTheScreenThenClears(
            [ValueSource(typeof(JumpLooks), nameof(JumpLooks.Names))] string name, [Values(0f, 1f)] float strength, [Values(240, 292)] int width)
        {
            var fx = JumpLooks.Make(name);
            Assert.That(fx, Is.Not.Null, name);
            Assert.That(fx.Name, Is.EqualTo(name));
            var b = new JumpBuffer(width);
            try
            {
                fx.Heading = 0.44f;
                fx.Draw(b, 0f, 0f, strength);
                Assert.That(b.MostAlpha(), Is.EqualTo(0), "p = 0 draws nothing");
                Assert.That(fx.Cover(0f), Is.False);
                fx.Draw(b, 0.5f, 0f, strength);
                Assert.That(b.MostAlpha(), Is.GreaterThan(0), "p = 0.5 draws something");
                fx.Draw(b, 0.3f, 0f, strength);
                Assert.That(b.Opaque(), Is.False, "early on the world still shows");
                Assert.That(fx.Cover(0.3f), Is.False);
                fx.Draw(b, 1f, 0f, strength);
                Assert.That(fx.Cover(1f), Is.True);
                Assert.That(b.Opaque(), Is.True, "p = 1 covers every texel");
                fx.Draw(b, 1f, 1f, strength);
                Assert.That(b.MostAlpha(), Is.EqualTo(0), "the arrival ends clear");
                fx.Draw(b, 1f, 0.5f, strength);
                Assert.That(b.MostAlpha(), Is.GreaterThan(0), "half way through the arrival something still shows");
                fx.Draw(b, 0.5f, 0f, strength);
                var once = (Color32[])b.Px.Clone();
                fx.Draw(b, 0.9f, 0f, strength);
                fx.Draw(b, 0.5f, 0f, strength);
                Assert.That(b.Px, Is.EqualTo(once), "the same p draws the same picture");
            }
            finally { Object.DestroyImmediate(b.Texture); }
        }

        [Test]
        public void TheFlashAndUnknownNamesAreNoLook()
        {
            Assert.That(JumpLooks.Has(JumpLooks.Flash), Is.False);
            Assert.That(JumpLooks.Has("nonsense"), Is.False);
            Assert.That(JumpLooks.Make(JumpLooks.Flash), Is.Null);
        }
    }
}
